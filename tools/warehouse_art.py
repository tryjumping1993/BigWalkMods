"""The Prop Hunt warehouse's interior textures (PropHuntPuzzle.cs): 24 surfaces drawn in code, more photographic than
the rest of the isle (the user: "detailed and realistic where possible"). Nothing is downloaded or photographed:
every surface is noise filtered through an FFT, shapes drawn with Pillow at 4x, and height fields.

    python tools/warehouse_art.py [--preview DIR] [--only NAME,NAME]

Writes into unity/Assets/Textures/Warehouse/:
    WarehouseAlbedo.png   6144 x 4096 RGBA: 6 columns x 4 rows of 1024 px layers, layer 0 at the TOP-LEFT, then left to
                          right, then the next row down. RGB albedo (sRGB); ALPHA IS GLOSSINESS (0 matte .. 1 mirror),
                          not transparency
    WarehouseNormals.png  the same layout: tangent-space normals, OpenGL style (green = +v, v up the image),
                          flat = (128, 128, 255), alpha 255; read as a linear texture, decoded rgb * 2 - 1
    WarehouseLayers.json  {"size": 1024, "columns": 6, "rows": 4, "names": [...], "metres": [[u, v], ...],
                           "tinted": [...], "grain": [...], "decals": {"name": [u0, v0, u1, v1], ...}}
                          metres: the real size of one repeat; tinted: author near white, multiplied by a vertex colour;
                          grain: the brushing or grain runs along u; decal rects are in 0..1 coordinates of the decal
                          layer, u right, v UP from the layer's bottom
Every layer but "decals" tiles over its whole 1024 px (the run checks the edges). "decals" is a 4 x 4 sheet of 256 px
cells, each label inset with a margin of its own background colour.

--preview DIR also writes sheet.png (albedo, labelled), gloss.png, lit.png (shaded by the normals, light from the
upper left), tiles.png (each tiled layer 2 x 2), full-<name>.png (albedo | lit, 1:1) and rep4-<name>.png (4 x 4
repeats, to see repetition). --only NAME,... renders just those layers into the preview folder (only-*.png) and
writes nothing else. The default preview folder is Z:\\Temp\\claude\\BigWalkMods\\warehouse-art.

How each layer is made: a function returns colour (sRGB 0..1, image order: row 0 at the top), gloss (0..1) and a
height field in MILLIMETRES; the normals come from the height using the layer's real millimetres per pixel along u
and v (liner_sheet's pixels are twice as long down v), times a per-layer strength, with the slope softly capped so
deep recesses (rack slots, grating) read as a bevelled rim rather than aliasing. All noise repeats over the tile.
"""
import argparse
import json
import math
import os
import sys
import time
import zlib
from concurrent.futures import ProcessPoolExecutor

for _v in ("OPENBLAS_NUM_THREADS", "OMP_NUM_THREADS", "MKL_NUM_THREADS"):
    os.environ.setdefault(_v, "1")      # every worker its own single thread: the pool is the parallelism

import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import fft as sfft
from scipy import ndimage
from scipy.spatial import cKDTree

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(REPO, "unity", "Assets", "Textures", "Warehouse")
PREVIEW = os.path.join("Z:\\", "Temp", "claude", "BigWalkMods", "warehouse-art")
S = 1024
COLS, ROWS = 6, 4
ORDER = ["white", "concrete_floor", "concrete_wall", "liner_sheet", "paint_steel", "rack_upright",
         "galvanised", "grating", "checker_plate", "hazard_stripes", "chipboard_deck", "rubber",
         "plastic", "cardboard", "wood", "stretch_film", "fabric", "brushed_metal",
         "carpet_tile", "blockwork", "grp_panel", "wrapping_paper", "decals", "sacking"]
FULL = ["concrete_floor", "liner_sheet", "paint_steel", "chipboard_deck", "cardboard", "wood", "stretch_film",
        "rack_upright", "grating", "decals"]

LAYERS = {}
DECAL_RECTS = {}


def layer(name, metres, tinted=False, grain=False, bump=1.0, cap=1.5, tiled=True, edges=False):
    """Registers a layer: its real size, flags, the normals' strength and the slope cap (rise over run); edges: real
    seams lie on the tile's edges (panel joints), which the seam check then allows"""
    def register(fn):
        LAYERS[name] = dict(fn=fn, metres=metres, tinted=tinted, grain=grain, bump=bump, cap=cap, tiled=tiled,
                            edges=edges)
        return fn
    return register


# ---------------------------------------------------------------------------------------------------- helpers

def mix(a, b, t):
    t = np.asarray(t, float)
    if t.ndim == 2:
        t = t[..., None]
    return a + (np.asarray(b, float) - a) * t


def smooth(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def grey(v):
    return np.repeat(np.asarray(v, float)[..., None], 3, axis=-1)


def fill(colour):
    return np.broadcast_to(np.asarray(colour, float), (S, S, 3)).copy()


def coords(n=S):
    """Pixel centres: X across, Y down, each (n, n)"""
    return np.meshgrid(np.arange(n) + 0.5, np.arange(n) + 0.5)


def wrapd(a, period):
    """Signed distance on a circle of the given period"""
    return (a + period / 2.0) % period - period / 2.0


def to8(a):
    return np.clip(np.asarray(a) * 255.0 + 0.5, 0, 255).astype(np.uint8)


def rgb8(c):
    return tuple(int(v) for v in to8(np.asarray(c, float)))


def font(name, size, variation=None):
    try:
        f = ImageFont.truetype(name, max(4, int(size)))
    except OSError:
        f = ImageFont.truetype("arialbd.ttf", max(4, int(size)))
    if variation:
        try:
            f.set_variation_by_name(variation)
        except Exception:
            pass
    return f


def wblur(a, s):
    """Gaussian blur that wraps round the tile"""
    sig = (s, s) + (0,) * (a.ndim - 2)
    return ndimage.gaussian_filter(a, sig, mode="wrap")


def cavity(h, sigma):
    """How far each point lies below its surroundings (negative in grooves), wrapping"""
    return h - wblur(h, sigma)


class Noise:
    """Tileable noise on an n x n grid: white noise filtered in the frequency domain, so it repeats exactly."""

    def __init__(self, rng, n=S):
        self.rng, self.n = rng, n
        self.fy = np.fft.fftfreq(n)[:, None]
        self.fx = np.fft.rfftfreq(n)[None, :]

    def gauss(self, sx, sy, angle=0.0):
        c, s = math.cos(angle), math.sin(angle)
        fa = self.fx * c + self.fy * s
        fb = -self.fx * s + self.fy * c
        return np.exp(-2.0 * np.pi ** 2 * ((fa * sx) ** 2 + (fb * sy) ** 2))

    def filt(self, f, g):
        return sfft.irfft2(sfft.rfft2(f) * g, s=f.shape)

    def blob(self, sx, sy=None, angle=0.0):
        """Smooth noise with features about sx pixels along `angle` (0 = along u, positive turns down the image)
        and sy across; zero mean, unit variance"""
        sy = sx if sy is None else sy
        f = self.filt(self.rng.standard_normal((self.n, self.n)), self.gauss(sx, sy, angle))
        return (f - f.mean()) / (f.std() + 1e-12)

    def fbm(self, sx, octaves=4, gain=0.5, sy=None, angle=0.0):
        sy = sx if sy is None else sy
        total, amp, norm = 0.0, 1.0, 0.0
        for o in range(octaves):
            total = total + amp * self.blob(sx / 2 ** o, sy / 2 ** o, angle)
            norm += amp * amp
            amp *= gain
        return total / math.sqrt(norm)

    def blur(self, f, sx, sy=None, angle=0.0):
        sy = sx if sy is None else sy
        if f.ndim == 3:
            return np.stack([self.blur(f[..., k], sx, sy, angle) for k in range(f.shape[2])], axis=-1)
        return self.filt(f, self.gauss(sx, sy, angle))

    def specks(self, density, size=0.6):
        """Scattered small dots (0..1): about `density` of the area covered"""
        n = self.blob(size)
        t = np.quantile(n, 1.0 - density)
        return smooth(t, t + 0.6, n)


def worley(rng, count, n=S, pts=None):
    """Cellular noise that tiles: distance to the nearest and second nearest point, the nearest's index, the points"""
    if pts is None:
        pts = rng.random((count, 2)) * n
    count = len(pts)
    allp = np.concatenate([pts + (dx * n, dy * n) for dx in (-1, 0, 1) for dy in (-1, 0, 1)])
    X, Y = coords(n)
    d, i = cKDTree(allp).query(np.column_stack([X.ravel(), Y.ravel()]), k=2)
    return d[:, 0].reshape(n, n), d[:, 1].reshape(n, n), (i[:, 0] % count).reshape(n, n), pts


class Mask:
    """An antialiased mask (0..1) drawn with Pillow at 4x and read back at size. wrap: shapes that cross an edge are
    drawn again a tile over, so the mask tiles."""

    def __init__(self, n=S, ss=4, wrap=True, aspect=1.0):
        self.n, self.s = n, ss
        self.im = Image.new("L", (n * ss, n * ss), 0)
        self.d = ImageDraw.Draw(self.im)
        self.wrap = wrap

    def _offs(self, xs, ys, r=0.0):
        if not self.wrap:
            return [(0, 0)]
        x0, x1, y0, y1 = min(xs) - r, max(xs) + r, min(ys) - r, max(ys) + r
        out = []
        for dx in (-self.n, 0, self.n):
            for dy in (-self.n, 0, self.n):
                if x1 + dx >= 0 and x0 + dx <= self.n and y1 + dy >= 0 and y0 + dy <= self.n:
                    out.append((dx, dy))
        return out

    def poly(self, pts, v=255):
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        for ox, oy in self._offs(xs, ys):
            self.d.polygon([((x + ox) * self.s, (y + oy) * self.s) for x, y in pts], fill=int(v))
        return self

    def ellipse(self, cx, cy, rx, ry=None, v=255):
        ry = rx if ry is None else ry
        s = self.s
        for ox, oy in self._offs([cx - rx, cx + rx], [cy - ry, cy + ry]):
            self.d.ellipse([(cx - rx + ox) * s, (cy - ry + oy) * s, (cx + rx + ox) * s, (cy + ry + oy) * s], fill=int(v))
        return self

    def line(self, pts, w, v=255, caps=True):
        xs, ys = [p[0] for p in pts], [p[1] for p in pts]
        s = self.s
        for ox, oy in self._offs(xs, ys, w):
            self.d.line([((x + ox) * s, (y + oy) * s) for x, y in pts], fill=int(v), width=max(1, int(round(w * s))),
                        joint="curve")
        if caps and w * s >= 2:
            for x, y in (pts[0], pts[-1]):
                self.ellipse(x, y, w / 2.0, w / 2.0, v)
        return self

    def get(self):
        return np.asarray(self.im.resize((self.n, self.n), Image.BOX), np.float64) / 255.0


def wander(rng, x, y, a, n, step, turn, drift=0.0):
    """A random walk with smoothly turning heading: polyline points"""
    pts = [(x, y)]
    for _ in range(n):
        a += rng.normal(drift, turn)
        x += math.cos(a) * step
        y += math.sin(a) * step
        pts.append((x, y))
    return pts


def jagged(cx, cy, r, rng, n=12, rough=0.35, aspect=1.0, angle=0.0, soften=0.5):
    """An irregular blob polygon (a paint chip, a stain); soften 0 keeps it angular like a flake"""
    a = np.linspace(0, 2 * np.pi, n, endpoint=False) + rng.uniform(-0.4, 0.4, n) * (2 * np.pi / n)
    rr = r * np.clip(1 + rough * rng.normal(0, 1, n), 0.35, 1.9)
    rr = (1 - soften) * rr + soften * (0.5 * rr + 0.25 * np.roll(rr, 1) + 0.25 * np.roll(rr, -1))
    x, y = rr * np.cos(a) * aspect, rr * np.sin(a)
    c, s = math.cos(angle), math.sin(angle)
    return [(cx + xi * c - yi * s, cy + xi * s + yi * c) for xi, yi in zip(x, y)]


def star_pts(cx, cy, ro, ri, rot, n=5, sy=1.0):
    pts = []
    for k in range(2 * n):
        a = rot + k * math.pi / n - math.pi / 2
        r = ro if k % 2 == 0 else ri
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a) * sy))
    return pts


def normal_map(h, mmu, mmv, strength=1.0, cap=1.5, wrap=True, extra=None):
    """Unit normals (n, n, 3) from a height field in millimetres: x along u, y along v (up the texture), z out.
    mmu, mmv: millimetres per pixel along u and v. The slope is softly capped at `cap` (rise over run)."""
    if wrap:
        gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2.0
        gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2.0
    else:
        p = np.pad(h, 1, mode="edge")
        gx = (p[1:-1, 2:] - p[1:-1, :-2]) / 2.0
        gy = (p[2:, 1:-1] - p[:-2, 1:-1]) / 2.0
    su = gx / mmu * strength            # dh/du
    sv = -gy / mmv * strength           # dh/dv: rows run down the image, v up
    if extra is not None:
        su = su + extra[0]
        sv = sv + extra[1]
    k = 1.0 / np.sqrt(1.0 + (np.hypot(su, sv) / cap) ** 2)
    n = np.stack([-su * k, -sv * k, np.ones_like(h)], axis=-1)
    return n / np.linalg.norm(n, axis=-1, keepdims=True)


def shade_preview(colour, gloss, nrm):
    """The surface lit by a lamp at the upper left, with a highlight by its gloss, for looking at"""
    L = np.array([-0.55, 0.55, 0.63])
    L /= np.linalg.norm(L)
    Hv = L + np.array([0.0, 0.0, 1.0])
    Hv /= np.linalg.norm(Hv)
    lam = np.clip(nrm @ L, 0.0, 1.0)
    spec = gloss * np.clip(nrm @ Hv, 0.0, 1.0) ** (6.0 + 90.0 * gloss) * 0.6
    return np.clip(colour * (0.3 + 0.85 * lam)[..., None] + spec[..., None], 0.0, 1.0)


def trapezoid_profile(n, pitch_px, crest, flank, height, stiff=None, soft=1.5, ss=8):
    """A profiled sheet's height across u (1D, n px, tiling): ribs centred on multiples of pitch_px, crest and
    flank half-widths in px; stiff: (offset from the rib's middle, half-width, height) of small pan ribs"""
    x = (np.arange(n * ss) + 0.5) / ss
    t = np.abs(wrapd(x, pitch_px))
    prof = np.where(t < crest, height, np.where(t < crest + flank, height * (1 - (t - crest) / flank), 0.0))
    if stiff:
        off, hw, sh = stiff
        prof = prof + sh * np.exp(-((t - off) / hw) ** 2)
    prof = ndimage.gaussian_filter1d(prof, soft * ss, mode="wrap")
    return prof.reshape(n, ss).mean(axis=1)


def teardrop(cx, base, height, width, lean=0.0, m=1.5, n=72):
    """A flame tongue: round at the bottom, pointed at the top, the tip leaning by lean x width"""
    t = np.linspace(0, 2 * np.pi, n, endpoint=False)
    x = np.sin(t) * np.abs(np.sin(t / 2)) ** m
    y = np.cos(t)
    x = x / (np.abs(x).max() + 1e-9) * width / 2
    up = (y + 1) / 2
    x = x + lean * width * up ** 2
    return [(cx + xi, base - ui * height) for xi, ui in zip(x, up)]


def flame(c, cx, base, scale, col, bg):
    """A hazard label's flame: a main tongue, two side tongues, a cut-out inside, and the base bar"""
    c.poly(teardrop(cx + 2 * scale, base, 64 * scale, 38 * scale, 0.12), col)
    c.poly(teardrop(cx - 13 * scale, base, 38 * scale, 20 * scale, -0.35), col)
    c.poly(teardrop(cx + 15 * scale, base, 44 * scale, 20 * scale, 0.32), col)
    c.poly(teardrop(cx + 1 * scale, base - 2 * scale, 24 * scale, 14 * scale, -0.1), bg)
    c.rect_(cx - 30 * scale, base + 3 * scale, cx + 30 * scale, base + 8 * scale, col)


# ---------------------------------------------------------------------------------------------------- layers

@layer("white", (1.0, 1.0), tinted=True)
def white(rng):
    """Plain fallback: 0.92 with barely visible low variation, gloss 0.25, flat"""
    N = Noise(rng)
    v = 0.92 * (1 + 0.009 * N.fbm(280, 3))
    return grey(v), np.full((S, S), 0.25), np.zeros((S, S))


@layer("concrete_floor", (4.0, 4.0), bump=3.0)
def concrete_floor(rng):
    """A sealed power-trowelled slab, 4 m: burnish clouds, trowel swirls, aggregate speckle, hairline cracks, oil
    stains and drips, forklift tyre marks, pallet scrapes, dust; glossier where traffic has worn it smooth"""
    N = Noise(rng)
    X, Y = coords()
    blot = smooth(-0.4, 1.2, N.fbm(150, 5, gain=0.55))
    mid = N.fbm(40, 4, gain=0.55)
    lum = 1 + 0.035 * N.fbm(320, 2) - 0.055 * blot + 0.022 * mid + 0.012 * N.blob(1.1)
    # the trowel's swirls: overlapping arcs of the blades' circles, broad burnished bands and fine edge lines
    broad_d, broad_l, thin = Mask(), Mask(), Mask()
    for k in range(380):
        cx, cy = rng.random(2) * S
        r = rng.uniform(95, 210)
        a0, span = rng.random() * 2 * np.pi, rng.uniform(0.5, 1.7)
        pts = [(cx + r * math.cos(a), cy + r * math.sin(a)) for a in np.linspace(a0, a0 + span, int(r * span / 5) + 2)]
        kind = rng.random()
        if kind < 0.4:
            broad_d.line(pts, rng.uniform(8, 24), rng.uniform(60, 200), caps=False)
        elif kind < 0.7:
            broad_l.line(pts, rng.uniform(8, 24), rng.uniform(60, 200), caps=False)
        else:
            thin.line(pts, rng.uniform(0.6, 1.3), rng.uniform(70, 220), caps=False)
    fade = smooth(-0.6, 1.0, N.fbm(90, 2))
    swd = N.blur(broad_d.get(), 2.5) * fade
    swl = N.blur(broad_l.get(), 2.5) * fade
    swt = N.blur(thin.get(), 0.6) * fade
    lum *= 1 - 0.06 * swd + 0.04 * swl - 0.04 * swt
    dk, lt = N.specks(0.045, 0.55), N.specks(0.03, 0.55)
    pin = N.specks(0.0025, 0.5)
    lum *= 1 - 0.08 * dk + 0.06 * lt - 0.3 * pin
    colour = np.array([0.505, 0.497, 0.48]) * lum[..., None]
    colour *= 1 + 0.008 * N.fbm(240, 2)[..., None] * np.array([1.0, 0.1, -0.9])
    traffic = smooth(-0.4, 1.3, N.fbm(260, 2))
    colour *= (1 - 0.04 * traffic)[..., None]
    # oil: soaked-in stains with ragged edges and a darker rim, drops round them, a trail of drips
    field = N.fbm(9, 4, gain=0.6)
    stain = np.zeros((S, S))
    drops = Mask()
    for site in range(3):
        cx, cy = rng.random(2) * S
        r = rng.uniform(24, 60)
        a = rng.random() * np.pi
        dx, dy = wrapd(X - cx, S), wrapd(Y - cy, S)
        u = (dx * math.cos(a) + dy * math.sin(a)) / r
        v = (-dx * math.sin(a) + dy * math.cos(a)) / (r * rng.uniform(0.55, 0.95))
        env = np.exp(-(u * u + v * v))
        stain = np.maximum(stain, smooth(0.3, 0.62, env + 0.16 * field) * rng.uniform(0.45, 0.8))
        for d in range(int(rng.integers(5, 14))):
            rr = rng.uniform(0.7, 2.2)
            ang = rng.random() * np.pi
            drops.poly(jagged(cx + rng.normal(0, r * 1.0), cy + rng.normal(0, r * 1.0), rr, rng, 9, 0.25,
                              rng.uniform(1.0, 1.8), ang), rng.uniform(80, 200))
    x, y, a = rng.random() * S, rng.random() * S, rng.random() * 2 * np.pi
    d = 0.0
    trail = wander(rng, x, y, a, 160, 2.0, 0.04)
    for i, p in enumerate(trail):
        d -= 1
        if d <= 0:
            rr = rng.uniform(0.7, 2.4)
            drops.poly(jagged(p[0], p[1], rr, rng, 8, 0.2, rng.uniform(1.0, 2.2), a), rng.uniform(90, 230))
            d = rng.integers(3, 14)
    drop = N.blur(drops.get(), 0.6)
    ring = np.clip(wblur(stain, 1.0) - wblur(stain, 4.0), 0, 1)
    halo = wblur(stain, 12.0)
    oil = np.clip(stain + 0.8 * drop, 0, 1)
    colour = mix(colour, colour * np.array([0.55, 0.53, 0.50]), 0.7 * oil * (0.8 + 0.2 * smooth(-1, 1, N.blob(4))))
    colour *= (1 - 0.3 * ring - 0.1 * halo)[..., None]
    # tyre marks: curving smears of rubber with tread lines in them, fading in and out
    body_m, tread_m = Mask(), Mask()
    for k in range(7):
        x, y, a = rng.random() * S, rng.random() * S, rng.random() * 2 * np.pi
        bend = rng.choice([-1, 1]) * rng.uniform(0.006, 0.02)
        n = int(rng.uniform(50, 120))
        path = wander(rng, x, y, a, n, 5.0, 0.004, bend)
        width = rng.uniform(10, 20)
        strength = rng.uniform(0.5, 1.0)
        for i in range(0, n - 2, 2):
            t = i / n
            body_m.line(path[i:i + 3], width * rng.uniform(0.7, 1.0),
                        255 * strength * math.sin(math.pi * t) ** 0.6 * rng.uniform(0.4, 1.0), caps=False)
        for strand in range(int(rng.integers(3, 7))):
            off = rng.uniform(-0.45, 0.45) * width
            pts = []
            for i in range(len(path)):
                j, h0 = min(i + 1, len(path) - 1), max(i - 1, 0)
                dx, dy = path[j][0] - path[h0][0], path[j][1] - path[h0][1]
                L = math.hypot(dx, dy) or 1.0
                pts.append((path[i][0] - dy / L * off, path[i][1] + dx / L * off))
            for i in range(0, len(pts) - 3, 3):
                t = i / len(pts)
                if rng.random() < 0.8:
                    tread_m.line(pts[i:i + 4], rng.uniform(0.6, 1.6), 255 * strength * math.sin(math.pi * t) ** 0.6 * rng.uniform(0.3, 0.9), caps=False)
    tm = np.clip(0.6 * N.blur(body_m.get(), 2.2) * (0.6 + 0.4 * smooth(-1, 1, N.blob(3))) + 0.4 * N.blur(tread_m.get(), 0.5), 0, 1)
    colour *= (1 - 0.28 * tm)[..., None]
    # pallet scrapes: faint parallel scratches, lighter
    scr = Mask()
    for k in range(6):
        x, y, a = rng.random() * S, rng.random() * S, rng.random() * 2 * np.pi
        L = int(rng.uniform(25, 80))
        for j in range(int(rng.integers(2, 5))):
            off = rng.uniform(-6, 6)
            scr.line(wander(rng, x - math.sin(a) * off, y + math.cos(a) * off, a, L, 4.0, 0.006),
                     rng.uniform(0.5, 1.0), rng.uniform(60, 160), caps=False)
    sc = scr.get()
    colour = mix(colour, np.array([0.62, 0.61, 0.59]), 0.45 * sc)
    # hairline cracks with a little dirt in them
    crack = Mask()
    for k in range(2):
        x, y, a = rng.random() * S, rng.random() * S, rng.random() * 2 * np.pi
        pts = wander(rng, x, y, a, int(rng.uniform(70, 130)), 3.0, 0.22)
        crack.line(pts, 0.7, 210, caps=False)
        for b in range(2):
            i = int(rng.integers(5, len(pts) - 5))
            crack.line(wander(rng, pts[i][0], pts[i][1], a + rng.choice([-1, 1]) * 0.9, 18, 3.0, 0.3), 0.55, 160, caps=False)
    cr = crack.get()
    colour *= (1 - 0.42 * cr - 0.1 * N.blur(cr, 2.0))[..., None]
    dust = smooth(0.2, 1.6, N.fbm(150, 4)) * (1 - 0.7 * traffic)
    colour = mix(colour, np.array([0.60, 0.585, 0.56]), 0.24 * dust)
    h = 0.25 * N.fbm(300, 2) + 0.03 * mid + 0.04 * (lt - dk) + 0.02 * swd - 0.35 * pin - 0.4 * cr - 0.02 * swt - 0.05 * sc
    gloss = (0.40 + 0.04 * N.fbm(120, 2) + 0.1 * traffic + 0.06 * blot + 0.07 * swd - 0.03 * swl - 0.17 * dust
             + 0.1 * oil - 0.06 * tm - 0.1 * sc)
    return colour, np.clip(gloss, 0.30, 0.60), h


@layer("concrete_wall", (2.0, 2.0), bump=2.0, cap=1.2)
def concrete_wall(rng):
    """Cast concrete, 2 m: two 1 m form panels per repeat (seams at u 0.25 and 0.75, v 0.75), 4 x 3 plugged tie
    holes, bug holes, even weathering"""
    N = Noise(rng)
    X, Y = coords()
    panel = ((X - 256) % S >= 512).astype(int)
    tone = np.array([rng.uniform(-0.035, 0.035) for _ in range(2)])[panel]
    low, mid, fine = N.fbm(150, 3), N.fbm(22, 3), N.blob(0.9)
    lum = 1 + tone + 0.035 * low + 0.022 * mid + 0.014 * fine
    # form seams: a thin fin of paste with a dark line beside it
    wob = 0.6 * N.blob(30)
    dx = np.abs(wrapd(X - 256 + wob, 512))
    dy = np.abs(wrapd(Y - 256 + wob, 1024))
    seam_d = np.minimum(dx, dy)
    fin = np.exp(-(seam_d / 1.1) ** 2)
    line = np.exp(-((seam_d - 2.0) / 0.9) ** 2)
    lum *= 1 + 0.05 * fin - 0.07 * line
    # bug holes: pores where air was trapped against the form
    bugs = Mask()
    dens = smooth(-1.0, 1.2, N.fbm(160, 2))
    for k in range(1900):
        x, y = rng.random(2) * S
        if rng.random() > 0.2 + 0.8 * dens[int(y), int(x)]:
            continue
        r = rng.uniform(0.5, 1.4) if rng.random() < 0.9 else rng.uniform(1.6, 3.8)
        bugs.ellipse(x, y, r * rng.uniform(0.8, 1.2), r, 255)
    bug = bugs.get()
    lum *= 1 - 0.5 * bug
    colour = np.array([0.525, 0.515, 0.495]) * lum[..., None]
    # tie holes: cones plugged with mortar, some with a rust trace
    h = 0.15 * low + 0.04 * mid + 0.5 * fin - 2.5 * bug
    gloss = 0.15 + 0.03 * low - 0.06 * bug
    for cx in (128.0, 384.0, 640.0, 896.0):
        for cy in (427.0, 768.0, 85.0):
            cx2, cy2 = cx + rng.normal(0, 1.2), cy + rng.normal(0, 1.2)
            r = np.hypot(wrapd(X - cx2, S), wrapd(Y - cy2, S))
            cone = smooth(8.5, 7.5, r)
            plug = smooth(5.6, 4.8, r)
            depth = -4.5 * np.clip((8.0 - r) / 3.0, 0, 1) * (1 - plug) - 3.6 * plug
            h = h + depth * cone
            pc = rng.choice([0.80, 0.9, 1.08])
            walls = cone * (1 - plug)
            colour *= (1 - 0.35 * walls)[..., None]
            colour = mix(colour, colour * pc * (1 + 0.06 * N.blob(1.0)[..., None]), plug)
            if rng.random() < 0.35:
                streak = (smooth(3.0, 1.0, np.abs(wrapd(X - cx2, S))) * smooth(0, 6, wrapd(Y - cy2, S))
                          * smooth(rng.uniform(25, 60), 6, wrapd(Y - cy2, S)))
                colour = mix(colour, colour * np.array([0.88, 0.70, 0.52]), 0.45 * streak * (0.6 + 0.4 * N.blob(2.0)))
    # weathering, even over the tile: water marks, efflorescence, grime specks
    wet = smooth(0.4, 1.9, N.fbm(70, 4, gain=0.6))
    eff = smooth(1.2, 2.3, N.fbm(45, 4, gain=0.6))
    colour = colour * (1 - 0.1 * wet)[..., None]
    colour = mix(colour, np.array([0.70, 0.69, 0.67]), 0.3 * eff)
    colour *= (1 - 0.18 * N.specks(0.01, 0.6))[..., None]
    gloss = gloss - 0.05 * eff + 0.03 * wet
    return colour, np.clip(gloss, 0.04, 1), h


@layer("liner_sheet", (1.0, 2.0), tinted=True, bump=1.0, cap=1.2)
def liner_sheet(rng):
    """Profiled liner sheet, 1 x 2 m (pixels twice as long down v): five shallow trapezoid ribs along v, two rows
    of washered screws in the pans, a side lap with stitching screws, faint dust and a few dents"""
    N = Noise(rng)
    X, Y = coords()
    mmu, mmv = 1000.0 / S, 2000.0 / S
    pitch = S / 5.0
    crest, flank = 12.0 / mmu, 18.0 / mmu
    prof1 = trapezoid_profile(S, pitch, crest, flank, 12.0, stiff=(66.0 / mmu, 3.5 / mmu, 0.9), soft=1.6)
    prof = np.broadcast_to(prof1[None, :], (S, S)).copy()
    t = np.abs(wrapd(X, pitch))
    rib = smooth(crest + flank + 2, crest + flank - 2, t)
    base_corner = np.exp(-((t - (crest + flank)) / 3.0) ** 2)
    lum = 1 + 0.012 * N.fbm(160, 3, sy=80) + 0.008 * N.blob(3.0, 1.5)
    lum *= 1 - 0.05 * base_corner
    # dust streaks down v, settled more in the pans
    streak = smooth(0.6, 2.4, N.fbm(6, 3, sy=90))
    lum *= 1 - 0.035 * streak * (1 - 0.5 * rib)
    colour = np.array([0.895, 0.89, 0.878]) * lum[..., None]
    # dents, mostly in the pans
    dent = np.zeros((S, S))
    for k in range(4):
        cx, cy = rng.random() * S, rng.random() * S
        su = rng.uniform(12, 30)
        g = np.exp(-((wrapd(X - cx, S) / su) ** 2 + (wrapd(Y - cy, S) / (su * 0.5)) ** 2))
        dent += rng.uniform(0.5, 1.4) * g * (1 + 0.3 * N.blob(5, 2.5))
    dent *= 1 - 0.8 * rib
    # the side lap: the overlapping sheet's cut edge along the far flank of the rib at u = 0.6
    lap_x = 3 * pitch + crest + flank + 1.5
    lap = np.exp(-((X - lap_x) / 0.7) ** 2)
    lap_step = smooth(lap_x + 0.8, lap_x - 0.8, X) * smooth(3 * pitch - crest - flank - 2, 3 * pitch - crest - flank, X)
    colour *= (1 - 0.35 * lap)[..., None]
    # screws: a bonded washer (EPDM ring, steel dome) and a hex head; ellipses since v pixels are 2 mm
    sm_w, sm_e, sm_h = Mask(), Mask(), Mask()
    screws = []
    for row_y in (256.0, 768.0):
        for k in range(5):
            screws.append((k * pitch + 45.0 / mmu + rng.normal(0, 0.6), row_y + rng.normal(0, 0.5), 1.0))
    for sy in (128.0, 384.0, 640.0, 896.0):
        screws.append((3 * pitch + rng.normal(0, 0.4), sy, 0.62))
    for cx, cy, sc in screws:
        re = 8.6 * sc / mmu
        rw = 7.4 * sc / mmu
        rh = 4.6 * sc / mmu
        sm_e.ellipse(cx, cy, re, re * mmu / mmv)
        sm_w.ellipse(cx, cy, rw, rw * mmu / mmv)
        a0 = rng.random() * np.pi / 3
        sm_h.poly([(cx + rh * math.cos(a0 + j * np.pi / 3), cy + rh * math.sin(a0 + j * np.pi / 3) * mmu / mmv)
                   for j in range(6)])
    me, mw, mh = sm_e.get(), sm_w.get(), sm_h.get()
    # the washer's dome from its own ellipse distance
    wd = np.zeros((S, S))
    for cx, cy, sc in screws:
        rr = np.hypot(wrapd(X - cx, S) * mmu, wrapd(Y - cy, S) * mmv) / (7.4 * sc)
        wd = np.maximum(wd, np.sqrt(np.clip(1 - rr ** 2, 0, 1)))
    screw_h = 1.0 * me + 1.4 * wd * mw + 3.2 * mh
    colour = mix(colour, np.array([0.16, 0.16, 0.17]), me * (1 - mw))
    metal = np.array([0.70, 0.70, 0.69]) * (1 + 0.05 * N.blob(1.2))[..., None]
    colour = mix(colour, metal, mw)
    colour = mix(colour, metal * 0.92, mh)
    h = prof + 0.03 * N.blob(2.5, 1.25) - dent + 0.5 * lap_step + screw_h
    small = screw_h - dent
    colour *= np.clip(1 + 0.06 * cavity(small, 3.0), 0.75, 1.05)[..., None]
    gloss = 0.34 + 0.03 * N.fbm(120, 2, sy=60) - 0.05 * streak + 0.1 * mw - 0.18 * me * (1 - mw)
    return colour, np.clip(gloss, 0, 1), h


@layer("paint_steel", (1.0, 1.0), tinted=True, bump=2.5, cap=1.2)
def paint_steel(rng):
    """Painted structural steel, 1 m: orange peel, chips (in runs, as along a knocked edge, and alone) through grey
    primer to bare metal, fine scratches, rubber scuffs, a little dust"""
    N = Noise(rng)
    X, Y = coords()
    low, mid = N.fbm(220, 3), N.fbm(28, 3)
    lum = 1 + 0.012 * low + 0.006 * mid
    peel = 0.65 * N.blob(2.4) + 0.35 * N.blob(5.0)
    # chips: soft blobs of "how chipped" thresholded against fine noise, so their edges are ragged and the larger
    # ones go through the primer to the metal in the middle
    env = Mask()
    chips = []
    for k in range(9):
        cx, cy = rng.random(2) * S
        a = rng.random() * np.pi
        L = rng.uniform(20, 90)
        for j in range(int(rng.integers(4, 12))):
            t = rng.uniform(-0.5, 0.5) * L
            chips.append((cx + math.cos(a) * t + rng.normal(0, 3), cy + math.sin(a) * t + rng.normal(0, 3),
                          min(10.0, 1.5 + rng.exponential(2.4)), a))
    for k in range(30):
        chips.append((rng.random() * S, rng.random() * S, min(6.0, 1.0 + rng.exponential(1.3)), rng.random() * np.pi))
    for cx, cy, r, a in chips:
        asp = rng.uniform(1.0, 2.0)
        env.poly(jagged(cx, cy, r, rng, 14, 0.25, asp, a + rng.normal(0, 0.5)), 255)
    e = N.blur(env.get(), 1.6)
    rag = 0.6 * N.blob(0.9) + 0.4 * N.blob(2.0)
    F = e + 0.13 * rag
    chip = smooth(0.42, 0.5, F)
    core = smooth(0.8, 0.88, F + 0.25 * N.blur(env.get(), 4.0))
    core = np.minimum(core, chip)
    edge = np.clip(wblur(chip, 1.0) - chip, 0, 1)
    scr_l, scr_d = Mask(), Mask()
    dirs = [rng.random() * np.pi, rng.random() * np.pi]
    for k in range(70):
        a = dirs[k % 2] + rng.normal(0, 0.2) if rng.random() < 0.75 else rng.random() * np.pi
        L = rng.uniform(15, 140)
        x, y = rng.random(2) * S
        pts = wander(rng, x, y, a, int(L / 4) + 1, 4.0, 0.02)
        deep = rng.random() < 0.15
        w = rng.uniform(0.35, 0.8)
        base_v = rng.uniform(100, 255)
        for i in range(0, len(pts) - 2, 2):
            t = i / max(1, len(pts) - 1)
            (scr_d if deep else scr_l).line(pts[i:i + 3], w, base_v * math.sin(math.pi * t) ** 0.4 * rng.uniform(0.5, 1.0), caps=False)
    sl, sd = scr_l.get(), scr_d.get()
    scuff_m = Mask()
    for k in range(6):
        x, y = rng.random(2) * S
        a = rng.random() * np.pi
        for j in range(int(rng.integers(3, 8))):
            pts = wander(rng, x + rng.normal(0, 4), y + rng.normal(0, 4), a + rng.normal(0, 0.1), int(rng.uniform(4, 16)), 4.0, 0.05)
            scuff_m.line(pts, rng.uniform(1.0, 4.0), rng.uniform(30, 100))
    scuff = N.blur(scuff_m.get(), 1.2)
    dust = smooth(0.4, 1.8, N.fbm(90, 4)) * 0.6 + 0.3 * N.specks(0.008, 0.5)
    colour = np.array([0.875, 0.872, 0.866]) * lum[..., None]
    colour = mix(colour, np.array([0.955, 0.952, 0.946]), 0.5 * sl)
    colour *= (1 - 0.14 * edge)[..., None]
    colour = mix(colour, np.array([0.80, 0.78, 0.75]), 0.1 * dust)
    colour *= (1 - 0.2 * scuff)[..., None]
    primer = np.array([0.55, 0.54, 0.52]) * (1 + 0.06 * N.blob(1.5))[..., None]
    metal = np.array([0.66, 0.66, 0.65]) * (1 + 0.08 * N.blob(0.8))[..., None]
    colour = mix(colour, primer * 0.8, sd)
    colour = mix(colour, primer, chip)
    colour = mix(colour, metal, core)
    h = 0.012 * peel - 0.08 * chip - 0.05 * core - 0.03 * sd - 0.008 * sl
    gloss = 0.36 + 0.02 * low - 0.08 * dust - 0.05 * scuff - 0.16 * sl
    gloss = gloss * (1 - np.maximum(chip, sd)) + 0.16 * np.maximum(chip, sd)
    gloss = gloss * (1 - core) + 0.42 * core
    return colour, np.clip(gloss, 0, 1), h


def sd_uneven_capsule(px, py, r1, r2, hh):
    """Signed distance to a capsule with a circle of radius r1 at (0, 0) and r2 at (0, hh), py up"""
    px = np.abs(px)
    b = (r1 - r2) / hh
    a = math.sqrt(1.0 - b * b)
    k = px * (-b) + py * a
    d0 = np.hypot(px, py) - r1
    d1 = np.hypot(px, py - hh) - r2
    dm = px * a + py * b - r1
    return np.where(k < 0, d0, np.where(k > a * hh, d1, dm))


@layer("rack_upright", (0.1, 0.1), tinted=True, bump=1.0, cap=1.8)
def rack_upright(rng):
    """A racking upright's face, 10 cm: two columns of teardrop slots at u 0.3 and 0.7, two each per repeat,
    punched clean through (dark inside), the paint scraped below some by beam connectors"""
    N = Noise(rng)
    X, Y = coords()
    r_top, r_bot, tall = 51.0, 30.0, 307.0
    sd = np.full((S, S), 1e9)
    for cx in (0.3 * S, 0.7 * S):
        for k in range(2):
            top = 512.0 * k + (512.0 - tall) / 2
            cyb = top + tall - r_bot
            sd = np.minimum(sd, sd_uneven_capsule(wrapd(X - cx, S), -wrapd(Y - cyb, S), r_bot, r_top, tall - r_top - r_bot))
    inside = smooth(0.8, -0.8, sd)
    h = -0.6 * (1 - smooth(-1.0, 6.0, sd)) - 0.06 * np.exp(-np.maximum(sd, 0) / 9.0)
    peel = N.blob(11) * 0.6 + N.blob(4) * 0.4
    h = h + 0.012 * peel
    colour = np.array([0.88, 0.877, 0.87]) * (1 + 0.006 * N.fbm(300, 2) + 0.004 * N.blob(20) + 0.006 * N.blob(2))[..., None]
    wear_m = Mask()
    for cx in (0.3 * S, 0.7 * S):
        for k in range(2):
            top = 512.0 * k + (512.0 - tall) / 2
            if rng.random() < 0.6:
                for j in range(int(rng.integers(2, 5))):
                    x = cx + rng.normal(0, 12)
                    y0 = top + tall - rng.uniform(5, 40)
                    wear_m.line([(x, y0), (x + rng.normal(0, 3), y0 + rng.uniform(15, 50))], rng.uniform(1.0, 3.0), rng.uniform(80, 200))
            if rng.random() < 0.4:
                wear_m.poly(jagged(cx + rng.normal(0, 30), top + rng.uniform(40, 260), rng.uniform(3, 8), rng, 9, 0.4, 1.0,
                                   rng.random(), soften=0.0), rng.uniform(150, 255))
    for k in range(5):
        x, y = rng.random(2) * S
        wear_m.line(wander(rng, x, y, np.pi / 2 + rng.normal(0, 0.15), int(rng.uniform(6, 20)), 5.0, 0.02),
                    rng.uniform(0.6, 1.2), rng.uniform(60, 140))
    wear = wear_m.get() * (1 - inside)
    colour = mix(colour, np.array([0.58, 0.58, 0.57]) * (1 + 0.08 * N.blob(1.5))[..., None], wear)
    dirt = smooth(0.6, 2.0, N.fbm(80, 3)) * 0.5
    colour *= (1 - 0.05 * dirt)[..., None]
    # inside: the dark of the channel, the cut edge and the far wall catching a little light near the rim
    wall = np.exp(np.minimum(sd, 0) / 12.0) * inside
    colour = mix(colour, grey(0.045 + 0.2 * wall), inside)
    h = h - 0.02 * wear
    gloss = (0.38 + 0.02 * N.fbm(200, 2) - 0.08 * dirt) * (1 - wear) + 0.3 * wear
    gloss = gloss * (1 - inside) + 0.05 * inside
    return colour, np.clip(gloss, 0, 1), h


@layer("galvanised", (1.0, 1.0), tinted=True, bump=1.0, cap=1.0)
def galvanised(rng):
    """Hot-dip galvanised steel, 1 m: spangle crystals that each reflect differently (feathered dendrites, a facet
    tilt of their own), grain boundaries, dull white oxide in patches"""
    N = Noise(rng)
    X, Y = coords()
    n = 3200
    d1, d2, idx, pts = worley(rng, n)
    lum_c, gl_c, ang_c = rng.normal(0, 1, n), rng.normal(0, 1, n), rng.integers(0, 6, n)
    tx, ty = rng.normal(0, 1, n), rng.normal(0, 1, n)
    dirs = np.stack([N.blob(8, 0.9, angle=k * np.pi / 6) for k in range(6)])
    feather = np.take_along_axis(dirs, ang_c[idx][None], axis=0)[0]
    boundary = smooth(1.8, 0.0, d2 - d1)
    lum = 1 + 0.05 * lum_c[idx] + 0.028 * feather - 0.05 * boundary + 0.018 * N.fbm(160, 3)
    colour = np.array([0.865, 0.87, 0.875]) * lum[..., None]
    gloss = 0.5 + 0.12 * gl_c[idx] + 0.03 * feather
    # oxide: dull white, eating the spangle
    ox = smooth(1.0, 2.1, N.fbm(55, 5, gain=0.62))
    dull = smooth(0.2, 1.6, N.fbm(200, 2)) * 0.5
    colour = mix(colour, np.array([0.95, 0.95, 0.94]) * (1 + 0.04 * N.blob(2.0))[..., None], 0.85 * ox)
    colour *= (1 - 0.06 * dull)[..., None]
    gloss = gloss * (1 - 0.8 * ox) + 0.1 * ox - 0.08 * dull
    colour *= (1 - 0.15 * N.specks(0.004, 0.6))[..., None]
    # each crystal's facet tilt, as a slope added to the normals
    tilt = 0.035 * (1 - ox)
    extra = (tilt * tx[idx], tilt * ty[idx])
    h = 0.004 * boundary + 0.006 * feather + 0.03 * ox * N.blob(3.0)
    return colour, np.clip(gloss, 0.05, 0.85), h, extra


@layer("grating", (0.3, 0.3), tinted=True, bump=1.0, cap=1.4)
def grating(rng):
    """Galvanised bar grating seen from above, 0.3 m: ten serrated bearing bars along u (30 mm), three twisted cross
    bars along v (100 mm), the openings dark and deep"""
    N = Noise(rng)
    X, Y = coords()
    pb, pc = S / 10.0, S / 3.0
    hb, hc = 2.6 / 0.293, 3.1 / 0.293
    db = np.abs(wrapd(Y - pb / 2, pb))
    dc = np.abs(wrapd(X - pc / 2, pc))
    mb = smooth(hb + 0.7, hb - 0.7, db)
    mc = smooth(hc + 0.7, hc - 0.7, dc)
    bars = np.maximum(mb, mc)
    edge_d = np.minimum(db - hb, dc - hc)
    hole = 1 - bars
    top_b = np.sqrt(np.clip(1 - (db / (hb + 1.5)) ** 4, 0, 1))
    top_c = np.sqrt(np.clip(1 - (dc / (hc + 1.5)) ** 4, 0, 1))
    twist = 0.5 + 0.5 * np.sin(2 * np.pi * (Y / 41.0 + wrapd(X - pc / 2, pc) / 14.0))
    hcross = top_c * (0.85 + 0.15 * twist)
    # serrations: shallow notches across the bearing bars' tops, 48 a repeat
    notch = smooth(1.8, 1.0, np.abs(wrapd(X, S / 48.0))) * mb * (1 - mc)
    h = 3.0 * np.maximum(top_b * (1 - 0.12 * notch), hcross) - 3.0
    h = np.where(edge_d > 2.0, -3.0, h)
    h = ndimage.gaussian_filter(h, 1.0, mode="wrap")
    zinc = 0.89 * (1 + 0.045 * N.blob(3.0) + 0.035 * N.fbm(50, 3) + 0.025 * N.blob(1.0) + 0.03 * N.fbm(200, 2))
    polish = np.exp(-(db / (hb * 0.55)) ** 2) * mb * smooth(-0.6, 1.0, N.fbm(80, 2, sy=8))
    zinc = zinc * (1 + 0.07 * polish) * (1 - 0.12 * notch)
    rim = smooth(-4.0, 0.0, edge_d) * bars
    zinc = zinc * (1 - 0.1 * rim)
    junction = mb * mc
    zinc = zinc * (1 - 0.12 * junction * (0.5 + 0.5 * N.blob(1.5))) * (1 - 0.06 * twist * mc * (1 - mb))
    grime = smooth(0.3, 1.8, N.fbm(40, 3)) * smooth(-1.0, 1.5, edge_d + 1.0)
    zinc = zinc * (1 - 0.18 * grime)
    e = np.maximum(edge_d, 0)
    below = 0.03 * smooth(-0.5, 1.5, N.fbm(120, 2))
    pit = 0.04 + 0.2 * np.exp(-e / 9.0) + below + 0.01 * N.blob(4.0)
    v = zinc * bars + pit * hole
    colour = grey(v) * np.array([0.995, 1.0, 1.005])
    gloss = (0.42 + 0.2 * polish - 0.15 * grime - 0.06 * notch) * bars + 0.04 * hole
    return colour, np.clip(gloss, 0, 1), h


@layer("checker_plate", (0.4, 0.4), tinted=True, bump=1.0, cap=1.2)
def checker_plate(rng):
    """Steel tread plate, 0.4 m: raised lenses at alternate diagonals on a 25 mm grid, tops polished by feet, grime
    round their feet"""
    N = Noise(rng)
    X, Y = coords()
    p = S / 16.0
    i, j = np.floor(X / p), np.floor(Y / p)
    lx, ly = X - (i + 0.5) * p, Y - (j + 0.5) * p
    sgn = np.where((i + j) % 2 == 0, 1.0, -1.0)
    al = (lx + sgn * ly) / math.sqrt(2)
    ac = (lx - sgn * ly) / math.sqrt(2)
    L, Wd = 30.0, 7.2
    t = np.clip(al / L, -1, 1)
    hw = Wd * (1 - t ** 2) ** 0.7 + 1e-3
    q = ac / hw
    body = np.clip(1 - q ** 2, 0, 1) * np.clip(1 - (al / L) ** 2, 0, 1)
    lens = np.sqrt(body) * (1 - (al / L) ** 2).clip(0, 1) ** 0.3
    lens = ndimage.gaussian_filter(lens, 0.8, mode="wrap")
    mask = smooth(0.02, 0.15, lens)
    top = smooth(0.55, 0.9, lens)
    h = 1.2 * lens + 0.02 * N.blob(3.0)
    mill = N.fbm(30, 3)
    base = 0.875 * (1 + 0.025 * mill + 0.015 * N.fbm(180, 2) + 0.015 * N.blob(1.2))
    wear = smooth(-0.5, 1.2, N.fbm(140, 2))
    scr = Mask()
    for k in range(120):
        x, y = rng.random(2) * S
        a = rng.normal(0.3, 0.35)
        scr.line(wander(rng, x, y, a, int(rng.uniform(3, 12)), 4.0, 0.03), rng.uniform(0.4, 0.9), rng.uniform(60, 200))
    sc = scr.get()
    v = base * (1 + 0.08 * top * wear + 0.05 * sc * mask)
    ring = smooth(0.0, 0.08, lens) * smooth(0.3, 0.1, lens)
    grime = smooth(0.6, 2.0, N.fbm(50, 4)) * (1 - mask)
    v = v * (1 - 0.1 * ring - 0.1 * grime - 0.04 * (1 - mask) * smooth(-1, 1, N.fbm(12, 3)))
    v = v * (1 - 0.25 * N.specks(0.003, 0.7))
    colour = grey(v) * np.array([0.995, 1.0, 1.006])
    gloss = 0.3 + 0.3 * top * wear + 0.08 * sc - 0.12 * grime
    return colour, np.clip(gloss, 0, 1), h


@layer("hazard_stripes", (0.4, 0.4), bump=1.5)
def hazard_stripes(rng):
    """Worn yellow and black floor stripes at 45 degrees, each 100 mm wide along u (2 pairs a repeat), chipped
    through to grey concrete, scuffed and dirty"""
    N = Noise(rng)
    X, Y = coords()
    wob = 0.4 * N.blob(3.0)
    s = (X + Y + wob) % 512.0
    sdist = np.where(s < 256, np.minimum(s, 256 - s), -np.minimum(s - 256, 512 - s)) / math.sqrt(2)
    yel = smooth(-0.7, 0.7, sdist)
    paint_tone = 1 + 0.03 * N.fbm(90, 3) + 0.015 * N.blob(2.0)
    yellow = np.array([0.88, 0.69, 0.09]) * paint_tone[..., None]
    black = np.array([0.055, 0.055, 0.06]) * (1 + 0.15 * N.fbm(60, 2))[..., None]
    colour = mix(black, yellow, yel)
    # wear: patches where traffic crosses, chips with crisp edges inside them
    wear = smooth(0.0, 1.5, N.fbm(170, 3))
    chipn = N.fbm(7, 4, gain=0.6) + 1.1 * wear
    t = np.quantile(chipn, 0.9)
    chip = smooth(t, t + 0.12, chipn)
    small = N.specks(0.012, 0.8) * smooth(-0.5, 0.8, wear)
    chip = np.maximum(chip, small)
    concrete = np.array([0.47, 0.46, 0.44]) * (1 + 0.06 * N.blob(1.0) - 0.08 * N.specks(0.05, 0.5))[..., None]
    # scuffs: dark on yellow, grey abrasion on black
    scuff = smooth(0.5, 2.2, N.fbm(40, 3, sy=10, angle=rng.random() * np.pi)) * (0.5 + 0.5 * wear)
    colour = mix(colour, colour * 0.62, scuff * yel)
    colour = mix(colour, np.array([0.22, 0.22, 0.22]), 0.45 * scuff * (1 - yel))
    dirt = smooth(-0.2, 1.6, N.fbm(110, 4))
    colour = mix(colour, colour * np.array([0.82, 0.78, 0.7]), 0.4 * dirt * yel)
    colour = mix(colour, concrete, chip)
    colour *= (1 - 0.18 * np.clip(wblur(chip, 1.0) - chip, 0, 1))[..., None]
    h = 0.12 * (1 - chip) + 0.01 * N.blob(2.0)
    gloss = (0.42 - 0.12 * scuff - 0.08 * dirt) * (1 - chip) + 0.2 * chip
    return colour, np.clip(gloss, 0, 1), h


@layer("chipboard_deck", (2.4, 2.4), bump=2.0, cap=1.0, edges=True)
def chipboard_deck(rng):
    """Mezzanine flooring of high-density chipboard, 2.4 m: two 2.4 x 1.2 m panels (long seams at v 0 and 0.5,
    butt joints at u 0 and 0.5, staggered), screw rows at the seams and middles, worn glossy and darker where walked"""
    N = Noise(rng)
    X, Y = coords()
    row = (Y >= 512).astype(int)
    tone = np.array([rng.uniform(-0.03, 0.03), rng.uniform(-0.03, 0.03)])[row]
    d1, d2, idx, pts = worley(rng, 52000)
    cell_t = rng.normal(0, 1, len(pts))
    chips = cell_t[idx] * smooth(0.0, 1.2, d2 - d1)
    flake_d, flake_l = Mask(), Mask()
    for k in range(4200):
        x, y = rng.random(2) * S
        L = rng.uniform(1.0, 6.5)
        a = rng.random() * np.pi
        (flake_d if rng.random() < 0.55 else flake_l).line(
            [(x - math.cos(a) * L, y - math.sin(a) * L), (x + math.cos(a) * L, y + math.sin(a) * L)],
            rng.uniform(0.6, 1.8), rng.uniform(90, 255))
    fd, fl = flake_d.get(), flake_l.get()
    low, mid = N.fbm(220, 3), N.fbm(40, 3)
    lum = 1 + tone + 0.055 * chips + 0.06 * N.blob(0.6) + 0.012 * low + 0.012 * mid
    lum *= 1 - 0.28 * fd + 0.18 * fl
    colour = np.array([0.625, 0.535, 0.415]) * lum[..., None]
    colour *= 1 + 0.008 * N.fbm(160, 2)[..., None] * np.array([0.6, 0.0, -0.8])
    wob = 0.4 * N.blob(25)
    dl = np.abs(wrapd(Y + wob, 512))
    de = np.where(row == 0, np.abs(wrapd(X + wob, S)), np.abs(wrapd(X - 512 + wob, S)))
    ds = np.minimum(dl, de)
    seam = np.exp(-(ds / 0.75) ** 2) * (0.75 + 0.25 * smooth(-1, 1, N.blob(6)))
    grime_edge = np.exp(-ds / 4.0)
    colour *= (1 - 0.55 * seam - 0.08 * grime_edge)[..., None]
    screws = []
    for yy in (8.5, 512 - 8.5, 512 + 8.5, S - 8.5, 256.0, 768.0):
        for k in range(8):
            screws.append((64 + 128 * k, yy))
    for k in range(4):
        for xx in (8.5, S - 8.5):
            screws.append((xx, 64 + 128 * k))
        for xx in (512 - 8.5, 512 + 8.5):
            screws.append((xx, 512 + 64 + 128 * k))
    sk, hd = Mask(), Mask()
    rust = Mask()
    for x, y in screws:
        x, y = x + rng.normal(0, 1.2), y + rng.normal(0, 1.2)
        sk.ellipse(x, y, 2.7)
        hd.ellipse(x, y, 1.75)
        if rng.random() < 0.15:
            rust.ellipse(x, y, 1.75)
    skm, hdm, rm = sk.get(), hd.get(), rust.get()
    ringm = np.clip(skm - hdm, 0, 1)
    colour *= (1 - 0.45 * ringm)[..., None]
    colour = mix(colour, np.array([0.55, 0.55, 0.53]) * (1 + 0.1 * N.blob(0.7))[..., None], hdm)
    colour = mix(colour, np.array([0.42, 0.30, 0.20]), 0.7 * rm)
    # traffic: broad, faint darkening and polish where people walk
    traffic = smooth(-0.6, 1.5, N.fbm(300, 2))
    worn = colour * np.array([0.86, 0.84, 0.83])
    worn = mix(worn, grey(worn.mean(-1)), 0.2)
    colour = mix(colour, worn, 0.3 * traffic)
    sc_d, sc_l = Mask(), Mask()
    for k in range(80):
        x, y = rng.random(2) * S
        pts = wander(rng, x, y, rng.random() * 2 * np.pi, int(rng.uniform(3, 12)), 3.0, 0.15)
        (sc_d if rng.random() < 0.65 else sc_l).line(pts, rng.uniform(0.7, 2.4), rng.uniform(50, 150))
    scd, scl = N.blur(sc_d.get(), 0.6), sc_l.get()
    colour *= (1 - 0.28 * scd + 0.1 * scl)[..., None]
    track = np.zeros((S, S))
    yb = 512 + 150 + 7 * np.sin(2 * np.pi * X / S + rng.random() * 6.28) + 3 * np.sin(4 * np.pi * X / S + 1.0)
    for off in (0.0, 213.0):
        dd = np.abs(wrapd(Y - yb - off, S))
        track += np.exp(-(dd / 3.0) ** 2)
    track *= smooth(-0.8, 1.0, N.fbm(60, 2, sy=8))
    colour *= (1 - 0.07 * track)[..., None]
    h = 0.12 * chips + 0.05 * N.blob(0.8) - 0.08 * fd - 1.2 * seam - 0.9 * ringm - 0.4 * hdm + 0.05 * low
    gloss = 0.12 + 0.015 * chips + 0.14 * traffic - 0.06 * seam + 0.25 * hdm * (1 - rm) + 0.04 * track
    return colour, np.clip(gloss, 0, 1), h


@layer("rubber", (0.5, 0.5), tinted=True, bump=1.5)
def rubber(rng):
    """Black rubber (tinted near-black), 0.5 m: fine matte grain, faint bloom, a few polished scuffs and nicks"""
    N = Noise(rng)
    grain = 0.55 * N.blob(1.0) + 0.45 * N.blob(2.6)
    low = N.fbm(160, 3)
    lum = 1 + 0.03 * grain + 0.02 * low
    bloom = smooth(0.8, 2.2, N.fbm(70, 4, gain=0.6))
    v = 0.85 * lum
    v = v + (0.96 - v) * 0.3 * bloom
    scuffs, nicks = Mask(), Mask()
    for k in range(9):
        x, y = rng.random(2) * S
        a = rng.random() * np.pi
        for j in range(int(rng.integers(3, 9))):
            scuffs.line(wander(rng, x + rng.normal(0, 5), y + rng.normal(0, 5), a + rng.normal(0, 0.12),
                               int(rng.uniform(4, 18)), 4.0, 0.04), rng.uniform(0.8, 3.0), rng.uniform(60, 180))
    for k in range(14):
        x, y = rng.random(2) * S
        a = rng.random() * np.pi
        L = rng.uniform(3, 12)
        nicks.line([(x, y), (x + math.cos(a) * L, y + math.sin(a) * L)], rng.uniform(0.5, 1.0), 220)
    sc, nk = N.blur(scuffs.get(), 0.8), nicks.get()
    v = v * (1 + 0.08 * sc) * (1 - 0.35 * nk)
    h = 0.01 * grain + 0.02 * low - 0.15 * nk - 0.01 * sc
    gloss = 0.15 + 0.02 * low - 0.06 * bloom + 0.13 * sc
    return grey(v), np.clip(gloss, 0, 1), h


@layer("plastic", (0.5, 0.5), tinted=True, bump=2.0)
def plastic(rng):
    """Moulded HDPE or PP, 0.5 m: fine spark-eroded stipple, faint flow lines, light whitened scratches"""
    N = Noise(rng)
    X, Y = coords()
    tex = 0.7 * N.blob(1.3) + 0.3 * N.blob(3.0)
    low = N.fbm(200, 3)
    phase = (11 * Y + 3 * X) / S + 0.9 * N.fbm(260, 2) + 0.25 * N.fbm(60, 2)
    bands = np.sin(2 * np.pi * phase)
    lum = 1 + 0.012 * bands + 0.012 * tex + 0.02 * low
    scr = Mask()
    for k in range(90):
        x, y = rng.random(2) * S
        scr.line(wander(rng, x, y, rng.random() * np.pi, int(rng.uniform(4, 30)), 4.0, 0.03),
                 rng.uniform(0.4, 0.9), rng.uniform(60, 200))
    sc = scr.get()
    scuff = Mask()
    for k in range(5):
        x, y = rng.random(2) * S
        a = rng.random() * np.pi
        for j in range(4):
            scuff.line(wander(rng, x + rng.normal(0, 4), y + rng.normal(0, 4), a, int(rng.uniform(4, 12)), 4.0, 0.05),
                       rng.uniform(1.0, 3.5), rng.uniform(40, 110))
    su = N.blur(scuff.get(), 1.0)
    v = 0.855 * lum
    v = v + (0.98 - v) * 0.55 * sc
    v = v * (1 - 0.18 * su) * (1 - 0.1 * N.specks(0.003, 0.6))
    h = 0.02 * tex + 0.03 * low - 0.012 * sc
    gloss = 0.36 + 0.03 * bands + 0.02 * low - 0.14 * sc - 0.06 * su
    return grey(v), np.clip(gloss, 0, 1), h


@layer("cardboard", (0.5, 0.5), bump=2.5, cap=1.0)
def cardboard(rng):
    """Corrugated kraft board, 0.5 m: the liner's cloudy formation and short fibres, the flutes (64 a repeat,
    ridges along u) showing faintly through, a crease, dents, scuffs and a grimy handling mark"""
    N = Noise(rng)
    X, Y = coords()
    form = 0.6 * N.fbm(5, 3) + 0.4 * N.blob(2.2)
    fib = 0.7 * N.blob(5, 0.5, angle=rng.normal(0, 0.15)) + 0.5 * N.blob(4, 0.5, angle=rng.random() * np.pi)
    low, mid = N.fbm(170, 3), N.fbm(32, 3)
    lum = 1 + 0.03 * form + 0.018 * fib + 0.035 * low + 0.018 * mid
    ph = Y * 64.0 / S + 0.12 * N.blob(220, 60)
    fl = 0.5 + 0.5 * np.cos(2 * np.pi * ph)
    glue = np.exp(-(wrapd(ph, 1.0) / 0.07) ** 2)
    lum *= (1 - 0.014 * (1 - fl) - 0.012 * glue)
    colour = np.array([0.585, 0.445, 0.30]) * lum[..., None]
    colour *= 1 + 0.03 * N.fbm(150, 2)[..., None] * np.array([1.0, 0.25, -0.9])
    dk = N.specks(0.004, 0.6)
    fibres = Mask()
    for k in range(200):
        x, y = rng.random(2) * S
        a = rng.normal(0, 0.5)
        L = rng.uniform(2, 8)
        fibres.line([(x, y), (x + math.cos(a) * L, y + math.sin(a) * L)], rng.uniform(0.35, 0.7), rng.uniform(120, 230))
    fm = fibres.get()
    colour *= (1 - 0.4 * dk - 0.3 * fm + 0.05 * N.specks(0.006, 0.6))[..., None]
    crease_h = np.zeros((S, S))
    crease_l = np.zeros((S, S))
    for k in range(2):
        cx, cy = rng.random(2) * S
        a = rng.choice([0.0, np.pi / 2]) + rng.normal(0, 0.06)
        half = rng.uniform(120, 220)
        dxw, dyw = wrapd(X - cx, S), wrapd(Y - cy, S)
        along = dxw * math.cos(a) + dyw * math.sin(a)
        across = -dxw * math.sin(a) + dyw * math.cos(a) + 1.5 * N.blob(30)
        ends = smooth(half, half * 0.6, np.abs(along))
        crease_h += ends * (-0.3 * np.exp(-(across / 1.6) ** 2) + 0.1 * np.exp(-(np.abs(across) - 4.0) ** 2 / 8.0))
        crease_l += ends * np.exp(-(across / 1.2) ** 2)
    colour *= (1 - 0.1 * crease_l)[..., None]
    dent = np.zeros((S, S))
    for k in range(2):
        cx, cy = rng.random(2) * S
        s = rng.uniform(18, 34)
        g = np.exp(-((wrapd(X - cx, S) / s) ** 2 + (wrapd(Y - cy, S) / (s * rng.uniform(0.6, 1.0))) ** 2))
        dent += rng.uniform(0.15, 0.3) * g * (1 + 0.3 * N.blob(5))
    scuff = Mask()
    for k in range(4):
        x, y = rng.random(2) * S
        a = rng.random() * np.pi
        for j in range(int(rng.integers(5, 12))):
            scuff.line(wander(rng, x + rng.normal(0, 8), y + rng.normal(0, 8), a + rng.normal(0, 0.2),
                              int(rng.uniform(3, 10)), 4.0, 0.08), rng.uniform(1.5, 5.0), rng.uniform(60, 160))
    sc = N.blur(scuff.get(), 1.5) * (0.6 + 0.4 * smooth(-1, 1, N.blob(1.5)))
    colour = mix(colour, np.array([0.67, 0.57, 0.45]) * (1 + 0.06 * N.blob(1.2))[..., None], 0.6 * sc)
    smudge = smooth(1.5, 2.6, N.fbm(110, 3)) * (0.7 + 0.3 * smooth(-1, 1, N.fbm(8, 2)))
    colour = mix(colour, colour * np.array([0.8, 0.78, 0.76]), 0.45 * smudge)
    h = 0.01 * form + 0.008 * fib + 0.06 * fl + crease_h - dent + 0.02 * sc * N.blob(1.0) + 0.02 * low
    gloss = 0.1 + 0.01 * form - 0.03 * sc
    return colour, np.clip(gloss, 0, 1), h


def rings(N, X, Y, rng, spacing, extra):
    """Flat-sawn growth rings along u that tile: 0 in the earlywood rising to 1 at each latewood line. The ring
    phase is pushed about by broad fields stretched along the board, strongly enough in places to fold the rings into
    the arches and long eyes of flat-sawn boards; ring widths vary as the field stretches them"""
    n = max(1, round(S / spacing))
    swell = N.fbm(S * 0.4, 2, sy=S * 0.13)
    bulge = np.abs(N.fbm(S * 0.28, 2, sy=S * 0.065))
    drift = sum(rng.uniform(0.6, 1.0) * 2.0 / m * np.sin(2 * np.pi * m * X / S + rng.random() * 6.283) for m in (1, 2))
    fold = 2.0 + 4.0 * smooth(0.0, 1.2, N.fbm(S * 0.5, 2, sy=S * 0.2))
    ph = n * Y / S + 3.0 * swell + fold * bulge + drift + extra
    f = ph - np.floor(ph)
    late = smooth(0.4, 0.93, f) * (1 - smooth(0.93, 1.0, f)) + (1 - smooth(0.0, 0.06, f)) * 0.9
    return wblur(late, 0.55)


@layer("wood", (1.2, 1.2), grain=True, bump=1.6, cap=1.0)
def wood(rng):
    """Rough-sawn pine as on pallets and crates, 1.2 m, grain along u: growth rings arching into cathedrals, knots
    with the grain flowing round them, faint band-saw marks, torn fibres, streaky grey weathering, dirt, checks"""
    N = Noise(rng)
    X, Y = coords()
    knots = []
    extra = np.zeros((S, S))
    for k in range(2):
        kx, ky = rng.random() * S, rng.random() * S
        ru, rv = rng.uniform(17, 27), rng.uniform(12, 18)
        knots.append((kx, ky, ru, rv, k == 1))
        dxw, dyw = wrapd(X - kx, S), wrapd(Y - ky, S)
        extra += rng.uniform(2.5, 4.0) * np.exp(-((dxw / (ru * 3.0)) ** 2 + (dyw / (rv * 1.7)) ** 2))
    late = rings(N, X, Y, rng, 10.0, extra)
    contrast = 0.4 + 0.6 * smooth(-1.2, 1.0, N.fbm(180, 2, sy=50))
    pores = N.blob(24, 0.5)
    colour = np.array([0.70, 0.56, 0.38]) * (1 + 0.035 * N.fbm(220, 3, sy=50) + 0.015 * N.fbm(30, 2, sy=8)
                                             + 0.025 * pores)[..., None]
    colour = mix(colour, colour * np.array([0.80, 0.69, 0.56]), 0.7 * late * contrast)
    sph = (200 * X + 15 * Y) / S + 1.1 * N.fbm(70, 3, sy=160)
    saw = (0.5 + 0.5 * np.sin(2 * np.pi * sph)) ** 2
    sam = smooth(0.2, 1.5, N.fbm(130, 2))
    fz = N.blob(7, 0.6)
    torn = N.specks(0.015, 0.5)
    colour *= (1 - 0.03 * saw * sam + 0.04 * fz + 0.05 * torn)[..., None]
    kn_body = np.zeros((S, S))
    kn_shade = np.zeros((S, S))
    rim = np.zeros((S, S))
    halo = np.zeros((S, S))
    checks = Mask()
    for kx, ky, ru, rv, dead in knots:
        dxw, dyw = wrapd(X - kx, S), wrapd(Y - ky, S)
        e = np.hypot(dxw / ru, dyw / rv) + 0.08 * N.blob(3.0)
        body = smooth(1.05, 0.86, e)
        kn_body = np.maximum(kn_body, body)
        ang = np.arctan2(dyw / rv, dxw / ru)
        streak = 0.5 + 0.5 * np.sin(ang * 11 + 2.5 * N.blob(4))
        kn_shade = np.maximum(kn_shade, body * (0.5 * (1 - e) + 0.3 * streak * e + 0.12 * (0.5 + 0.5 * np.cos(2 * np.pi * e * 2.5))))
        if dead:
            rim = np.maximum(rim, np.exp(-((e - 0.96) / 0.06) ** 2))
        halo = np.maximum(halo, smooth(2.4, 1.0, e) * (1 - body))
        for c in range(int(rng.integers(1, 3))):
            a = rng.random() * 2 * np.pi
            checks.line([(kx + math.cos(a) * ru * 0.2, ky + math.sin(a) * rv * 0.2),
                         (kx + math.cos(a) * ru * 0.9, ky + math.sin(a) * rv * 0.9)], rng.uniform(0.5, 0.9), 200)
    knot_col = np.array([0.52, 0.34, 0.19]) * (1 - 0.4 * kn_shade)[..., None]
    colour = mix(colour, colour * np.array([0.86, 0.78, 0.66]), 0.5 * halo)
    colour = mix(colour, knot_col, kn_body)
    colour *= (1 - 0.45 * rim)[..., None]
    for c in range(2):
        x, y = rng.random(2) * S
        L = int(rng.uniform(15, 50))
        pts = wander(rng, x, y, rng.choice([0, np.pi]) + rng.normal(0, 0.02), L, 4.0, 0.01)
        for i in range(0, len(pts) - 2, 2):
            t = i / len(pts)
            checks.line(pts[i:i + 3], 0.3 + 0.9 * math.sin(math.pi * t), 230, caps=False)
    ck = checks.get()
    # weathering: silver-grey in long streaks along the grain, the grain still showing; dirt in streaks too
    wg = smooth(-0.2, 1.4, N.fbm(260, 3, sy=30)) * (0.7 + 0.3 * smooth(-1, 1, N.blob(40, 4)))
    greyed = grey(colour.mean(-1) * 0.95) * np.array([1.0, 0.985, 0.955])
    colour = mix(colour, greyed, 0.42 * wg)
    dirt = smooth(0.6, 2.0, N.fbm(160, 3, sy=24)) * (0.6 + 0.4 * smooth(-1, 1, N.fbm(12, 2)))
    colour = mix(colour, colour * np.array([0.76, 0.74, 0.72]), 0.45 * dirt)
    colour *= (1 - 0.55 * ck)[..., None]
    h = (0.12 * late * contrast + 0.16 * saw * sam + 0.07 * fz + 0.05 * torn - 0.6 * ck + 0.12 * kn_body
         + 0.02 * pores + 0.03 * N.fbm(60, 2))
    gloss = 0.1 + 0.03 * late - 0.03 * wg + 0.05 * kn_body - 0.02 * dirt
    return colour, np.clip(gloss, 0, 1), h


@layer("stretch_film", (1.0, 1.0), tinted=True, grain=True, bump=1.0, cap=1.0)
def stretch_film(rng):
    """Pallet stretch wrap, 1 m, along u: overlapping bands of milky film with rolled edges, darker where the load
    shows through, long wrinkles at shallow angles, stretch streaks, very glossy"""
    N = Noise(rng)
    X, Y = coords()
    edges = np.sort(rng.random(4) * S)
    layers = np.zeros((S, S))
    rope = np.zeros((S, S))
    for k, e0 in enumerate(edges):
        ye = (e0 + 6 * np.sin(2 * np.pi * X / S + rng.random() * 6.28) + 3 * np.sin(4 * np.pi * X / S + rng.random() * 6.28)
              + 1.5 * N.blob(50, 1))
        d = wrapd(Y - ye, S)
        layers += np.where(d > 0, 1.0, 0.0) * (1 if k % 2 == 0 else -1)
        rope = np.maximum(rope, np.exp(-(d / 1.8) ** 2) * (0.6 + 0.4 * smooth(-1, 1, N.blob(30, 2))))
    layers = (layers - layers.min()) / (layers.max() - layers.min() + 1e-9)
    show = Mask()
    for k in range(10):
        x, y = rng.random(2) * S
        w, hgt = rng.uniform(120, 360), rng.uniform(80, 260)
        show.poly([(x, y), (x + w, y), (x + w, y + hgt), (x, y + hgt)], rng.uniform(60, 180))
    sh = N.blur(show.get(), 22.0)
    wr = 0.0
    for a in (-0.12, -0.04, 0.03, 0.1):
        wr = wr + (1 - np.abs(N.blob(110, 2.5, angle=a))) ** 3
    wr = wr / 4.0
    fine = N.blob(40, 1.0)
    streak = N.blob(320, 0.6)
    v = 0.84 + 0.06 * layers + 0.012 * streak + 0.015 * N.fbm(200, 3) + 0.03 * wr
    v = v * (1 - 0.14 * sh * (1.1 - layers)) + 0.06 * rope
    v = v * (1 - 0.12 * N.specks(0.0015, 0.7))
    h = 0.3 * wr + 0.03 * fine + 0.35 * rope + 0.05 * layers
    gloss = 0.84 + 0.04 * N.fbm(100, 2) - 0.04 * rope - 0.03 * wr
    return grey(v), np.clip(gloss, 0.75, 0.9), h


@layer("fabric", (0.2, 0.2), tinted=True, bump=1.0, cap=1.0)
def fabric(rng):
    """Office-chair upholstery, 0.2 m: a 2/2 basket weave of heathered yarns (1 mm), slight fuzz and a few pills"""
    N = Noise(rng)
    X, Y = coords()
    pitch = S / 200.0
    ut, vt = X / pitch, Y / pitch
    iu, iv = np.floor(ut).astype(int), np.floor(vt).astype(int)
    fu, fv = ut - iu, vt - iv
    over = ((iu // 2 + iv // 2) % 2) == 0
    across_w = np.sin(np.pi * fu) ** 0.7
    across_f = np.sin(np.pi * fv) ** 0.7
    float_w = np.sin(np.pi * ((vt / 2.0) % 1.0)) ** 0.5
    float_f = np.sin(np.pi * ((ut / 2.0) % 1.0)) ** 0.5
    hw = across_w * (0.6 + 0.4 * float_w)
    hf = across_f * (0.6 + 0.4 * float_f)
    hgt = np.where(over, hw, hf)
    tw = np.where(over, np.sin(2 * np.pi * (vt * 2.3 + fu * 1.2)), np.sin(2 * np.pi * (ut * 2.3 + fv * 1.2)))
    tone_w, tone_f = rng.normal(0, 1, 200), rng.normal(0, 1, 200)
    tone = np.where(over, tone_w[iu % 200], tone_f[iv % 200])
    heather = np.where(over, N.blob(0.5, 3.0), N.blob(3.0, 0.5))
    v = 0.97 * (1 + 0.012 * tone + 0.06 * heather + 0.02 * tw) * (0.66 + 0.34 * hgt ** 0.6)
    fuzz = N.specks(0.02, 0.5)
    v = v + 0.04 * fuzz
    pills = Mask()
    wornz = smooth(0.3, 1.5, N.fbm(200, 2))
    for k in range(40):
        x, y = rng.random(2) * S
        if rng.random() < wornz[int(y), int(x)]:
            pills.ellipse(x, y, rng.uniform(2.0, 4.0))
    pm = N.blur(pills.get(), 0.8)
    v = v * (1 - 0.04 * wornz) + 0.07 * pm
    v = v * (1 + 0.012 * N.fbm(250, 2))
    h = 0.13 * hgt + 0.01 * heather + 0.05 * pm
    gloss = 0.08 + 0.05 * hgt
    return grey(v), np.clip(gloss, 0, 1), h


@layer("brushed_metal", (0.5, 0.5), tinted=True, grain=True, bump=1.0, cap=1.0)
def brushed_metal(rng):
    """Brushed aluminium or stainless, 0.5 m, along u: fine brushing, a few scratches, soft smudges"""
    N = Noise(rng)
    b1, b2, b3 = N.blob(280, 0.45), N.blob(60, 0.6), N.blob(14, 0.5)
    lum = 1 + 0.025 * b1 + 0.02 * b2 + 0.012 * b3 + 0.015 * N.fbm(220, 3)
    scr = Mask()
    for k in range(30):
        x, y = rng.random(2) * S
        scr.line(wander(rng, x, y, rng.random() * np.pi, int(rng.uniform(5, 50)), 4.0, 0.02), rng.uniform(0.4, 0.8), rng.uniform(80, 200))
    sc = scr.get()
    sm = smooth(0.3, 1.9, N.fbm(70, 4))
    v = 0.86 * lum * (1 - 0.03 * sm - 0.08 * sc)
    h = 0.0035 * (0.3 * b1 + 0.4 * b2 + 0.7 * b3) - 0.006 * sc
    gloss = 0.56 + 0.03 * b1 - 0.12 * sm - 0.1 * sc
    return grey(v), np.clip(gloss, 0, 1), h


@layer("carpet_tile", (1.0, 1.0), tinted=True, bump=1.0, cap=0.9, edges=True)
def carpet_tile(rng):
    """Office carpet tiles, 0.5 m squares (2 x 2 a repeat), loop pile, each quarter-turned to its neighbours"""
    N = Noise(rng)
    X, Y = coords()
    ti, tj = (X // 512).astype(int), (Y // 512).astype(int)
    orient = (ti + tj) % 2
    a = np.where(orient == 0, X, Y)
    b = np.where(orient == 0, Y, X)
    p = 4.0
    r = np.floor(b / p).astype(int)
    fb = b / p - r
    la = a / p + 0.5 * (r % 2)
    k = np.floor(la).astype(int)
    fa = la - k
    tuft = np.sin(np.pi * fb) ** 0.9 * (0.55 + 0.45 * np.sin(np.pi * fa) ** 0.8)
    tile_id = ti + 2 * tj
    table = rng.normal(0, 1, (4, 256, 256))
    dark = (rng.random((4, 256, 256)) < 0.08).astype(float)
    tone = table[tile_id, r % 256, k % 256]
    dk = dark[tile_id, r % 256, k % 256]
    stripe = np.sin(2 * np.pi * b / 64.0 + 1.5 * N.blob(40))
    v = 1.0 * (1 + 0.06 * tone + 0.025 * stripe) * (1 - 0.22 * dk) * (0.78 + 0.22 * tuft)
    v = v * np.where(orient == 0, 1.0, 0.955)
    sd = np.minimum(np.abs(wrapd(X, 512)), np.abs(wrapd(Y, 512)))
    seam = np.exp(-(sd / 0.9) ** 2)
    v = v * (1 - 0.22 * seam)
    soil = smooth(-0.2, 1.5, N.fbm(220, 3))
    v = v * (1 - 0.07 * soil) * (1 - 0.15 * N.specks(0.002, 0.7))
    h = 0.45 * tuft - 0.6 * seam
    gloss = np.where(orient == 0, 0.07, 0.09) + 0.02 * tuft
    return grey(v), np.clip(gloss, 0, 1), h


@layer("blockwork", (0.9, 0.9), tinted=True, bump=1.5, cap=1.0, edges=True)
def blockwork(rng):
    """Painted concrete blockwork, 0.9 m: 440 x 215 blocks in running bond (2 across, 4 courses), the paint over the
    porous face, joints tooled concave"""
    N = Noise(rng)
    X, Y = coords()
    bw, bh = 512.0, 256.0
    jh = 10.0 / 0.879 / 2.0
    course = np.floor(Y / bh).astype(int)
    xs = X + 256.0 * (course % 2)
    fx, fy = xs % bw, Y % bh
    ex, ey = np.minimum(fx, bw - fx), np.minimum(fy, bh - fy)
    jd = np.minimum(ex, ey)
    e = jd - jh + 0.6 * N.fbm(2.0, 3)
    joint = smooth(0.8, -0.8, e)
    jprof = np.clip(1 - (jd / (jh + 0.5)) ** 2, 0, 1)
    block = (course % 4) * 2 + (np.floor(xs / bw).astype(int) % 2)
    btone = rng.normal(0, 1, 8)[block]
    pores = N.specks(0.06, 0.6) + 0.8 * N.specks(0.012, 1.3)
    pores = np.clip(pores, 0, 1)
    face = 0.25 * N.fbm(4.0, 3) + 0.06 * N.fbm(60, 2)
    chips = Mask()
    for k in range(10):
        c = int(rng.integers(0, 4))
        cxk = (int(rng.integers(0, 2)) * bw + rng.uniform(0, bw) - 256.0 * (c % 2)) % S
        cyk = c * bh + rng.choice([jh + 1, bh - jh - 1])
        chips.poly(jagged(cxk, cyk, rng.uniform(2, 6), rng, 10, 0.4, rng.uniform(1, 2.5), 0.0))
    ch = chips.get() * (1 - joint)
    v = 0.9 * (1 + 0.015 * btone + 0.02 * N.fbm(160, 2) + 0.02 * face) * (1 - 0.25 * pores) * (1 - 0.06 * ch)
    v = v * (1 - 0.12 * joint)
    v = v * (1 + 0.04 * np.clip(cavity(face, 3.0), -1, 1))
    h = (1 - joint) * (face - 0.9 * pores - 1.2 * ch) + joint * (-2.4 * jprof + 0.1 * N.blob(1.5))
    gloss = (0.2 - 0.1 * pores) * (1 - joint) + 0.13 * joint
    return grey(v), np.clip(gloss, 0, 1), h


@layer("grp_panel", (1.0, 1.0), tinted=True, bump=1.0, cap=1.0)
def grp_panel(rng):
    """Translucent GRP rooflight, 1 m: the chopped strand mat in the resin, the liner's profile (5 ribs along v),
    bright"""
    N = Noise(rng)
    X, Y = coords()
    lt, dk = Mask(), Mask()
    for k in range(4200):
        x, y = rng.random(2) * S
        a = rng.random() * np.pi
        L = rng.uniform(12, 25)
        pts = [(x - math.cos(a) * L, y - math.sin(a) * L), (x + math.cos(a) * L, y + math.sin(a) * L)]
        (lt if rng.random() < 0.55 else dk).line(pts, rng.uniform(0.7, 1.5), rng.uniform(50, 150), caps=False)
    ls, ds = N.blur(lt.get(), 0.4), N.blur(dk.get(), 0.4)
    pitch = S / 5.0
    prof1 = trapezoid_profile(S, pitch, 12.0, 18.0, 10.0, soft=1.8)
    prof = np.broadcast_to(prof1[None, :], (S, S))
    t = np.abs(wrapd(X, pitch))
    flank = smooth(10, 14, t) * smooth(32, 28, t)
    resin = N.fbm(110, 3)
    v = 0.9 * (1 + 0.06 * ls - 0.07 * ds + 0.02 * resin) * (1 - 0.04 * flank)
    v = v * (1 - 0.2 * N.specks(0.003, 0.6))
    h = prof + 0.012 * (ls - ds) + 0.02 * resin
    gloss = 0.42 + 0.03 * resin
    return grey(v) * np.array([1.0, 1.0, 0.99]), np.clip(gloss, 0, 1), h


def snowflake(m, cx, cy, R, rot, w, design):
    """Draws a six-armed snowflake into a mask"""
    for k in range(6):
        a = rot + k * np.pi / 3
        c, s = math.cos(a), math.sin(a)
        m.line([(cx, cy), (cx + c * R, cy + s * R)], w)
        branches = [(0.38, 0.36), (0.62, 0.28), (0.82, 0.16)] if design == 0 else \
                   [(0.5, 0.42), (0.78, 0.22)] if design == 1 else [(0.3, 0.2), (0.55, 0.34), (0.8, 0.2)]
        for f, L in branches:
            bx, by = cx + c * R * f, cy + s * R * f
            for sgn in (-1, 1):
                b = a + sgn * np.pi / 3
                m.line([(bx, by), (bx + math.cos(b) * R * L, by + math.sin(b) * R * L)], w * 0.8)
        if design == 2:
            m.ellipse(cx + c * R, cy + s * R, w * 1.1)
    if design == 1:
        m.poly([(cx + R * 0.22 * math.cos(rot + k * np.pi / 3 + np.pi / 6), cy + R * 0.22 * math.sin(rot + k * np.pi / 3 + np.pi / 6))
                for k in range(6)])


@layer("wrapping_paper", (0.4, 0.4), bump=1.0)
def wrapping_paper(rng):
    """Christmas wrapping paper, 0.4 m: deep red, printed white snowflakes in a staggered lattice, small gold stars,
    a faint fold"""
    N = Noise(rng)
    X, Y = coords()
    white_m, gold_m = Mask(), Mask()
    big, small = [], []
    for j in range(4):
        for i in range(4):
            big.append((128 + 256 * i + 128 * (j % 2), 128 + 256 * j))
            small.append((256 * i + 128 * (j % 2), 256 * j))
    for x, y in big:
        snowflake(white_m, x, y, rng.uniform(52, 60), rng.random() * np.pi / 3, 5.5, int(rng.integers(0, 3)))
    for x, y in small:
        snowflake(white_m, x, y, rng.uniform(20, 24), rng.random() * np.pi / 3, 3.2, int(rng.integers(0, 3)))
    for j in range(8):
        for i in range(8):
            x, y = 64 + 128 * i + rng.normal(0, 6), 64 + 128 * j + rng.normal(0, 6)
            near_big = min(math.hypot(wrapd(x - bx, S), wrapd(y - by, S)) for bx, by in big)
            near_small = min(math.hypot(wrapd(x - bx, S), wrapd(y - by, S)) for bx, by in small)
            if near_big < 74 or near_small < 36:
                continue
            gold_m.poly(star_pts(x, y, rng.uniform(11, 14), 5.2, rng.random() * np.pi))
    wm, gm = white_m.get(), gold_m.get()
    gm = np.minimum(gm, 1 - wm)
    paper = 1 + 0.025 * N.blob(2.0, 0.6) + 0.025 * N.fbm(160, 2)
    red = np.array([0.56, 0.05, 0.07]) * paper[..., None]
    ink = 0.95 + 0.035 * N.blob(1.4)
    whitec = np.array([0.93, 0.92, 0.90]) * ink[..., None]
    sparkle = N.blob(0.7)
    goldc = np.array([0.82, 0.62, 0.25]) * (1 + 0.12 * sparkle)[..., None]
    colour = mix(red, whitec, wm)
    colour = mix(colour, goldc, gm)
    # a fold across part of it
    fx = rng.random() * S
    dfold = np.abs(wrapd(X - fx - 2 * N.blob(60), S))
    fold = np.exp(-(dfold / 1.6) ** 2) * smooth(-0.5, 0.8, N.fbm(200, 2))
    colour *= (1 - 0.06 * fold)[..., None]
    h = 0.005 * N.blob(2.0) + 0.006 * wm + 0.08 * fold + 0.004 * gm
    gloss = 0.28 * (1 - wm - gm) + 0.24 * wm + np.clip(0.6 + 0.1 * sparkle, 0.45, 0.78) * gm
    return colour, np.clip(gloss, 0, 1), h


@layer("sacking", (0.3, 0.3), tinted=True, bump=1.0, cap=1.0)
def sacking(rng):
    """Woven polypropylene sack, 0.3 m: flat tapes about 3 mm wide (100 a repeat) in plain weave, a sheen along
    each tape, faint creases"""
    N = Noise(rng)
    X, Y = coords()
    pitch = S / 100.0
    ut, vt = X / pitch, Y / pitch
    iu, iv = np.floor(ut).astype(int), np.floor(vt).astype(int)
    fu, fv = ut - iu, vt - iv
    over = ((iu + iv) % 2) == 0
    acr_w = smooth(0.0, 0.14, fu) * smooth(1.0, 0.86, fu)
    acr_f = smooth(0.0, 0.14, fv) * smooth(1.0, 0.86, fv)
    bow_w = np.sin(np.pi * fv) ** 0.6
    bow_f = np.sin(np.pi * fu) ** 0.6
    hw = acr_w * (0.55 + 0.45 * bow_w)
    hf = acr_f * (0.55 + 0.45 * bow_f)
    hgt = np.where(over, hw, hf)
    acr = np.where(over, acr_w, acr_f)
    stri = np.where(over, N.blob(0.6, 45), N.blob(45, 0.6))
    tone = np.where(over, rng.normal(0, 1, 100)[iu % 100], rng.normal(0, 1, 100)[iv % 100])
    v = 0.92 * (1 + 0.03 * tone + 0.025 * stri) * np.where(over, 1.0, 0.975) * (0.55 + 0.45 * acr)
    # creases: soft folds across the sack
    crease = np.zeros((S, S))
    cline = np.zeros((S, S))
    for k in range(3):
        cx, cy = rng.random(2) * S
        a = rng.random() * np.pi
        half = rng.uniform(150, 350)
        dxw, dyw = wrapd(X - cx, S), wrapd(Y - cy, S)
        along = dxw * math.cos(a) + dyw * math.sin(a)
        across = -dxw * math.sin(a) + dyw * math.cos(a) + 3 * N.blob(40)
        ends = smooth(half, half * 0.5, np.abs(along))
        sgn = rng.choice([-1, 1])
        crease += sgn * ends * 0.35 * np.exp(-(across / 9.0) ** 2)
        cline += ends * np.exp(-(across / 2.0) ** 2)
    v = v * (1 - 0.05 * cline) * (1 + 0.02 * N.fbm(220, 2)) * (1 - 0.12 * N.specks(0.003, 0.7))
    h = 0.22 * hgt + 0.01 * stri + crease + 0.12 * N.fbm(200, 2)
    gloss = (0.34 + 0.06 * stri) * acr + 0.08 * (1 - acr)
    return grey(v), np.clip(gloss, 0, 1), h


# ---------------------------------------------------------------------------------------------------- decals

DECALS = ["shipping_label", "fragile", "this_way_up", "recycle", "flammable", "location_label", "pallet_label",
          "warning", "extinguisher_sign", "first_aid", "exit_sign", "aisle_a", "aisle_b", "aisle_c", "aisle_d",
          "brand_stamp"]
PAPER = np.array([0.92, 0.918, 0.905])
KRAFT = np.array([0.585, 0.445, 0.30])
INK = np.array([0.07, 0.07, 0.075])
RED = np.array([0.78, 0.10, 0.10])
GREEN = np.array([0.0, 0.50, 0.29])
BLUE = np.array([0.05, 0.25, 0.60])
YELLOW = np.array([0.95, 0.80, 0.10])
BROWN = np.array([0.30, 0.19, 0.11])


class Cell:
    """One 256 px decal cell drawn at 4x: colour, gloss, and how much is ink (for a stamp's unevenness).
    Coordinates are in the cell's 1x pixels, y down."""

    def __init__(self, bg, gloss, rect):
        self.k = 4
        self.bg, self.gloss0, self.rect = np.asarray(bg, float), gloss, rect
        self.im = Image.new("RGB", (256 * 4, 256 * 4), rgb8(bg))
        self.d = ImageDraw.Draw(self.im)
        self.g = Image.new("L", (256 * 4, 256 * 4), int(round(gloss * 255)))
        self.dg = ImageDraw.Draw(self.g)
        self.ink = Image.new("L", (256 * 4, 256 * 4), 0)
        self.di = ImageDraw.Draw(self.ink)

    def P(self, pts):
        return [(x * self.k, y * self.k) for x, y in pts]

    def poly(self, pts, col, gloss=None):
        self.d.polygon(self.P(pts), fill=rgb8(col))
        self.di.polygon(self.P(pts), fill=255)
        if gloss is not None:
            self.dg.polygon(self.P(pts), fill=int(gloss * 255))

    def rect_(self, x0, y0, x1, y1, col, gloss=None):
        self.poly([(x0, y0), (x1, y0), (x1, y1), (x0, y1)], col, gloss)

    def rrect(self, x0, y0, x1, y1, r, col, gloss=None):
        k = self.k
        box = [x0 * k, y0 * k, x1 * k - 1, y1 * k - 1]
        self.d.rounded_rectangle(box, radius=r * k, fill=rgb8(col))
        self.di.rounded_rectangle(box, radius=r * k, fill=255)
        if gloss is not None:
            self.dg.rounded_rectangle(box, radius=r * k, fill=int(gloss * 255))

    def outline(self, x0, y0, x1, y1, w, col, r=0.0):
        k = self.k
        self.d.rounded_rectangle([x0 * k, y0 * k, x1 * k - 1, y1 * k - 1], radius=r * k, outline=rgb8(col), width=int(round(w * k)))
        self.di.rounded_rectangle([x0 * k, y0 * k, x1 * k - 1, y1 * k - 1], radius=r * k, outline=255, width=int(round(w * k)))

    def ellipse(self, cx, cy, rx, ry, col):
        k = self.k
        self.d.ellipse([(cx - rx) * k, (cy - ry) * k, (cx + rx) * k, (cy + ry) * k], fill=rgb8(col))
        self.di.ellipse([(cx - rx) * k, (cy - ry) * k, (cx + rx) * k, (cy + ry) * k], fill=255)

    def line(self, pts, w, col, caps=True):
        k = self.k
        self.d.line(self.P(pts), fill=rgb8(col), width=int(round(w * k)), joint="curve")
        self.di.line(self.P(pts), fill=255, width=int(round(w * k)), joint="curve")
        if caps:
            for x, y in (pts[0], pts[-1]):
                self.ellipse(x, y, w / 2, w / 2, col)

    def text(self, x, y, txt, face, size, col, anchor="mm", variation=None, spacing=0.0):
        f = font(face, size * self.k, variation)
        if spacing == 0.0:
            self.d.text((x * self.k, y * self.k), txt, font=f, fill=rgb8(col), anchor=anchor)
            self.di.text((x * self.k, y * self.k), txt, font=f, fill=255, anchor=anchor)
            return
        widths = [f.getlength(ch) for ch in txt]
        total = sum(widths) + spacing * self.k * (len(txt) - 1)
        cx = x * self.k - total / 2
        for ch, w in zip(txt, widths):
            self.d.text((cx, y * self.k), ch, font=f, fill=rgb8(col), anchor="lm")
            self.di.text((cx, y * self.k), ch, font=f, fill=255, anchor="lm")
            cx += w + spacing * self.k


def greek(c, x0, y, x1, hgt, rng, col=INK):
    """A line of word-like marks: unreadable text"""
    x = x0
    while x < x1 - hgt * 2:
        w = min(rng.uniform(2.5, 8.0) * hgt, x1 - x)
        xs = x
        while xs < x + w - 0.3:
            lw = min(rng.uniform(0.5, 1.0) * hgt, x + w - xs)
            top = y + (0.0 if rng.random() < 0.25 else 0.25 * hgt)
            c.rect_(xs, top, xs + lw, y + hgt, col)
            xs += lw + 0.22 * hgt
        x += w + rng.uniform(0.9, 1.4) * hgt


def barcode(c, x0, y0, x1, y1, rng, col=INK, modules=95):
    """Bars and spaces of 1 to 4 modules, guard bars at both ends, centred in the box"""
    k = c.k
    total = int((x1 - x0) * k)
    m = max(2, total // modules)
    widths = [1, 1, 1]
    while sum(widths) * m < total - 6 * m:
        widths.append(int(rng.choice([1, 1, 1, 2, 2, 3, 4])))
    if len(widths) % 2 == 0:
        widths.pop()
    widths += [1, 1, 1] if len(widths) % 2 == 1 else [1, 1]
    while sum(widths) * m > total:
        widths.pop(-4)
    x = int(x0 * k) + (total - sum(widths) * m) // 2
    for i, w in enumerate(widths):
        if i % 2 == 0:
            c.d.rectangle([x, int(y0 * k), x + w * m - 1, int(y1 * k)], fill=rgb8(col))
            c.di.rectangle([x, int(y0 * k), x + w * m - 1, int(y1 * k)], fill=255)
        x += w * m


def code2d(c, x0, y0, size, rng, col=INK, n=21):
    k = c.k
    m = int(round(size * k / n))
    grid = rng.random((n, n)) < 0.5
    for fx, fy in ((0, 0), (n - 7, 0), (0, n - 7)):
        for j in range(7):
            for i in range(7):
                r = max(abs(i - 3), abs(j - 3))
                grid[fy + j, fx + i] = r != 2
        for j in range(-1, 8):
            for i in range(-1, 8):
                if 0 <= fy + j < n and 0 <= fx + i < n and (j in (-1, 7) or i in (-1, 7)):
                    grid[fy + j, fx + i] = False
    X0, Y0 = int(x0 * k), int(y0 * k)
    for j in range(n):
        for i in range(n):
            if grid[j, i]:
                c.d.rectangle([X0 + i * m, Y0 + j * m, X0 + (i + 1) * m - 1, Y0 + (j + 1) * m - 1], fill=rgb8(col))
                c.di.rectangle([X0 + i * m, Y0 + j * m, X0 + (i + 1) * m - 1, Y0 + (j + 1) * m - 1], fill=255)


def d_shipping_label(c, rng):
    x0, y0, x1, y1 = c.rect
    greek(c, x0 + 8, y0 + 8, x0 + 90, 3.0, rng)
    greek(c, x0 + 8, y0 + 14, x0 + 80, 3.0, rng)
    greek(c, x0 + 8, y0 + 20, x0 + 70, 3.0, rng)
    c.rect_(x1 - 40, y0 + 6, x1 - 8, y0 + 34, INK)
    for j in range(3):
        greek(c, x1 - 36, y0 + 10 + 8 * j, x1 - 12, 3.4, rng, PAPER)
    c.rect_(x0 + 4, y0 + 40, x1 - 4, y0 + 41.6, INK)
    for j in range(4):
        greek(c, x0 + 8, y0 + 47 + 9 * j, x1 - 20 - rng.uniform(0, 40), 4.4, rng)
    c.rect_(x0 + 4, y0 + 88, x1 - 4, y0 + 89.6, INK)
    barcode(c, x0 + 10, y0 + 95, x1 - 10, y0 + 146, rng)
    greek(c, x0 + 34, y0 + 151, x1 - 34, 3.0, rng)
    c.rect_(x0 + 4, y0 + 160, x1 - 4, y0 + 161.6, INK)
    code2d(c, x1 - 50, y0 + 167, 42, rng)
    for j in range(5):
        greek(c, x0 + 8, y0 + 168 + 8 * j, x1 - 58, 3.0, rng)


def d_fragile(c, rng):
    x0, y0, x1, y1 = c.rect
    c.outline(x0 + 5, y0 + 5, x1 - 5, y1 - 5, 3.2, RED, 3)
    # a broken wine glass: bowl, stem, foot, and the crack through it
    gx, top = x0 + 46, y0 + 22
    bowl = [(gx - 23 * math.cos(a), top + 52 * math.sin(a) ** 1.25) for a in np.linspace(0, np.pi, 40)]
    c.poly([(gx + 23, top)] + bowl[::-1][1:] + [(gx - 23, top)], RED)
    c.rect_(gx - 2.6, top + 50, gx + 2.6, top + 86, RED)
    c.poly([(gx - 20, top + 94), (gx + 20, top + 94), (gx + 6, top + 85), (gx - 6, top + 85)], RED)
    c.line([(gx - 6, top - 1), (gx + 2, top + 13), (gx - 7, top + 22), (gx + 4, top + 34), (gx - 1, top + 42)], 3.4, PAPER, caps=False)
    c.text(x0 + 140, (y0 + y1) / 2 + 1, "FRAGILE", "bahnschrift.ttf", 40, RED, variation="Bold Condensed")


def d_this_way_up(c, rng):
    x0, y0, x1, y1 = c.rect
    c.outline(x0 + 6, y0 + 6, x1 - 6, y1 - 6, 2.4, INK)
    for ax in (x0 + 66, x0 + 134):
        c.rect_(ax - 9, y0 + 70, ax + 9, y0 + 150, INK)
        c.poly([(ax, y0 + 26), (ax + 28, y0 + 76), (ax - 28, y0 + 76)], INK)
    c.rect_(x0 + 30, y0 + 160, x1 - 30, y0 + 172, INK)


def d_recycle(c, rng):
    x0, y0, x1, y1 = c.rect
    cx, cy, R = (x0 + x1) / 2, (y0 + y1) / 2 + 8, 74
    V = [np.array([cx + R * math.cos(-np.pi / 2 + k * 2 * np.pi / 3), cy + R * math.sin(-np.pi / 2 + k * 2 * np.pi / 3)])
         for k in range(3)]
    centre = np.array([cx, cy])
    side = np.linalg.norm(V[1] - V[0])
    rf = 15.0
    tan_d = rf / math.tan(math.radians(30))

    def along(k, t):
        a, b = V[k % 3], V[(k + 1) % 3]
        return a + (b - a) * t

    for k in range(3):
        corner = V[(k + 1) % 3]
        inward = (centre - corner) / np.linalg.norm(centre - corner)
        ac = corner + inward * rf / math.sin(math.radians(30))
        t1 = along(k, 1 - tan_d / side)
        t2 = along(k + 1, tan_d / side)
        a1 = math.atan2(t1[1] - ac[1], t1[0] - ac[0])
        a2 = math.atan2(t2[1] - ac[1], t2[0] - ac[0])
        da = (a2 - a1 + np.pi) % (2 * np.pi) - np.pi
        arc = [tuple(ac + rf * np.array([math.cos(a1 + da * s), math.sin(a1 + da * s)])) for s in np.linspace(0, 1, 12)]
        start = along(k, 0.44)
        q0 = along(k + 1, 0.24)
        c.line([tuple(start)] + arc + [tuple(q0)], 18, BROWN)
        d = (V[(k + 2) % 3] - V[(k + 1) % 3]) / side
        nrm = np.array([-d[1], d[0]])
        tip = q0 + d * 30
        c.poly([tuple(q0 + nrm * 22), tuple(tip), tuple(q0 - nrm * 22)], BROWN)


def d_flammable(c, rng):
    x0, y0, x1, y1 = c.rect
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    r = (x1 - x0) / 2 - 6
    c.poly([(cx, cy - r), (cx + r, cy), (cx, cy + r), (cx - r, cy)], RED)
    r2 = r - 7
    c.line([(cx, cy - r2), (cx + r2, cy), (cx, cy + r2), (cx - r2, cy), (cx, cy - r2)], 2.2, PAPER, caps=False)
    flame(c, cx, cy - 6, 1.0, PAPER, RED)
    c.text(cx, cy + r * 0.62, "3", "bahnschrift.ttf", 34, PAPER, variation="Bold")


def d_location_label(c, rng):
    x0, y0, x1, y1 = c.rect
    c.text((x0 + x1) / 2, y0 + 26, "A-01-2", "bahnschrift.ttf", 40, INK, variation="Bold")
    barcode(c, x0 + 16, y0 + 52, x1 - 16, y1 - 12, rng, modules=80)


def d_pallet_label(c, rng):
    x0, y0, x1, y1 = c.rect
    for j in range(3):
        greek(c, x0 + 8, y0 + 8 + 7 * j, x1 - 30 - 20 * j, 3.2, rng)
    c.rect_(x0 + 4, y0 + 32, x1 - 4, y0 + 33.5, INK)
    greek(c, x0 + 8, y0 + 38, x0 + 100, 7.0, rng)
    c.rect_(x0 + 4, y0 + 50, x1 - 4, y0 + 51.5, INK)
    for j in range(4):
        greek(c, x0 + 8, y0 + 57 + 9 * j, (x0 + x1) / 2 - 6, 3.4, rng)
        greek(c, (x0 + x1) / 2 + 4, y0 + 57 + 9 * j, x1 - 8, 3.4, rng)
    c.rect_(x0 + 4, y0 + 96, x1 - 4, y0 + 97.5, INK)
    barcode(c, x0 + 10, y0 + 104, x1 - 10, y0 + 160, rng)
    greek(c, x0 + 30, y0 + 165, x1 - 30, 3.2, rng)
    c.rect_(x0 + 4, y0 + 174, x1 - 4, y0 + 175.5, INK)
    barcode(c, x0 + 22, y0 + 181, x1 - 22, y0 + 206, rng, modules=70)


def d_warning(c, rng):
    x0, y0, x1, y1 = c.rect
    cx = (x0 + x1) / 2
    top, bot, half = y0 + 10, y1 - 14, (x1 - x0) / 2 - 10
    c.d.polygon(c.P([(cx, top), (cx + half, bot), (cx - half, bot)]), fill=rgb8(INK))
    c.di.polygon(c.P([(cx, top), (cx + half, bot), (cx - half, bot)]), fill=255)
    # inner yellow, inset by the border's width
    inset = 11
    ty = top + inset * 2.1
    by = bot - inset
    hh = (by - ty) / (bot - top) * half
    c.poly([(cx, ty), (cx + hh, by), (cx - hh, by)], YELLOW)
    c.poly([(cx - 8, ty + 36), (cx + 8, ty + 36), (cx + 5, by - 34), (cx - 5, by - 34)], INK)
    c.ellipse(cx, by - 19, 7.5, 7.5, INK)


def d_extinguisher(c, rng):
    x0, y0, x1, y1 = c.rect
    W = np.array([0.96, 0.96, 0.95])
    cx = (x0 + x1) / 2 + 12
    c.rrect(cx - 24, y0 + 62, cx + 24, y1 - 18, 14, W)
    c.rect_(cx - 7, y0 + 46, cx + 7, y0 + 64, W)
    c.rect_(cx - 12, y0 + 40, cx + 8, y0 + 48, W)
    c.line([(cx - 10, y0 + 42), (cx - 34, y0 + 32)], 6, W)
    c.line([(cx + 6, y0 + 44), (cx + 40, y0 + 52), (cx + 46, y0 + 80), (cx + 42, y0 + 140)], 6, W)
    c.poly([(cx + 37, y0 + 136), (cx + 49, y0 + 136), (cx + 47, y0 + 156), (cx + 39, y0 + 156)], W)
    c.rect_(cx - 18, y0 + 96, cx + 18, y0 + 100, RED)
    flame(c, x0 + 40, y0 + 70, 0.62, W, RED)


def d_first_aid(c, rng):
    x0, y0, x1, y1 = c.rect
    W = np.array([0.96, 0.96, 0.95])
    c.outline(x0 + 7, y0 + 7, x1 - 7, y1 - 7, 3.0, W, 4)
    cx, cy = (x0 + x1) / 2, (y0 + y1) / 2
    a, b = 70, 24
    c.rect_(cx - b, cy - a, cx + b, cy + a, W)
    c.rect_(cx - a, cy - b, cx + a, cy + b, W)


def d_exit_sign(c, rng):
    x0, y0, x1, y1 = c.rect
    W = np.array([0.96, 0.96, 0.95])
    # the doorway at the right: a white frame, the opening green
    dx0, dx1, dy0, dy1 = x1 - 78, x1 - 20, y0 + 14, y1 - 14
    c.rect_(dx0, dy0, dx1, dy1, W)
    c.rect_(dx0 + 8, dy0 + 8, dx1 - 8, dy1, GREEN)
    # the running figure heading for it
    hx, hy = x0 + 104, y0 + 30
    c.ellipse(hx, hy, 11, 11, W)
    hip = (hx - 18, hy + 52)
    neck = (hx - 6, hy + 15)
    c.line([neck, hip], 17, W)
    c.line([(neck[0] + 2, neck[1] + 6), (hx + 16, hy + 30), (hx + 30, hy + 20)], 11, W)
    c.line([(neck[0] - 2, neck[1] + 6), (hx - 26, hy + 30), (hx - 42, hy + 22)], 11, W)
    c.line([hip, (hx + 6, hy + 64), (hx + 10, hy + 90)], 12, W)
    c.line([hip, (hx - 32, hy + 74), (hx - 56, hy + 78)], 12, W)


def d_aisle(letter, bg, fg):
    def draw(c, rng):
        x0, y0, x1, y1 = c.rect
        c.outline(x0 + 8, y0 + 8, x1 - 8, y1 - 8, 4.0, fg, 6)
        c.text((x0 + x1) / 2, (y0 + y1) / 2 + 4, letter, "bahnschrift.ttf", 168, fg, variation="Bold")
    return draw


def d_brand_stamp(c, rng):
    x0, y0, x1, y1 = c.rect
    cx = (x0 + x1) / 2
    k = c.k
    cy = y0 + 54
    c.d.ellipse([(cx - 44) * k, (cy - 44) * k, (cx + 44) * k, (cy + 44) * k], outline=rgb8(BROWN), width=6 * k)
    c.di.ellipse([(cx - 44) * k, (cy - 44) * k, (cx + 44) * k, (cy + 44) * k], outline=255, width=6 * k)
    c.d.ellipse([(cx - 36) * k, (cy - 36) * k, (cx + 36) * k, (cy + 36) * k], outline=rgb8(BROWN), width=2 * k)
    c.di.ellipse([(cx - 36) * k, (cy - 36) * k, (cx + 36) * k, (cy + 36) * k], outline=255, width=2 * k)
    c.poly(star_pts(cx, cy + 2, 30, 12.5, 0.0), BROWN)
    c.text(cx, y0 + 124, "NORTH POLE", "bahnschrift.ttf", 31, BROWN, variation="Bold Condensed")
    c.rect_(x0 + 22, y0 + 142, x1 - 22, y0 + 144.5, BROWN)
    c.text(cx, y0 + 160, "LOGISTICS", "bahnschrift.ttf", 21, BROWN, variation="SemiBold", spacing=4.0)


# name: (draw, background, gloss, content rect in cell pixels (x0, y0, x1, y1), printed on kraft)
DECAL_SPECS = {
    "shipping_label": (d_shipping_label, PAPER, 0.2, (54, 20, 202, 236), False),
    "fragile": (d_fragile, PAPER, 0.2, (22, 58, 234, 198), False),
    "this_way_up": (d_this_way_up, PAPER, 0.2, (28, 28, 228, 228), False),
    "recycle": (d_recycle, KRAFT, 0.12, (34, 34, 222, 222), True),
    "flammable": (d_flammable, PAPER, 0.3, (24, 24, 232, 232), False),
    "location_label": (d_location_label, YELLOW, 0.2, (16, 84, 240, 172), False),
    "pallet_label": (d_pallet_label, PAPER, 0.2, (52, 20, 204, 236), False),
    "warning": (d_warning, PAPER, 0.3, (24, 32, 232, 224), False),
    "extinguisher_sign": (d_extinguisher, RED, 0.3, (28, 28, 228, 228), False),
    "first_aid": (d_first_aid, GREEN, 0.3, (28, 28, 228, 228), False),
    "exit_sign": (d_exit_sign, GREEN, 0.3, (16, 64, 240, 192), False),
    "aisle_a": (d_aisle("A", RED, np.array([0.96, 0.96, 0.95])), RED, 0.3, (24, 24, 232, 232), False),
    "aisle_b": (d_aisle("B", GREEN, np.array([0.96, 0.96, 0.95])), GREEN, 0.3, (24, 24, 232, 232), False),
    "aisle_c": (d_aisle("C", BLUE, np.array([0.96, 0.96, 0.95])), BLUE, 0.3, (24, 24, 232, 232), False),
    "aisle_d": (d_aisle("D", YELLOW, INK), YELLOW, 0.3, (24, 24, 232, 232), False),
    "brand_stamp": (d_brand_stamp, KRAFT, 0.12, (20, 40, 236, 216), True),
}


def decal_rects():
    """Each decal's content rect in 0..1 coordinates of the layer, v up from the layer's bottom"""
    out = {}
    for i, name in enumerate(DECALS):
        cx, cy = i % 4, i // 4
        x0, y0, x1, y1 = DECAL_SPECS[name][3]
        px0, py0, px1, py1 = cx * 256 + x0, cy * 256 + y0, cx * 256 + x1, cy * 256 + y1
        out[name] = [round(px0 / S, 6), round(1 - py1 / S, 6), round(px1 / S, 6), round(1 - py0 / S, 6)]
    return out


@layer("decals", (1.0, 1.0), bump=1.0, tiled=False)
def decals(rng):
    """A 4 x 4 sheet of 256 px labels and signs, each inset in its cell with a margin of its own background"""
    N = Noise(rng)
    colour = np.zeros((S, S, 3))
    gloss = np.zeros((S, S))
    h = np.zeros((S, S))
    paper = N.blob(1.3) * 0.6 + N.blob(4.0) * 0.4
    fib = N.blob(3.0, 0.5, angle=0.3)
    for i, name in enumerate(DECALS):
        draw, bg, g0, rect, on_kraft = DECAL_SPECS[name]
        x0, y0, x1, y1 = rect
        assert min(x0, y0, 256 - x1, 256 - y1) >= 16, name
        c = Cell(bg, g0, rect)
        draw(c, np.random.default_rng(zlib.crc32(name.encode())))
        col = np.asarray(c.im.resize((256, 256), Image.BOX), float) / 255.0
        gl = np.asarray(c.g.resize((256, 256), Image.BOX), float) / 255.0
        ink = np.asarray(c.ink.resize((256, 256), Image.BOX), float) / 255.0
        cx, cy = (i % 4) * 256, (i // 4) * 256
        sl = (slice(cy, cy + 256), slice(cx, cx + 256))
        inside = np.zeros((256, 256))
        inside[y0:y1, x0:x1] = 1.0
        pn, fb = paper[sl], fib[sl]
        if on_kraft:
            # printed with a flexo plate on kraft: board fibres, the ink uneven and starved in spots
            starve = smooth(1.6, 2.6, N.blob(2.0)[sl] + 0.6 * N.blob(8.0)[sl])
            kr = KRAFT * (1 + 0.035 * fb + 0.02 * pn)[..., None]
            inkc = BROWN * (1 + 0.08 * pn)[..., None]
            amt = ink * (0.9 - 0.5 * starve) * (0.93 + 0.07 * pn)
            out = mix(kr, inkc, amt)
            gl = gl + 0.03 * amt
            hh = 0.01 * fb + 0.01 * amt
        else:
            out = col * (1 + 0.012 * pn + 0.006 * fb)[..., None]
            hh = 0.008 * pn + 0.004 * fb + 0.004 * ink
        out = mix(np.broadcast_to(bg, (256, 256, 3)), out, inside)
        colour[sl] = out
        gloss[sl] = gl * inside + g0 * (1 - inside)
        h[sl] = hh * inside
    return colour, np.clip(gloss, 0, 1), h


# ---------------------------------------------------------------------------------------------------- building

def build(name):
    """One layer: colour, gloss, height (mm) and its normals"""
    L = LAYERS[name]
    rng = np.random.default_rng(zlib.crc32(name.encode()))
    out = L["fn"](rng)
    colour, gloss, height = out[:3]
    extra = out[3] if len(out) > 3 else None
    colour = np.clip(np.asarray(colour, float), 0.0, 1.0)
    gloss = np.clip(np.broadcast_to(np.asarray(gloss, float), (S, S)), 0.0, 1.0)
    height = np.asarray(height, float)
    mmu, mmv = L["metres"][0] * 1000.0 / S, L["metres"][1] * 1000.0 / S
    soft = ndimage.gaussian_filter(height, 0.6, mode="wrap" if L["tiled"] else "nearest")
    nrm = normal_map(soft, mmu, mmv, L["bump"], L["cap"], wrap=L["tiled"], extra=extra)
    return colour, gloss, height, nrm


def seam_ratio(a, edges=False):
    """How much the wrap-around edge stands out. Two tests, the worse returned: (1) on a version blurred by 3 px
    (wrapping), the step across the edge against the 99th percentile of the steps between neighbouring columns and
    rows inside: a broken wrap leaves a step in the low frequencies, while a thin feature drawn across the edge (a
    seam, a joint) blurs away; (2) the raw step across the edge against the largest raw step inside (scaled so 1.5
    is the limit for both). Raw steps under 0.75 of an 8-bit level are ignored."""
    a = a.astype(np.float64)
    if a.ndim == 2:
        a = a[..., None]
    worst = 0.0
    low = ndimage.gaussian_filter(a, (3, 3, 0), mode="wrap")
    for axis in (0, 1):
        for arr, test in ((low, "p99"), (a, "max")):
            d = np.abs(np.diff(arr, axis=axis)).mean(axis=1 - axis).mean(-1)
            edge = (np.abs(arr[:, 0] - arr[:, -1]) if axis == 1 else np.abs(arr[0] - arr[-1])).mean()
            ref = (d.max() if edges else np.percentile(d, 99)) if test == "p99" else d.max() / 1.5
            if test == "p99" or edge > 0.75:     # a raw step under 0.75 of an 8-bit level is quantisation
                worst = max(worst, edge / (ref + 1e-9))
    return worst


def render(name):
    """Builds one layer in a worker: 8-bit albedo+gloss, normals, the lit preview, and figures to print"""
    t0 = time.time()
    colour, gloss, height, nrm = build(name)
    rgba = np.concatenate([to8(colour), to8(gloss)[..., None]], axis=-1)
    n8 = to8(nrm * 0.5 + 0.5)
    if name == "white":
        n8[...] = (128, 128, 255)
    n8 = np.concatenate([n8, np.full((S, S, 1), 255, np.uint8)], axis=-1)
    lit = to8(shade_preview(colour, gloss, nrm))
    tilt = np.degrees(np.arccos(np.clip(nrm[..., 2], -1, 1)))
    stats = dict(rgb=[float(v) for v in (rgba[..., :3].reshape(-1, 3).mean(0) / 255.0)],
                 mean=float(rgba[..., :3].mean() / 255.0),
                 gloss=(float(gloss.min()), float(gloss.mean()), float(gloss.max())),
                 tilt=(float(tilt.mean()), float(np.percentile(tilt, 99))),
                 seconds=time.time() - t0)
    if LAYERS[name]["tiled"]:
        e = LAYERS[name]["edges"]
        stats["seam"] = max(seam_ratio(rgba[..., :3], e), seam_ratio(rgba[..., 3], e), seam_ratio(n8[..., :2], e))
    return dict(rgba=rgba, n8=n8, lit=lit, stats=stats)


def check_convention():
    """A dome's upper side must face +v (green over 128), its right side +u (red over 128)"""
    X, Y = coords(64)
    h = 5.0 * np.exp(-((X - 32) ** 2 + (Y - 32) ** 2) / 60.0)
    n = normal_map(h, 1.0, 1.0, wrap=True)
    assert n[24, 32, 1] > 0.05 and n[40, 32, 1] < -0.05, "the normal map's green is not +v"
    assert n[32, 40, 0] > 0.05 and n[32, 24, 0] < -0.05, "the normal map's red is not +u"


def label(im, text, x, y, size=16):
    d = ImageDraw.Draw(im)
    f = font("arialbd.ttf", size)
    w = f.getlength(text)
    d.rectangle([x, y, x + w + 6, y + size + 5], fill=(0, 0, 0))
    d.text((x + 3, y + 1), text, font=f, fill=(255, 255, 0))


def contact(images, names, side):
    """A labelled 6 x 4 contact sheet of layer images (uint8 arrays) shrunk to `side` px"""
    sheet = Image.new("RGB", (COLS * side, ROWS * side), (0, 0, 0))
    for i, (im, name) in enumerate(zip(images, names)):
        a = im if im.ndim == 3 else np.repeat(im[..., None], 3, -1)
        p = Image.fromarray(a[..., :3]).resize((side, side), Image.BOX)
        sheet.paste(p, ((i % COLS) * side, (i // COLS) * side))
        label(sheet, "%d %s" % (i, name), (i % COLS) * side + 4, (i // COLS) * side + 4)
    return sheet


def repeat(a, n, side):
    t = np.tile(a, (n, n, 1))
    return Image.fromarray(t).resize((side, side), Image.BOX)


def preview_only(out, name, r):
    rgba, lit = r["rgba"], r["lit"]
    g = np.repeat(rgba[..., 3:4], 3, -1)
    Image.fromarray(np.concatenate([rgba[..., :3], lit, g], axis=1)).save(os.path.join(out, "only-%s.png" % name))
    c0 = S // 2 - 256
    crop = np.concatenate([rgba[c0:c0 + 512, c0:c0 + 512, :3], lit[c0:c0 + 512, c0:c0 + 512]], axis=1)
    Image.fromarray(crop).save(os.path.join(out, "only-%s-crop.png" % name))
    if LAYERS[name]["tiled"]:
        t2 = repeat(lit, 2, 1024)
        t4 = repeat(rgba[..., :3], 4, 1024)
        both = Image.new("RGB", (2048, 1024))
        both.paste(t2, (0, 0))
        both.paste(t4, (1024, 0))
        both.save(os.path.join(out, "only-%s-tile.png" % name))


def previews(out, results):
    os.makedirs(out, exist_ok=True)
    names = ORDER
    contact([results[n]["rgba"][..., :3] for n in names], names, 256).save(os.path.join(out, "sheet.png"))
    contact([results[n]["rgba"][..., 3] for n in names], names, 256).save(os.path.join(out, "gloss.png"))
    contact([results[n]["lit"] for n in names], names, 256).save(os.path.join(out, "lit.png"))
    tiled = [n for n in names if LAYERS[n]["tiled"] and n != "white"]
    side = 512
    sheet = Image.new("RGB", (COLS * side, ((len(tiled) + COLS - 1) // COLS) * side), (0, 0, 0))
    for i, n in enumerate(tiled):
        sheet.paste(repeat(results[n]["lit"], 2, side), ((i % COLS) * side, (i // COLS) * side))
        label(sheet, n, (i % COLS) * side + 4, (i // COLS) * side + 4)
    sheet.save(os.path.join(out, "tiles.png"))
    for n in FULL:
        r = results[n]
        Image.fromarray(np.concatenate([r["rgba"][..., :3], r["lit"]], axis=1)).save(os.path.join(out, "full-%s.png" % n))
    for n in ("concrete_floor", "liner_sheet", "chipboard_deck", "wood", "cardboard", "paint_steel"):
        repeat(results[n]["rgba"][..., :3], 4, 1024).save(os.path.join(out, "rep4-%s.png" % n))


def report(name, st):
    tag = "tinted" if LAYERS[name]["tinted"] else "colour"
    seam = st.get("seam")
    flag = "" if seam is None or seam <= 1.5 else "   <-- SEAM?"
    print("  %-15s %s rgb %.2f %.2f %.2f (mean %.2f)  gloss %.2f/%.2f/%.2f  tilt %4.1f p99 %4.1f deg  %s %4.1fs%s" % (
        name, tag, st["rgb"][0], st["rgb"][1], st["rgb"][2], st["mean"], st["gloss"][0], st["gloss"][1], st["gloss"][2],
        st["tilt"][0], st["tilt"][1], "seam %.2f" % seam if seam is not None else "untiled  ", st["seconds"], flag))


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--preview", default=None)
    parser.add_argument("--only", default=None)
    args = parser.parse_args()
    assert sorted(LAYERS) == sorted(ORDER), set(LAYERS) ^ set(ORDER)
    check_convention()
    t0 = time.time()
    names = args.only.split(",") if args.only else ORDER
    for n in names:
        assert n in LAYERS, "no layer named %s" % n
    workers = max(1, min(len(names), os.cpu_count() or 4, 8))
    with ProcessPoolExecutor(max_workers=workers) as ex:
        results = dict(zip(names, ex.map(render, names)))
    bad = []
    for n in names:
        report(n, results[n]["stats"])
        if results[n]["stats"].get("seam", 0) > 1.5:
            bad.append(n)
    if args.only:
        out = args.preview or PREVIEW
        os.makedirs(out, exist_ok=True)
        for n in names:
            preview_only(out, n, results[n])
        print("previews in %s (%.1f s)" % (out, time.time() - t0))
        return 1 if bad else 0

    albedo = np.zeros((ROWS * S, COLS * S, 4), np.uint8)
    normals = np.zeros((ROWS * S, COLS * S, 4), np.uint8)
    for i, n in enumerate(ORDER):
        r, c = divmod(i, COLS)
        albedo[r * S:(r + 1) * S, c * S:(c + 1) * S] = results[n]["rgba"]
        normals[r * S:(r + 1) * S, c * S:(c + 1) * S] = results[n]["n8"]
    # checks: each layer lands in its own cell; white's normals are flat; decal margins are their background
    for i, n in enumerate(ORDER):
        r, c = divmod(i, COLS)
        assert (albedo[r * S + 512, c * S + 512] == results[n]["rgba"][512, 512]).all(), n
    assert (normals[:S, :S, :3] == (128, 128, 255)).all()
    rects = decal_rects()
    dr, dc = divmod(ORDER.index("decals"), COLS)
    dec = albedo[dr * S:(dr + 1) * S, dc * S:(dc + 1) * S]
    for i, n in enumerate(DECALS):
        u0, v0, u1, v1 = rects[n]
        px0, px1 = int(round(u0 * S)), int(round(u1 * S))
        py0, py1 = int(round((1 - v1) * S)), int(round((1 - v0) * S))
        assert (px0, py0) == ((i % 4) * 256 + DECAL_SPECS[n][3][0], (i // 4) * 256 + DECAL_SPECS[n][3][1]), n
        cell = dec[(i // 4) * 256:(i // 4 + 1) * 256, (i % 4) * 256:(i % 4 + 1) * 256].astype(int)
        mask = np.ones((256, 256), bool)
        x0, y0, x1, y1 = DECAL_SPECS[n][3]
        mask[y0:y1, x0:x1] = False
        bg = np.array(rgb8(DECAL_SPECS[n][1]) + (int(round(DECAL_SPECS[n][2] * 255)),))
        assert (np.abs(cell[mask] - bg).max() <= 1), "decal %s's margin is not its background" % n
    os.makedirs(OUT, exist_ok=True)
    t1 = time.time()
    Image.fromarray(albedo, "RGBA").save(os.path.join(OUT, "WarehouseAlbedo.png"), compress_level=6)
    Image.fromarray(normals, "RGBA").save(os.path.join(OUT, "WarehouseNormals.png"), compress_level=6)
    meta = {"size": S, "columns": COLS, "rows": ROWS, "names": ORDER,
            "metres": [list(LAYERS[n]["metres"]) for n in ORDER],
            "tinted": [LAYERS[n]["tinted"] for n in ORDER],
            "grain": [LAYERS[n]["grain"] for n in ORDER],
            "decals": rects}
    with open(os.path.join(OUT, "WarehouseLayers.json"), "w") as f:
        json.dump(meta, f, indent=1)
    print("wrote the warehouse's albedo, normals and layers into %s (saving %.1f s)" % (OUT, time.time() - t1))
    if args.preview:
        previews(args.preview, results)
        print("previews in %s" % args.preview)
    print("done in %.1f s" % (time.time() - t0))
    if bad:
        print("SEAM WARNINGS: %s" % ", ".join(bad))
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
