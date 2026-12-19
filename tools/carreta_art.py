"""La Carreta's textures for the summit restaurant of the public build (LaCarretaPuzzle.cs): every surface drawn in code
into one atlas with a normal map in the same layout, exactly as tools/pizzeria_art.py does for Cast Iron Pizza, whose
helpers and whose plain materials (steel, concrete, paving, glass ...) this uses.

    python tools/carreta_art.py [--preview DIR] [--only NAME,NAME]

Writes unity/Assets/Textures/Carreta/CarretaAtlas.png, CarretaNormals.png, CarretaAtlas.json (see pizzeria_art.py for
the format: alpha is gloss, 8 x 8 cells of 512 px, rects 3 px inside their cells).

The restaurant is La Carreta Mexican Restaurant of Madison Heights, Virginia (the user's choice, 2026-12-18). Nothing
here is a copy of a photograph: the surfaces were looked at in the restaurant's public photos and drawn afresh in code:
saltillo floor tiles with small dark insets, varnished knotty pine, a wall of mixed Talavera tiles, clay barrel roof
tiles, stacked stone, the wall painting of the cart (a driver in a sombrero, a load of produce, a donkey, a saguaro and
terraced hills under the name, in a frame of painted blocks), the dark road sign with the name in red script, a specials
chalkboard, papel picado, a serape's stripes, rattan, and plates of food seen from above.
"""
import math
import os

import numpy as np

import pizzeria_art as pa
from pizzeria_art import C, Mask, Noise, Pic, blur, cavity, coords, mix, smooth, surface, worley, wrapd

pa.OUT = os.path.join(pa.REPO, "unity", "Assets", "Textures", "Carreta")

pa.LAYOUT = {
    "white": (0, 0, 1, 1), "stucco": (1, 0, 1, 1), "saltillo": (2, 0, 1, 1), "pine": (3, 0, 1, 1),
    "talavera": (4, 0, 1, 1), "roof_tile": (5, 0, 1, 1), "stone_stack": (6, 0, 1, 1), "vinyl": (7, 0, 1, 1),
    "wood_dark": (0, 1, 1, 1), "ceiling_black": (1, 1, 1, 1), "concrete": (2, 1, 1, 1), "stainless": (3, 1, 1, 1),
    "stainless_baffle": (4, 1, 1, 1), "pipe_iron": (5, 1, 1, 1), "paving": (6, 1, 1, 1), "timber": (7, 1, 1, 1),
    "trim_white": (0, 2, 1, 1), "glass_plain": (1, 2, 1, 1), "tile_white": (2, 2, 1, 1), "serape": (3, 2, 1, 1),
    "woven": (4, 2, 1, 1), "counter_planks": (5, 2, 1, 1), "copper": (6, 2, 1, 1), "papel_picado": (7, 2, 1, 1),
    "mural": (0, 3, 4, 2), "door_pine": (4, 3, 1, 2), "sign_pole": (5, 3, 2, 1), "chalk_specials": (7, 3, 1, 1),
    "sun_mirror": (5, 4, 1, 1), "tv_soccer": (6, 4, 1, 1), "exit_sign": (7, 4, 1, 1),
    "chips_top": (0, 5, 1, 1), "salsa_top": (1, 5, 1, 1), "fajita_top": (2, 5, 1, 1), "plate_top": (3, 5, 1, 1),
    "wreath": (4, 5, 1, 1), "poinsettia": (5, 5, 1, 1), "menu_cover": (6, 5, 1, 1), "pinata_paper": (7, 5, 1, 1),
    "blinds": (0, 6, 1, 1), "gift_wrap": (1, 6, 1, 1), "ceiling_tuft": (2, 6, 1, 1), "tv_football": (3, 6, 1, 1),
    "bark": (4, 6, 1, 1), "flock": (5, 6, 1, 1), "collar_bull": (6, 6, 2, 1),
}

COOPER, BRUSH, HAND, SCRIPT = "COOPBL.TTF", "BRUSHSCI.TTF", "Inkfree.ttf", "segoescb.ttf"
CLAY = C(184, 96, 58)


# ------------------------------------------------------------------------------------------------ materials

@surface("stucco", metres=(2.0, 2.0))
def stucco(W, H, rng):
    """Trowelled stucco, nearly white so the builder's vertex colours tint it (cream outside, gold inside): 2 m"""
    N = Noise(W, H, rng)
    sweep = N.fbm(70, 4, sy=26, angle=0.5) * 0.6 + N.fbm(40, 3, sy=18, angle=-0.9) * 0.4
    grit = N.blob(0.8)
    pits = N.specks(0.03, 1.3)
    h = 1.6 * sweep + 0.35 * grit - 1.2 * pits
    shade = 1 + 0.035 * sweep + 0.02 * grit - 0.08 * pits + 0.03 * np.clip(cavity(h, 4), -2, 1)
    colour = C(240, 236, 228) * shade[..., None]
    return np.clip(colour, 0, 1), 0.08 + 0.03 * smooth(0, 1, sweep), h


@surface("saltillo", metres=(1.2, 1.2))
def saltillo(W, H, rng):
    """The floor: square terracotta tiles, 30 cm, each its own shade of clay, wide sanded joints, and a small dark
    diamond inset where four tiles meet: 1.2 m (4 x 4 tiles)"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    n = 4
    cell = W / n
    u, v = X / cell, Y / cell
    iu, iv = np.floor(u).astype(int) % n, np.floor(v).astype(int) % n
    fu, fv = u - np.floor(u), v - np.floor(v)
    edge = np.minimum(np.minimum(fu, 1 - fu), np.minimum(fv, 1 - fv)) * cell          # px to the tile's edge
    # the diamond at every corner (corners are at the cell grid's nodes)
    du, dv = np.abs(wrapd(X, cell)), np.abs(wrapd(Y, cell))
    dia = (du + dv)                                                                    # L1 distance to the node, px
    r_in = cell * 0.13
    inset = smooth(r_in, r_in - 1.6, dia)
    gap = smooth(r_in + 3.6, r_in + 1.8, dia) * (1 - inset)                            # the joint round the inset
    ragged = edge - 2.6 + 0.7 * N.fbm(2.5, 3)
    face = smooth(-0.3, 1.2, ragged) * (1 - gap) * (1 - inset)
    tint = rng.random((n, n, 3))
    t = tint[iv, iu]
    base = mix(C(178, 92, 56), C(206, 124, 78), t[..., 0:1]) * (0.94 + 0.12 * t[..., 1:2])
    cloud = N.fbm(34, 4)
    colour = base * (1 + 0.07 * cloud + 0.03 * N.blob(0.7))[..., None]
    colour = mix(colour, C(150, 70, 44), 0.25 * smooth(0.4, 1.6, N.fbm(18, 3)))        # darker fired patches
    colour = mix(colour, C(226, 168, 120), 0.3 * N.specks(0.05, 1.5))                  # pale lime pops
    joint = C(96, 84, 72) * (1 + 0.1 * N.blob(0.8))[..., None]
    colour = mix(joint, colour, face)
    slate = C(44, 52, 70) * (1 + 0.12 * N.fbm(6, 2))[..., None]
    colour = mix(colour, slate, inset)
    pillow = smooth(0.0, cell * 0.22, edge)
    h = 2.6 * face * pillow + 0.45 * face * N.fbm(14, 3) + 2.2 * inset + 0.2 * N.blob(0.7)
    colour *= (1 + 0.05 * np.clip(cavity(h, 3), -2, 1))[..., None]
    gloss = 0.08 + 0.34 * face * (0.8 + 0.2 * smooth(-1, 1, cloud)) + 0.55 * inset
    return np.clip(colour, 0, 1), np.clip(gloss, 0, 1), h


@surface("pine", metres=(1.2, 1.2))
def pine(W, H, rng):
    """Varnished knotty pine boards running along u, six to the tile (20 cm), V-grooved, honey coloured: 1.2 m"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    boards = 6
    bh = H / boards
    k = np.floor(Y / bh).astype(int) % boards
    fy = Y / bh - np.floor(Y / bh)
    late = np.zeros((H, W))
    for b in range(boards):
        Nb = Noise(W, H, np.random.default_rng(rng.integers(1 << 30)))
        g = pa.periodic_grain(Nb, X, Y, W, H, rng, rng.uniform(7.0, 11.0), wobble=rng.uniform(8, 16))
        late = np.where(k == b, g, late)
    # knots: dark eyes that the grain bends round (drawn as rings), three or four to a board
    knot = np.zeros((H, W))
    ring = np.zeros((H, W))
    for b in range(boards):
        for _ in range(int(rng.integers(2, 5))):
            cx, cy = rng.random() * W, (b + rng.uniform(0.25, 0.75)) * bh
            r = rng.uniform(5.0, 11.0)
            dx, dy = wrapd(X - cx, W) / 1.7, (Y - cy)
            d = np.sqrt(dx * dx + dy * dy)
            inb = (k == b)
            knot = np.maximum(knot, smooth(r, r * 0.55, d) * inb)
            ring = np.maximum(ring, (0.5 + 0.5 * np.cos(d / r * 9.0)) * smooth(r * 3.2, r, d) * smooth(r * 0.7, r * 1.1, d) * inb)
    tint = rng.random((boards, 2))
    tb = tint[k]
    base = mix(C(206, 148, 78), C(190, 124, 60), tb[..., 0:1]) * (0.95 + 0.1 * tb[..., 1:2])
    fibres = N.blob(26, 0.5)
    colour = base * (1.05 - 0.22 * late - 0.12 * ring + 0.04 * fibres + 0.04 * N.fbm(60, 3))[..., None]
    colour = mix(colour, C(92, 48, 24), 0.9 * knot)
    colour = mix(colour, C(60, 30, 16), 0.9 * smooth(0.75, 1.0, knot) * 0.6)
    groove = smooth(0.045, 0.0, np.minimum(fy, 1 - fy))
    colour = mix(colour, C(70, 40, 20), 0.85 * groove)
    h = 0.5 * late + 0.15 * fibres - 2.6 * groove + 0.5 * knot
    gloss = 0.5 + 0.12 * (1 - late) - 0.3 * groove
    return np.clip(colour, 0, 1), np.clip(gloss, 0, 1), h


def _tile_design(kind, pal, u, v, rng):
    """One hand-painted tile on u, v in -1..1: its colour (H, W, 3)."""
    white, a, b, c = pal
    r = np.sqrt(u * u + v * v)
    th = np.arctan2(v, u)
    col = np.broadcast_to(white, u.shape + (3,)).copy()
    au, av = np.abs(u), np.abs(v)
    lay = lambda m, colour: col + (colour - col) * np.clip(m, 0, 1)[..., None]
    if kind == 0:        # an eight-petalled flower, a dot, quarter rounds in the corners
        col = lay(smooth(0.03, -0.03, r - (0.34 + 0.34 * np.abs(np.cos(4 * th)))), a)
        col = lay(smooth(0.03, -0.03, r - (0.2 + 0.2 * np.abs(np.cos(4 * th + np.pi / 4)))), b)
        col = lay(smooth(0.16, 0.12, r), c)
        col = lay(smooth(0.52, 0.46, np.sqrt((au - 1) ** 2 + (av - 1) ** 2)), c)
    elif kind == 1:      # a star of diamonds in a border
        d = au + av
        col = lay(smooth(0.82, 0.76, d) * smooth(0.52, 0.58, d), a)
        col = lay(smooth(0.42, 0.36, d), b)
        col = lay(smooth(0.2, 0.15, np.maximum(au, av)), c)
        col = lay(smooth(0.86, 0.9, np.maximum(au, av)), a)
        col = lay(smooth(0.3, 0.25, np.sqrt((au - 1) ** 2 + (av - 1) ** 2)), b)
    elif kind == 2:      # a cross of leaves and rings
        col = lay(smooth(0.05, -0.02, np.minimum(au, av) - 0.14 * (1 - np.maximum(au, av))) * smooth(0.95, 0.85, np.maximum(au, av)), a)
        col = lay(smooth(0.5, 0.45, r) * smooth(0.3, 0.35, r), b)
        col = lay(smooth(0.2, 0.15, r), c)
        col = lay(smooth(0.42, 0.37, np.sqrt((au - 0.72) ** 2 + (av - 0.72) ** 2)), c)
    elif kind == 3:      # a quartered tile: two colours on the diagonal, a rosette at the middle
        col = lay(smooth(-0.03, 0.03, u * v), a)
        col = lay(smooth(0.6, 0.55, r) * smooth(0.02, -0.02, r - 0.55 * np.abs(np.sin(3 * th))), b)
        col = lay(smooth(0.14, 0.1, r), c)
        col = lay(smooth(0.88, 0.92, np.maximum(au, av)), c)
    elif kind == 4:      # scallops along the edges, a sun in the middle
        col = lay(smooth(0.45, 0.4, np.sqrt((au - 1) ** 2 + (np.mod(v + 1, 0.667) - 0.333) ** 2)), a)
        col = lay(smooth(0.45, 0.4, np.sqrt((av - 1) ** 2 + (np.mod(u + 1, 0.667) - 0.333) ** 2)), a)
        col = lay(smooth(0.03, -0.03, r - (0.36 + 0.1 * np.cos(12 * th))), b)
        col = lay(smooth(0.2, 0.16, r), c)
    else:                # a lattice of small squares
        g = np.maximum(np.abs(np.mod(u + 1, 0.5) - 0.25), np.abs(np.mod(v + 1, 0.5) - 0.25))
        chk = (np.floor((u + 1) / 0.5) + np.floor((v + 1) / 0.5)) % 2
        col = lay(smooth(0.2, 0.16, g) * chk, a)
        col = lay(smooth(0.12, 0.09, g) * (1 - chk), b)
        col = lay(smooth(0.9, 0.94, np.maximum(au, av)), c)
    return col


@surface("talavera", metres=(0.9, 0.9))
def talavera(W, H, rng):
    """A wall of mixed hand-painted Talavera tiles, 15 cm, no two neighbours alike: cobalt, yellow, orange, green and
    red on white glaze, slightly pillowed, thin joints: 0.9 m (6 x 6 tiles)"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    n = 6
    cell = W / n
    wobble = 0.012 * N.fbm(20, 2)
    u = (X / cell) % 1.0 * 2 - 1 + wobble
    v = (Y / cell) % 1.0 * 2 - 1 + 0.012 * N.fbm(20, 2)
    iu, iv = np.floor(X / cell).astype(int) % n, np.floor(Y / cell).astype(int) % n
    white = C(238, 234, 222)
    cobalt, sky, yellow, orange, green, red, brown = (C(28, 52, 148), C(70, 130, 196), C(236, 186, 44), C(222, 116, 36),
                                                      C(40, 128, 84), C(176, 40, 36), C(120, 64, 36))
    palettes = [(white, cobalt, yellow, orange), (white, cobalt, sky, cobalt), (white, green, yellow, red),
                (white, orange, cobalt, yellow), (C(240, 208, 110), cobalt, red, green), (white, red, cobalt, yellow),
                (C(52, 84, 170), white, yellow, orange), (white, brown, orange, cobalt)]
    colour = np.zeros((H, W, 3))
    last = -1
    for j in range(n):
        for i in range(n):
            m = (iu == i) & (iv == j)
            kind = int(rng.integers(0, 6))
            if kind == last:
                kind = (kind + 1 + int(rng.integers(0, 4))) % 6
            last = kind
            pal = palettes[int(rng.integers(0, len(palettes)))]
            colour[m] = _tile_design(kind, pal, u[m], v[m], rng)
    edge = (1 - np.maximum(np.abs(u), np.abs(v))) * cell * 0.5
    face = smooth(0.6, 2.0, edge)
    colour = colour * (1 + 0.04 * N.fbm(9, 3) + 0.03 * N.blob(1.2))[..., None]              # brushy, uneven glaze
    colour = mix(C(150, 138, 120) * np.ones((H, W, 3)), colour, face)
    h = 2.4 * face * smooth(0.0, cell * 0.12, edge) + 0.25 * face * N.fbm(10, 2)
    gloss = 0.1 + 0.72 * face
    return np.clip(colour, 0, 1), np.clip(gloss, 0, 1), h


@surface("roof_tile", metres=(1.2, 1.2))
def roof_tile(W, H, rng):
    """Clay barrel roof tiles, v up the slope: six barrels across (20 cm), three courses up (40 cm), each tile its own
    clay, a shadow under each course's butt end: 1.2 m"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    cols, rows = 6, 3
    cw, ch = W / cols, H / rows
    u = X / cw
    fu = u - np.floor(u)
    fv_raw = Y / ch                               # Y runs down the image: down the slope
    course = np.floor(fv_raw).astype(int) % rows
    fv = fv_raw - np.floor(fv_raw)                # 0 at a course's upper edge, 1 at its butt (lower) end
    cover = np.sin(np.pi * fu) ** 0.8             # the barrel's round back
    pan = smooth(0.14, 0.0, np.minimum(fu, 1 - fu))
    taper = 1 - 0.1 * fv
    butt = smooth(0.94, 1.0, fv)
    under = smooth(0.0, 0.16, fv)                 # the shadow cast by the course above
    iu = np.floor(u).astype(int) % cols
    tint = rng.random((rows, cols, 3))
    t = tint[course, iu]
    base = mix(C(170, 78, 48), C(208, 118, 74), t[..., 0:1]) * (0.9 + 0.18 * t[..., 1:2])
    colour = base * (0.62 + 0.46 * cover * taper)[..., None]
    colour = colour * (0.72 + 0.28 * under)[..., None]
    colour = mix(colour, C(54, 30, 22), 0.75 * pan)
    colour = mix(colour, C(92, 86, 70), 0.18 * smooth(0.6, 1.8, N.fbm(40, 3)))             # lichen and soot
    colour = colour * (1 + 0.06 * N.fbm(8, 3))[..., None]
    h = 7.0 * cover * taper + 2.5 * (1 - fv) - 3.0 * pan + 0.3 * N.blob(0.8)
    h = h + 2.0 * butt
    return np.clip(colour, 0, 1), 0.12 + 0.06 * cover, h


@surface("stone_stack", metres=(1.0, 1.0))
def stone_stack(W, H, rng):
    """Dry-stacked fieldstone for the pier: long flat stones in greys and tans, deep dark joints: 1 m"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    # worley cells in a space stretched 2.6 times along u, so the stones lie flat
    stretch = 2.6
    Ws = int(round(W / stretch))
    F1, F2, idx = worley(Ws, H, rng, 46)
    xs = np.clip((X / stretch).astype(int), 0, Ws - 1)
    ys = np.clip(Y.astype(int), 0, H - 1)
    F1, F2, idx = F1[ys, xs], F2[ys, xs], idx[ys, xs]
    gap = (F2 - F1) - 1.8 + 0.45 * N.fbm(5, 3)
    face = smooth(-0.5, 2.2, gap)
    tint = rng.random((46, 3))
    t = tint[idx]
    base = mix(C(128, 124, 118), C(176, 156, 126), t[..., 0:1]) * (0.8 + 0.3 * t[..., 1:2])
    colour = base * (1 + 0.1 * N.fbm(12, 4) + 0.05 * N.blob(0.7))[..., None]
    colour = mix(C(96, 86, 72) * (1 + 0.1 * N.blob(1.0))[..., None], colour, face)      # (mortar, as round the room's column)
    bulge = smooth(0.0, 14.0, F2 - F1)
    h = 9.0 * face * (0.45 + 0.55 * bulge) + 0.8 * face * N.fbm(6, 3)
    colour *= (1 + 0.07 * np.clip(cavity(h, 4), -2, 1))[..., None]
    return np.clip(colour, 0, 1), 0.08 + 0.05 * face, h


@surface("vinyl", metres=(0.6, 0.6))
def vinyl(W, H, rng):
    """Booth upholstery, pale so vertex colours dye it (burgundy, orange): pebble grain, channels sewn every 15 cm
    along v, soft creases: 0.6 m"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    F1, F2, _ = worley(W, H, rng, 5200)
    pebble = smooth(0.0, 2.6, F2 - F1)
    ch = W / 4.0
    d = np.abs(wrapd(X, ch))
    seam = smooth(2.2, 0.4, d)
    swell = smooth(0.0, ch * 0.5, d)
    crease = blur(np.exp(-(N.blob(30) / 0.05) ** 2) * smooth(0.6, 1.6, N.fbm(60, 2)), 1.0, True)
    colour = C(232, 228, 224) * (0.86 + 0.1 * pebble - 0.1 * crease - 0.3 * seam + 0.12 * swell)[..., None]
    h = 5.0 * swell - 1.5 * seam - 0.5 * crease + 0.35 * pebble
    gloss = 0.5 + 0.08 * pebble - 0.12 * crease - 0.2 * seam
    return np.clip(colour, 0, 1), np.clip(gloss, 0, 1), h


@surface("tile_white", metres=(0.6, 0.6))
def tile_white(W, H, rng):
    """Glossy white wall tiles, 15 cm, grey joints: 0.6 m (4 x 4)"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    cell = W / 4.0
    edge = np.minimum(np.abs(wrapd(X, cell)), np.abs(wrapd(Y, cell)))
    face = smooth(1.2, 2.8, edge)
    tint = rng.random((4, 4))[(np.floor(Y / cell).astype(int)) % 4, (np.floor(X / cell).astype(int)) % 4]
    colour = C(242, 240, 234) * (0.97 + 0.03 * tint + 0.01 * N.fbm(20, 2))[..., None]
    colour = mix(C(150, 146, 138) * np.ones((H, W, 3)), colour, face)
    h = 2.0 * face * smooth(1.2, cell * 0.1, edge)
    return np.clip(colour, 0, 1), 0.1 + 0.75 * face, h


# (the booths' own blankets, from the user's photos of the room: mustard, reds, green and pink between thin dark lines)
SERAPE = [C(198, 36, 46), C(232, 196, 92), C(232, 196, 92), C(54, 128, 70), C(142, 30, 40), C(226, 72, 122),
          C(230, 122, 44), C(240, 230, 200), C(24, 22, 24), C(122, 132, 52)]


@surface("serape", metres=(1.0, 0.25))
def serape(W, H, rng):
    """A serape's bands across u: bright stripes shading into each other, thin black and white lines, a coarse wool
    weave: 1 m across the stripes"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    widths = []
    while sum(widths) < 1.0 - 1e-6:
        widths.append(min(float(rng.choice([0.012, 0.02, 0.035, 0.05, 0.08, 0.11])), 1.0 - sum(widths)))
    edges = np.concatenate([[0.0], np.cumsum(widths)]) * W
    cols = [SERAPE[int(rng.integers(0, len(SERAPE)))] for _ in widths]
    for i, wd in enumerate(widths):                      # thin stripes are the black and white lines
        if wd < 0.025:
            cols[i] = SERAPE[7] if i % 2 == 0 else SERAPE[8]
    k = np.minimum(np.searchsorted(edges[1:], X, side="right"), len(widths) - 1)
    ca = np.array(cols)[k]
    cb = np.array(cols + cols[:1])[k + 1]
    f = (X - edges[k]) / np.maximum(1.0, edges[k + 1] - edges[k])
    wide = (np.array(widths)[k] > 0.06)[..., None]
    colour = np.where(wide, mix(ca, cb, smooth(0.55, 1.0, f) * 0.6), ca)
    weave = pa.canvas_weave(W, H, 4.0)
    colour = colour * (0.82 + 0.22 * weave + 0.05 * N.blob(1.0))[..., None]
    return np.clip(colour, 0, 1), 0.04, 1.2 * weave + 0.2 * N.blob(0.8)


@surface("woven", metres=(0.25, 0.25))
def woven(W, H, rng):
    """Rattan basketwork for the hanging lamps and the menu baskets: flat canes over and under, honey to straw: 25 cm"""
    N = Noise(W, H, rng)
    weave = pa.canvas_weave(W, H, 22.0)
    X, Y = coords(W, H)
    strand = 0.5 + 0.5 * np.sin(X * 2 * np.pi / (22.0 / 3)) * np.sin(Y * 2 * np.pi / (22.0 / 3))
    colour = mix(C(140, 96, 52), C(222, 184, 124), smooth(0.15, 0.95, weave)[..., None]) * (0.92 + 0.1 * strand + 0.06 * N.fbm(30, 3))[..., None]
    colour = mix(colour, C(40, 26, 14), smooth(0.2, 0.02, weave)[..., None] * 0.8)
    return np.clip(colour, 0, 1), 0.2 + 0.15 * weave, 5.0 * weave


@surface("pinata_paper", metres=(0.3, 0.3))
def pinata_paper(W, H, rng):
    """Fringed tissue paper in rows (a pinata's skin), white so vertex colours dye it: rows 2.5 cm deep, each cut
    into a fringe that curls up at its lower edge: 30 cm"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    rows = 12
    rh = H / rows
    fv = Y / rh - np.floor(Y / rh)
    row = np.floor(Y / rh)
    strand = np.abs(np.sin((X + row * 3.7) * np.pi / 5.0))
    cut = smooth(0.55, 0.7, fv) * smooth(0.25, 0.1, strand)
    lip = smooth(0.8, 1.0, fv)
    colour = C(244, 244, 240) * (0.72 + 0.2 * fv + 0.14 * lip - 0.3 * cut + 0.04 * N.blob(1.0))[..., None]
    h = 3.5 * fv + 1.5 * lip - 2.5 * cut
    return np.clip(colour, 0, 1), 0.12, h


@surface("blinds", metres=(0.69, 0.5))
def blinds(W, H, rng):
    """Slatted window blinds, let down: twenty tan slats to the tile, each a little curled and shadowing the next,
    two cords: 0.69 m wide (half a window), 0.5 m of drop"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    slats = 20
    f = Y * slats / H - np.floor(Y * slats / H)
    curl = np.sin(np.pi * f) ** 0.7
    gap = smooth(0.9, 1.0, f)
    colour = C(214, 186, 140) * (0.66 + 0.4 * curl - 0.35 * gap + 0.03 * N.fbm(40, 3, sy=3))[..., None]
    for cx in (W * 0.25, W * 0.75):
        cord = smooth(2.2, 0.8, np.abs(X - cx))
        colour = mix(colour, C(236, 226, 200), 0.8 * cord[..., None])
    return np.clip(colour, 0, 1), 0.25 + 0.1 * curl, 3.0 * curl - 2.0 * gap


@surface("gift_wrap", metres=(0.3, 0.3))
def gift_wrap(W, H, rng):
    """Wrapping paper: cream kraft printed with little green fir trees in staggered rows: 30 cm"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    colour = C(226, 208, 164) * (1 + 0.04 * N.fbm(30, 3) + 0.03 * N.blob(0.8))[..., None]
    m = Mask(W, H, wrap=True)
    cols, rows = 5, 5
    for j in range(rows):
        for i in range(cols):
            cx, cy = (i + 0.5 + 0.5 * (j % 2)) * W / cols, (j + 0.5) * H / rows
            s = W / cols * 0.3
            for t in range(3):
                top, wid = cy - s + t * s * 0.55, s * (0.45 + 0.28 * t)
                m.poly([(cx, top), (cx + wid, top + s * 0.75), (cx - wid, top + s * 0.75)])
            m.rect(cx - s * 0.12, cy + s * 0.85, cx + s * 0.12, cy + s * 1.15)
    colour = mix(colour, C(52, 112, 64), 0.9 * m.get()[..., None])
    return np.clip(colour, 0, 1), 0.18, 0.15 * N.blob(0.8)


@surface("ceiling_tuft", metres=(1.2, 1.2))
def ceiling_tuft(W, H, rng):
    """The room's black ceiling: padded panels pulled down by buttons on a diamond grid, soft folds between them: 1.2 m"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    n = 4
    u, v = X * n / W, Y * n / H
    a, b = u + v, u - v
    fa, fb = np.abs(a - np.round(a)), np.abs(b - np.round(b))       # distance to the fold lines (the diamonds' edges)
    fold = np.minimum(fa, fb)
    button = np.sqrt(fa ** 2 + fb ** 2)                               # ...and to their crossings, where the buttons are
    pillow = smooth(0.0, 0.42, fold) ** 0.6
    h = 9.0 * pillow - 5.0 * smooth(0.16, 0.0, button) + 0.5 * N.fbm(14, 3)
    colour = C(30, 29, 31) * (0.62 + 0.5 * pillow + 0.05 * N.fbm(20, 3))[..., None]
    knob = smooth(0.05, 0.03, button)
    colour = mix(colour, C(58, 54, 50), knob[..., None])
    return np.clip(colour, 0, 1), 0.2 + 0.12 * pillow, h


@surface("bark", metres=(0.8, 0.8))
def bark(W, H, rng):
    """Rough bark for the logs (the island's cap, the rail dividers): deep furrows along u, plates between: 0.8 m"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    furrow = N.blob(90, 5.0) + 0.5 * N.blob(40, 3.0)
    plate = smooth(-0.25, 0.35, furrow)
    colour = mix(C(52, 38, 28), C(126, 98, 72), plate[..., None]) * (1 + 0.12 * N.fbm(10, 3) + 0.06 * N.blob(1.0))[..., None]
    colour = mix(colour, C(150, 136, 110), 0.25 * smooth(0.5, 1.2, N.fbm(30, 3))[..., None])
    h = 7.0 * plate + 1.2 * N.fbm(8, 3)
    return np.clip(colour, 0, 1), 0.05, h


@surface("flock", metres=(0.5, 0.5))
def flock(W, H, rng):
    """A flocked Christmas tree's boughs: dark needles under clumps of white flock: 0.5 m"""
    N = Noise(W, H, rng)
    needles = np.abs(N.blob(2.0, 14.0, angle=0.5)) + np.abs(N.blob(2.0, 14.0, angle=-0.6))
    green = C(40, 78, 52) * (0.7 + 0.5 * smooth(0.2, 1.4, needles))[..., None]
    snow = smooth(-0.55, 0.15, N.fbm(26, 4) + 0.3 * N.blob(6.0))
    colour = mix(green, C(244, 246, 248) * (0.9 + 0.1 * N.fbm(8, 3))[..., None], snow[..., None])
    h = 3.0 * snow + 1.5 * smooth(0.2, 1.4, needles)
    return np.clip(colour, 0, 1), 0.06 + 0.06 * snow, h


# ------------------------------------------------------------------------------------------------ pictures

def _outline(p, m, colour, ink=C(74, 40, 26), width=2.4, gloss=None):
    """Lay a shape with a painted outline round it"""
    grown = smooth(0.02, 0.5, blur(m, width * 0.5))
    p.lay(np.clip(grown - m, 0, 1), ink)
    p.lay(m, colour, gloss)


def _wheel(p, X, Y, cx, cy, r, wood, ink):
    d = np.sqrt((X - cx) ** 2 + (Y - cy) ** 2)
    th = np.arctan2(Y - cy, X - cx)
    rim = smooth(r, r - 2, d) * smooth(r * 0.8 - 2, r * 0.8, d)
    spoke = smooth(0.11, 0.05, np.abs(np.sin(4 * th))) * smooth(r * 0.82, r * 0.78, d) * smooth(r * 0.16, r * 0.2, d)
    hub = smooth(r * 0.22, r * 0.22 - 2, d)
    edge = np.clip(smooth(r + 3, r + 1, d) * smooth(r - 1, r + 1, d) + smooth(r * 0.8, r * 0.8 - 2, d) * smooth(r * 0.8 - 4, r * 0.8 - 2, d), 0, 1)
    p.lay(np.clip(rim + spoke, 0, 1), wood)
    p.lay(edge, ink)
    p.lay(hub, wood * 0.8)
    p.lay(smooth(r * 0.22 + 1.5, r * 0.22, d) * smooth(r * 0.22 - 3, r * 0.22 - 1.5, d), ink)
    p.lay(smooth(r * 0.08, r * 0.06, d), ink)


def _lettering(W, H, txt, face, size, cx, cy, arc=0.0):
    """A line of lettering centred at cx, cy; 'arc' lifts its middle (pixels), each letter set on the curve"""
    f = pa.font(face, size * 3)
    widths = [f.getlength(ch) / 3 for ch in txt]
    total = sum(widths)
    m = Mask(W, H, ss=3)
    x = cx - total / 2
    for ch, wd in zip(txt, widths):
        t = ((x + wd / 2) - cx) / (total / 2 + 1e-6)
        y = cy + arc * (t * t - 0.5)
        m.text(x, y, ch, face, size, anchor="ls")
        x += wd
    return m.get()


@surface("mural", tile=(False, False))
def mural(W, H, rng):
    """The wall painting, 2:1 (hung 4.6 m wide): inside a frame of painted stone blocks with an arched top, a pale sky,
    two terraced green hills, sandy ground, a saguaro, and the cart: two spoked wheels, a load of produce, its driver
    in a sombrero and a striped serape, shafts to a brown donkey walking right; the name in red above"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    ink = C(86, 48, 30)
    wall = C(222, 176, 124) * (1 + 0.04 * N.fbm(60, 4) + 0.02 * N.blob(0.8))[..., None]
    p = Pic(W, H, wall, 0.1)
    # the opening: a rectangle whose top corners are rounded into a flat arch
    fx0, fx1, fy0, fy1 = W * 0.075, W * 0.925, H * 0.14, H * 0.83
    rad = H * 0.3
    ax = np.clip(X, fx0 + rad, fx1 - rad)
    ay = np.maximum(Y, fy0 + rad)
    inside = ((np.sqrt((X - ax) ** 2 + (Y - ay) ** 2) <= rad) | (Y >= fy0 + rad)) & (X > fx0) & (X < fx1) & (Y < fy1)
    dist_in = blur(inside.astype(float), 1.2)
    # the painted blocks: courses round the frame, mortar lines in brown
    bw = W / 26.0
    course = np.floor(Y / (H / 12.0))
    bx = (X + (course % 2) * bw * 0.5) / bw
    block_edge = np.minimum(np.abs(wrapd(bx, 1.0)) * bw, np.abs(wrapd(Y, H / 12.0)))
    blocks = (C(232, 188, 120) * (0.9 + 0.16 * rng.random((14, 40)))[np.clip(course.astype(int), 0, 13), np.floor(bx).astype(int) % 40][..., None])
    blocks = mix(ink * np.ones((H, W, 3)), blocks, smooth(1.2, 3.2, block_edge + 0.8 * N.fbm(3, 2)))
    frame = 1 - dist_in
    p.lay(frame, blocks)
    # sky and haze
    sky = mix(C(170, 204, 226), C(232, 238, 232), smooth(fy0, fy1 * 0.8, Y)[..., None]) * (1 + 0.03 * N.fbm(80, 4, sy=30))[..., None]
    p.lay(dist_in, sky)
    horizon = H * 0.6

    def hill(cx, wid, top, colour, rows_c):
        prof = horizon - (horizon - top) * np.exp(-((X - cx) / wid) ** 2 * 1.6)
        m = smooth(-1.5, 1.5, Y - prof) * smooth(1.5, -1.5, Y - horizon - 4) * dist_in
        rows = 0.5 + 0.5 * np.sin((Y - prof) * 0.11 + 0.012 * (X - cx) * (Y - prof) / 30.0)
        c = mix(colour, rows_c, smooth(0.35, 0.65, rows)[..., None]) * (1 + 0.05 * N.fbm(14, 3))[..., None]
        p.lay(m, c)
        p.lay(np.clip(smooth(-3.5, -1.5, Y - prof) - smooth(-1.5, 1.5, Y - prof), 0, 1) * dist_in * (np.abs(X - cx) < wid * 1.5), ink)

    hill(W * 0.62, W * 0.13, H * 0.37, C(70, 150, 120), C(132, 190, 150))
    hill(W * 0.83, W * 0.1, H * 0.41, C(60, 138, 126), C(120, 184, 160))
    ground = smooth(horizon - 2, horizon + 2, Y) * dist_in
    sand = mix(C(226, 200, 150), C(206, 170, 116), smooth(horizon, fy1, Y)[..., None]) * (1 + 0.05 * N.fbm(30, 4, sy=8) + 0.03 * N.blob(1))[..., None]
    p.lay(ground, sand)
    tufts = Mask(W, H, ss=2)
    for _ in range(70):
        tx, ty = rng.uniform(fx0 + 20, fx1 - 20), rng.uniform(horizon + 14, fy1 - 10)
        for k in range(3):
            tufts.line([(tx, ty), (tx + rng.uniform(-7, 7), ty - rng.uniform(6, 14))], 1.6)
    p.lay(tufts.get() * dist_in, C(110, 140, 84))
    # the saguaro
    cx, base, top = W * 0.2, H * 0.74, H * 0.3
    cactus = Mask(W, H)
    cactus.line([(cx, base), (cx, top)], W * 0.026)
    cactus.line([(cx, H * 0.56), (cx - W * 0.04, H * 0.56), (cx - W * 0.04, H * 0.42)], W * 0.017)
    cactus.line([(cx, H * 0.5), (cx + W * 0.036, H * 0.5), (cx + W * 0.036, H * 0.36)], W * 0.017)
    cm = cactus.get() * dist_in
    ribs = 0.5 + 0.5 * np.sin((X - cx) * 0.9)
    _outline(p, cm, mix(C(52, 128, 70), C(96, 170, 96), smooth(0.3, 0.7, ribs)[..., None]), ink, 3.0)
    # the donkey, walking right
    dx, dy, s = W * 0.705, H * 0.615, H * 0.0105
    body = Mask(W, H)
    body.ellipse(dx, dy, 10.5 * s, 4.6 * s)
    body.poly([(dx + 7 * s, dy - 3.5 * s), (dx + 13 * s, dy - 9 * s), (dx + 16.5 * s, dy - 7 * s), (dx + 10.5 * s, dy + 1 * s)])       # neck
    body.poly([(dx + 12.5 * s, dy - 10.5 * s), (dx + 17 * s, dy - 9.5 * s), (dx + 21.5 * s, dy - 4 * s), (dx + 19.5 * s, dy - 2.2 * s), (dx + 14 * s, dy - 5 * s)])   # head
    for ex in (13.2, 14.8):
        body.poly([(dx + ex * s, dy - 10 * s), (dx + (ex + 0.3) * s, dy - 16.5 * s), (dx + (ex + 1.6) * s, dy - 10 * s)])               # ears
    for lx, ang in ((-7.5, -0.12), (-5.0, 0.16), (6.0, -0.2), (8.2, 0.14)):
        x0, y0 = dx + lx * s, dy + 3 * s
        x1, y1 = x0 + math.sin(ang) * 11 * s, y0 + 11 * s
        body.line([(x0, y0), ((x0 + x1) / 2 + 0.6 * s, (y0 + y1) / 2), (x1, y1)], 1.9 * s)
    body.line([(dx - 10 * s, dy - 1 * s), (dx - 12.5 * s, dy + 5 * s), (dx - 12 * s, dy + 8 * s)], 0.9 * s)                             # tail
    bm = body.get() * dist_in
    _outline(p, bm, C(150, 104, 80) * (1 + 0.08 * N.fbm(10, 3))[..., None], ink, 3.0)
    p.lay(Mask(W, H).ellipse(dx + 20.3 * s, dy - 3.4 * s, 1.7 * s, 1.5 * s).get() * dist_in, C(214, 190, 170))                          # muzzle
    p.lay(Mask(W, H).ellipse(dx + 16.2 * s, dy - 7.6 * s, 0.55 * s).get(), C(30, 20, 16))                                              # eye
    p.lay(Mask(W, H).line([(dx + 9 * s, dy - 3 * s), (dx + 13.5 * s, dy - 9.5 * s)], 1.2 * s).get() * dist_in, C(60, 36, 26))            # mane
    # the cart: bed, shafts, wheels, load
    kx, ky = W * 0.44, H * 0.62
    wood = C(176, 112, 62)
    bed = Mask(W, H)
    bed.poly([(kx - 13 * s, ky - 6 * s), (kx + 13 * s, ky - 6 * s), (kx + 12 * s, ky + 1.5 * s), (kx - 12 * s, ky + 1.5 * s)])
    bedm = bed.get() * dist_in
    slats = 0.5 + 0.5 * np.sin((X - kx) * 0.42)
    _outline(p, bedm, wood * (0.85 + 0.2 * smooth(0.2, 0.5, slats))[..., None], ink, 3.0)
    shaft = Mask(W, H).line([(kx + 12 * s, ky - 1.5 * s), (dx + 9.5 * s, dy - 0.5 * s)], 1.1 * s).get() * dist_in
    _outline(p, shaft, wood * 0.9, ink, 2.0)
    load = Mask(W, H)
    piles = []
    for k in range(26):
        lx = kx + rng.uniform(-11, 4) * s
        ly = ky - 6 * s - rng.uniform(0, 1) * (5.5 * s) * (1 - abs(lx - (kx - 3.5 * s)) / (9.5 * s))
        piles.append((lx, ly, rng.uniform(1.5, 2.4) * s, [C(200, 44, 40), C(236, 170, 40), C(70, 150, 70), C(232, 120, 40), C(150, 190, 80)][k % 5]))
    for lx, ly, lr, lc in sorted(piles, key=lambda q: -q[1]):
        mk = Mask(W, H).ellipse(lx, ly, lr, lr * 0.88).get() * dist_in
        _outline(p, mk, lc * (0.8 + 0.3 * pa.sphere_shade(X, Y, lx, ly, lr))[..., None], ink, 1.8)
    for wx in (kx - 7.2 * s, kx + 6.6 * s):
        _wheel(p, X, Y, wx, ky + 3.9 * s, 6.2 * s, C(196, 132, 74), ink)
    # the driver on the front of the bed: serape, face, sombrero, an arm to the reins
    gx, gy = kx + 9 * s, ky - 6 * s
    torso = Mask(W, H).poly([(gx - 3 * s, gy), (gx - 2.4 * s, gy - 8 * s), (gx + 2.2 * s, gy - 8 * s), (gx + 3.4 * s, gy)]).get() * dist_in
    stripes = np.floor((Y - gy) / (1.1 * s)).astype(int) % 4
    scol = np.array([C(196, 40, 40), C(240, 236, 220), C(40, 130, 80), C(236, 180, 40)])[stripes]
    _outline(p, torso, scol, ink, 2.4)
    legs = Mask(W, H).line([(gx + 1 * s, gy - 1 * s), (gx + 5.5 * s, gy - 1.5 * s), (gx + 6.5 * s, gy + 3 * s)], 1.7 * s).get() * dist_in
    _outline(p, legs, C(60, 80, 140), ink, 2.2)
    arm = Mask(W, H).line([(gx + 1.5 * s, gy - 6 * s), (gx + 5 * s, gy - 4 * s)], 1.2 * s).get() * dist_in
    _outline(p, arm, C(196, 40, 40), ink, 2.0)
    p.lay(Mask(W, H).line([(gx + 5 * s, gy - 4 * s), (dx + 18 * s, dy - 4.5 * s)], 0.35 * s).get() * dist_in, ink)                      # reins
    head = Mask(W, H).ellipse(gx + 0.3 * s, gy - 10.2 * s, 2.0 * s, 2.3 * s).get() * dist_in
    _outline(p, head, C(206, 150, 110), ink, 2.0)
    brim = Mask(W, H).ellipse(gx + 0.3 * s, gy - 11.6 * s, 6.2 * s, 1.5 * s)
    brim.poly([(gx - 2.2 * s, gy - 11.8 * s), (gx - 1.2 * s, gy - 16.5 * s), (gx + 1.8 * s, gy - 16.5 * s), (gx + 2.8 * s, gy - 11.8 * s)])
    _outline(p, brim.get() * dist_in, C(236, 208, 140), ink, 2.4)
    p.lay(Mask(W, H).line([(gx - 2.0 * s, gy - 12.6 * s), (gx + 2.6 * s, gy - 12.6 * s)], 0.8 * s).get() * dist_in, C(196, 40, 40))
    # the name, in red with a dark edge, on a gentle arch across the sky
    size = H * 0.155
    name = _lettering(W, H, "La Carreta", COOPER, size, W * 0.5, H * 0.335, arc=-H * 0.06) * dist_in
    _outline(p, name, C(196, 44, 48) * (1 + 0.06 * N.fbm(12, 3))[..., None], C(110, 24, 28), 4.0)
    # the brush: every colour broken up a little, the wall's roughness under it all
    p.col = p.col * (1 + 0.035 * N.fbm(5, 3) + 0.03 * N.blob(1.2))[..., None]
    p.col = mix(p.col, wall, 0.1 * smooth(0.3, 1.6, N.fbm(26, 3))[..., None])                 # worn thin in patches
    sweep = N.fbm(70, 4, sy=26, angle=0.5)
    p.h = 1.4 * sweep + 0.3 * N.blob(0.8)
    return p.out()


@surface("sign_pole", tile=(False, False))
def sign_pole(W, H, rng):
    """The road sign's face, 2:1: a charcoal panel with the name in red brush script edged in cream, 'MEXICAN
    RESTAURANT' under it in cream, a small cartwheel either side. Bright and big: it is read from across the summit"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    p = Pic(W, H, C(40, 37, 40) * (1 + 0.05 * N.fbm(40, 3))[..., None], 0.35)
    border = np.maximum(np.abs(X - W / 2) - (W / 2 - 16), np.abs(Y - H / 2) - (H / 2 - 16))
    p.lay(smooth(-7, -5, border) * smooth(0, -2, border), C(236, 60, 58))
    size = H * 0.5
    while size > 20 and sum(pa.font(BRUSH, size * 3).getlength(ch) / 3 for ch in "La Carreta") > W * 0.86:
        size -= 2
    name = _lettering(W, H, "La Carreta", BRUSH, size, W * 0.5, H * 0.55)
    p.lay(smooth(0.02, 0.5, blur(name, 3.0)), C(246, 232, 200))
    p.lay(name, C(240, 48, 50), 0.5, 1.5)
    sub = Mask(W, H, ss=3).text(W / 2, H * 0.85, "MEXICAN RESTAURANT", "georgiab.ttf", H * 0.1, anchor="ms").get()
    p.lay(sub, C(246, 236, 208), 0.4, 1.0)
    for wx in (W * 0.075, W * 0.925):
        _wheel(p, X, Y, wx, H * 0.79, H * 0.1, C(236, 190, 100), C(40, 37, 40))
    return p.out()


@surface("chalk_specials", tile=(False, False))
def chalk_specials(W, H, rng):
    """The specials board over the host stand: hand-lettered in coloured chalk, in a red frame"""
    c = C(*pa.CHALK)
    pink, gold, green = C(244, 130, 150), C(250, 214, 120), C(150, 220, 150)
    lines = [(W / 2, 96, "Specials", SCRIPT, 56, pink, "ms"),
             (60, 168, "Lunes:", HAND, 30, gold, "ls"), (190, 168, "tacos al pastor", HAND, 30, c, "ls"),
             (60, 222, "Martes:", HAND, 30, gold, "ls"), (190, 222, "fajitas", HAND, 30, c, "ls"),
             (60, 276, "Miercoles:", HAND, 30, gold, "ls"), (232, 276, "enchiladas", HAND, 30, c, "ls"),
             (60, 330, "Jueves:", HAND, 30, gold, "ls"), (190, 330, "tamales", HAND, 30, c, "ls"),
             (W / 2, 434, "La Carreta", SCRIPT, 44, green, "ms")]

    def doodles(W, H, N):
        m = Mask(W, H, ss=3)
        m.line([(120, 112), (250, 118), (390, 110)], 2.6)
        for bx in (86, 420):                            # a little bottle either side of the name
            m.rect(bx - 7, 400, bx + 7, 440)
            m.rect(bx - 3, 384, bx + 3, 402)
        return m.get() * smooth(-1.6, 0.4, N.blob(0.55)), np.broadcast_to(C(244, 130, 150), (H, W, 3))

    return pa.chalkboard(W, H, rng, C(150, 34, 36), 0.05, lines, doodles)


@surface("door_pine", tile=(False, False))
def door_pine(W, H, rng):
    """The front door, 1:2: pine planks under varnish, nine small panes in white bars in its upper half, iron straps"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    late = pa.board_grain(Y, X % (W / 5.0), W / 5.0, rng, 7.0, 6.0 * N.fbm(60, 3))
    base = C(186, 122, 62) * (1.05 - 0.25 * late + 0.05 * N.fbm(40, 3))[..., None]
    groove = smooth(2.5, 0.5, np.abs(wrapd(X, W / 5.0)))
    p = Pic(W, H, mix(base, C(64, 36, 18), 0.85 * groove[..., None]), 0.5)
    p.h = 0.5 * late - 2.5 * groove
    wx0, wx1, wy0, wy1 = W * 0.16, W * 0.84, H * 0.1, H * 0.47
    win = Mask(W, H).rect(wx0, wy0, wx1, wy1).get()
    glass = mix(C(38, 52, 64), C(110, 140, 156), smooth(wy1, wy0, Y + 0.4 * (X - wx0))[..., None])
    p.lay(win, glass, 0.92, -3.0)
    bars = Mask(W, H)
    for k in range(4):
        x = wx0 + (wx1 - wx0) * k / 3.0
        bars.rect(x - 5, wy0 - 5, x + 5, wy1 + 5)
        y = wy0 + (wy1 - wy0) * k / 3.0
        bars.rect(wx0 - 5, y - 5, wx1 + 5, y + 5)
    p.lay(bars.get(), C(236, 230, 214), 0.4, 2.0)
    iron = Mask(W, H)
    for y in (H * 0.06, H * 0.56, H * 0.93):
        iron.poly([(0, y - 9), (W * 0.6, y - 6), (W * 0.66, y), (W * 0.6, y + 6), (0, y + 9)])
    p.lay(iron.get(), C(30, 28, 28) * (1 + 0.1 * N.blob(1))[..., None], 0.3, 1.5)
    studs = Mask(W, H)
    for y in (H * 0.06, H * 0.56, H * 0.93):
        for x in (W * 0.1, W * 0.3, W * 0.5):
            studs.ellipse(x, y, 4)
    p.lay(studs.get(), C(70, 66, 64), 0.5, 3.0)
    return p.out()


@surface("sun_mirror", tile=(False, False))
def sun_mirror(W, H, rng):
    """A round wall mirror in a sunburst of dark stamped metal petals (a disc in the square)"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    cx, cy = W / 2, H / 2
    r = np.sqrt((X - cx) ** 2 + (Y - cy) ** 2) / (W / 2)
    th = np.arctan2(Y - cy, X - cx)
    p = Pic(W, H, C(20, 18, 18), 0.1)
    for ring, (r0, r1, n, off) in enumerate([(0.62, 0.98, 16, 0.0), (0.46, 0.76, 16, math.pi / 16), (0.34, 0.56, 12, 0.0)]):
        a = np.abs(wrapd(th + off, 2 * math.pi / n)) * n / math.pi           # 0 on a petal's axis, 1 between petals
        t = (r - r0) / (r1 - r0)
        petal = smooth(0.0, 0.08, t) * smooth(1.0, 0.9, t) * smooth(1.0 - 0.75 * t, 0.8 - 0.75 * t, a)
        metal = mix(C(58, 44, 40), C(128, 96, 70), smooth(0.2, 0.0, a)[..., None]) * (0.85 + 0.2 * ring * 0.5)
        p.lay(petal, metal, 0.5, 4.0 + 2.0 * ring)
        dots = smooth(0.05, 0.03, np.sqrt((t - 0.5) ** 2 * 0.2 + a * a * 0.02)) * petal
        p.lay(dots, C(170, 140, 96), 0.7, 6.0)
    rim = smooth(0.36, 0.34, r) * smooth(0.28, 0.3, r)
    p.lay(rim, C(96, 72, 52), 0.55, 9.0)
    glass = smooth(0.3, 0.29, r)
    refl = mix(C(150, 160, 170), C(226, 232, 236), smooth(0.4, -0.4, (X - cx + Y - cy) / W + 0.2 * N.fbm(60, 2))[..., None])
    p.lay(glass, refl, 0.97, 7.0)
    return p.out()


@surface("tv_soccer", tile=(False, False))
def tv_soccer(W, H, rng):
    """A television showing a football match from the stands: striped grass, the centre line and circle, players as
    specks, a score strip in a corner. The picture fills the cell; it is hung 16:9"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    stripe = np.floor((X + (Y - H) * 0.25) / (W / 9.0)) % 2
    grass = mix(C(44, 140, 62), C(58, 164, 74), stripe[..., None]) * (1 + 0.05 * N.fbm(6, 3))[..., None]
    p = Pic(W, H, grass, 0.85)
    lines = Mask(W, H, ss=3)
    lines.line([(W * 0.5, 0), (W * 0.42, H)], 3.0)
    pts = [(W * 0.46 + W * 0.2 * math.cos(a), H * 0.5 + H * 0.2 * math.sin(a)) for a in np.linspace(0, 2 * math.pi, 60)]
    lines.line(pts, 3.0)
    lines.line([(0, H * 0.14), (W, H * 0.1)], 3.0)
    lines.line([(0, H * 0.95), (W, H * 0.98)], 3.0)
    p.lay(lines.get(), C(240, 244, 240))
    p.lay(smooth(H * 0.12, H * 0.1, Y - 0.04 * (W - X) / W * H), C(70, 80, 110) * (1 + 0.3 * N.blob(1.5))[..., None])           # the far stand
    for k in range(18):
        px, py = rng.uniform(W * 0.06, W * 0.94), rng.uniform(H * 0.22, H * 0.9)
        kit = C(230, 230, 236) if k % 2 == 0 else C(200, 40, 50)
        p.lay(Mask(W, H).ellipse(px, py, 4.5, 8).get(), kit)
        p.lay(Mask(W, H).ellipse(px, py - 10, 3.5).get(), C(200, 160, 130))
        p.lay(Mask(W, H).ellipse(px + 5, py + 8, 9, 2.5).get() * 0.4, C(20, 60, 30))
    p.lay(Mask(W, H).rect(W * 0.05, H * 0.05, W * 0.36, H * 0.13).get(), C(18, 24, 44))
    p.lay(Mask(W, H, ss=3).text(W * 0.205, H * 0.115, "LOC 2  -  1 VIS", "arialbd.ttf", H * 0.05, anchor="ms").get(), C(240, 240, 240))
    scan = 0.96 + 0.04 * np.sin(Y * math.pi / 1.5)
    p.col = p.col * scan[..., None] * 1.08
    return p.out()


@surface("tv_football", tile=(False, False))
def tv_football(W, H, rng):
    """A television on the other football: a striped field with yard lines and hash marks from the high camera, two
    lines of players, a score strip along the bottom. Hung 16:9"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    band = np.floor(X / (W / 8.0)) % 2
    grass = mix(C(40, 122, 58), C(52, 142, 68), band[..., None]) * (1 + 0.05 * N.fbm(6, 3))[..., None]
    p = Pic(W, H, grass, 0.85)
    lines = Mask(W, H, ss=3)
    for k in range(1, 8):
        lines.line([(W * k / 8.0, H * 0.16), (W * k / 8.0, H * 0.86)], 2.6)
        for y in (0.4, 0.62):
            for j in range(1, 5):
                lines.line([(W * (k - 1 + j / 5.0) / 8.0, H * y), (W * (k - 1 + j / 5.0) / 8.0, H * (y + 0.02))], 1.6)
    lines.line([(0, H * 0.16), (W, H * 0.16)], 3.0)
    lines.line([(0, H * 0.86), (W, H * 0.86)], 3.0)
    p.lay(lines.get(), C(238, 242, 238))
    p.lay(smooth(H * 0.15, H * 0.13, Y), C(60, 64, 84) * (1 + 0.35 * N.blob(1.5))[..., None])                # the crowd
    for k in range(22):
        home = k % 2 == 0
        px = W * (0.47 if home else 0.53) + rng.normal(0, W * 0.035) + (-1 if home else 1) * abs(rng.normal(0, W * 0.05))
        py = rng.uniform(H * 0.3, H * 0.78)
        p.lay(Mask(W, H).ellipse(px, py, 5.0, 8.5).get(), C(236, 236, 240) if home else C(150, 30, 40))
        p.lay(Mask(W, H).ellipse(px, py - 10, 4.0).get(), C(210, 170, 60) if home else C(230, 230, 230))
        p.lay(Mask(W, H).ellipse(px + 5, py + 9, 9, 2.5).get() * 0.4, C(20, 60, 30))
    p.lay(Mask(W, H).rect(0, H * 0.9, W, H).get(), C(16, 20, 36))
    p.lay(Mask(W, H, ss=3).text(W * 0.5, H * 0.975, "HOME 14     AWAY 10     3RD 8:42", "arialbd.ttf", H * 0.055, anchor="ms").get(), C(240, 240, 240))
    scan = 0.96 + 0.04 * np.sin(Y * math.pi / 1.5)
    p.col = p.col * scan[..., None] * 1.08
    return p.out()


@surface("collar_bull", tile=(False, False))
def collar_bull(W, H, rng):
    """The dark timber box round the top of the stone column, one face of it (2 x 1): planks along u, and a bull cut
    from rusted plate fixed to it"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    plank = np.floor(Y / (H / 4.0))
    seam = smooth(2.5, 0.5, np.abs(Y - np.round(Y / (H / 4.0)) * (H / 4.0)))
    grain = N.blob(160, 2.5) + 0.4 * N.fbm(40, 3, sy=4)
    wood = C(74, 50, 36) * (0.85 + 0.12 * np.sin(plank * 2.3) + 0.14 * grain)[..., None]
    wood = mix(wood, C(20, 14, 10), 0.8 * seam[..., None])
    p = Pic(W, H, wood, 0.12)
    p.h = 1.2 * grain - 3.0 * seam
    m = Mask(W, H, ss=3)
    cx, cy, s = W * 0.5, H * 0.52, H * 0.3
    body = [(-1.45, -0.42), (-0.95, -0.62), (0.2, -0.56), (0.95, -0.7), (1.3, -0.52), (1.42, -0.18), (1.25, 0.2), (0.75, 0.42),
            (-0.7, 0.42), (-1.3, 0.2)]
    m.poly([(cx + x * s, cy + y * s) for x, y in body])
    for lx, w in ((-1.05, 0.2), (-0.6, 0.18), (0.62, 0.18), (1.02, 0.2)):                                     # the legs
        m.poly([(cx + (lx - w / 2) * s, cy + 0.3 * s), (cx + (lx + w / 2) * s, cy + 0.3 * s), (cx + (lx + w * 0.3) * s, cy + 1.25 * s), (cx + (lx - w * 0.3) * s, cy + 1.25 * s)])
    m.poly([(cx + x * s, cy + y * s) for x, y in [(1.1, -0.66), (1.7, -0.86), (2.05, -0.56), (2.1, -0.12), (1.8, 0.1), (1.4, -0.1)]])      # the head, lowered
    m.line([(cx + 1.75 * s, cy - 0.82 * s), (cx + 1.95 * s, cy - 1.25 * s), (cx + 2.3 * s, cy - 1.3 * s)], 0.11 * s)                       # the horns
    m.line([(cx + 1.55 * s, cy - 0.84 * s), (cx + 1.5 * s, cy - 1.22 * s), (cx + 1.2 * s, cy - 1.36 * s)], 0.1 * s)
    m.line([(cx - 1.42 * s, cy - 0.38 * s), (cx - 1.85 * s, cy - 0.1 * s), (cx - 1.8 * s, cy + 0.7 * s)], 0.07 * s)                        # the tail
    rust = mix(C(96, 52, 30), C(150, 84, 44), smooth(-0.4, 0.6, N.fbm(18, 4))[..., None]) * (1 + 0.1 * N.blob(1.0))[..., None]
    shadow = blur(m.get(), 5) * 0.5
    p.lay(np.clip(np.roll(shadow, (5, 4), axis=(0, 1)) - m.get(), 0, 1), C(10, 8, 6))
    p.lay(m.get(), rust, gloss=0.3, height=3.0)
    return p.out()


def _disc(W, H):
    X, Y = coords(W, H)
    cx, cy = W / 2, H / 2
    return X, Y, cx, cy, np.sqrt((X - cx) ** 2 + (Y - cy) ** 2) / (W / 2)


@surface("chips_top", tile=(False, False))
def chips_top(W, H, rng):
    """A basket of tortilla chips from above: a black wire basket, a white paper liner, a heap of golden triangles"""
    N = Noise(W, H, rng)
    X, Y, cx, cy, r = _disc(W, H)
    p = Pic(W, H, C(26, 24, 24), 0.4)
    paper = smooth(0.95, 0.9, r + 0.05 * np.sin(np.arctan2(Y - cy, X - cx) * 11) + 0.03 * N.fbm(20, 2))
    p.lay(paper, C(240, 236, 226) * (1 + 0.05 * N.fbm(30, 3))[..., None], 0.1, 2.0)
    for k in range(150):
        rr = W * 0.36 * math.sqrt(rng.random())
        a = rng.random() * 6.283
        x, y = cx + rr * math.cos(a), cy + rr * math.sin(a)
        size = rng.uniform(38, 60)
        rot = rng.random() * 6.283
        pts = [(x + size * 0.6 * math.cos(rot + q), y + size * 0.6 * math.sin(rot + q) * rng.uniform(0.6, 1.0)) for q in (0, 2.2, 4.1)]
        m = Mask(W, H, ss=2).poly(pts).get()
        tone = rng.uniform(0.82, 1.12)
        chip = mix(C(226, 170, 70), C(244, 204, 110), rng.random()) * tone
        p.lay(np.clip(smooth(0.02, 0.5, blur(m, 2.0)) - m, 0, 1) * 0.55, C(120, 76, 30))
        p.lay(m, chip * (1 + 0.06 * N.blob(1.2))[..., None], 0.2, 1.5 + 0.03 * k)
    p.col = mix(p.col, C(150, 96, 40), 0.5 * N.specks(0.03, 0.9)[..., None] * (r < 0.8)[..., None])
    return p.out()


@surface("salsa_top", tile=(False, False))
def salsa_top(W, H, rng):
    """A bowl of salsa from above: a white rim, chopped tomato in its juice, onion, cilantro, a wet shine"""
    N = Noise(W, H, rng)
    X, Y, cx, cy, r = _disc(W, H)
    p = Pic(W, H, C(236, 234, 228), 0.8)
    F1, F2, idx = worley(W, H, rng, 900, wrap=False)
    chunk = smooth(0.0, 3.0, F2 - F1)
    t = rng.random((900, 2))[idx]
    red = mix(C(150, 30, 22), C(206, 60, 36), t[..., 0:1]) * (0.8 + 0.3 * chunk)[..., None]
    red = np.where((t[..., 1:2] > 0.93), C(236, 228, 206) * (0.8 + 0.2 * chunk)[..., None], red)
    red = np.where((t[..., 1:2] < 0.07), C(60, 130, 50) * (0.8 + 0.3 * chunk)[..., None], red)
    inside = smooth(0.8, 0.77, r)
    p.lay(inside, red, 0.85, -4.0)
    p.h = p.h + inside * 1.5 * chunk
    p.lay(smooth(0.8, 0.82, r) * smooth(0.97, 0.95, r), C(244, 242, 236) * (0.9 + 0.1 * pa.sphere_shade(X, Y, cx, cy, W / 2))[..., None], 0.85, 3.0)
    p.lay(smooth(0.95, 0.97, r), C(20, 18, 18), 0.2)
    return p.out()


@surface("fajita_top", tile=(False, False))
def fajita_top(W, H, rng):
    """A sizzling fajita skillet from above: black iron, strips of pepper (green, red, yellow), onion and seared meat"""
    N = Noise(W, H, rng)
    X, Y, cx, cy, r = _disc(W, H)
    p = Pic(W, H, C(28, 26, 26) * (1 + 0.1 * N.fbm(8, 3))[..., None], 0.45)
    p.lay(smooth(0.9, 0.93, r) * smooth(1.0, 0.97, r), C(44, 42, 42), 0.5, 5.0)
    cols = [C(60, 140, 50), C(204, 44, 36), C(240, 190, 50), C(236, 226, 200), C(120, 70, 40), C(96, 52, 30), C(120, 70, 40)]
    for k in range(120):
        rr = W * 0.38 * math.sqrt(rng.random())
        a = rng.random() * 6.283
        x, y = cx + rr * math.cos(a), cy + rr * math.sin(a)
        rot = rng.random() * 3.1416
        ln = rng.uniform(40, 80)
        bend = rng.uniform(-0.5, 0.5)
        pts = [(x + (t - 0.5) * ln * math.cos(rot) - bend * 18 * math.sin(rot) * math.sin(t * 3.1416),
                y + (t - 0.5) * ln * math.sin(rot) + bend * 18 * math.cos(rot) * math.sin(t * 3.1416)) for t in np.linspace(0, 1, 8)]
        c = cols[int(rng.integers(0, len(cols)))]
        m = Mask(W, H, ss=2).line(pts, rng.uniform(9, 15)).get()
        p.lay(np.clip(smooth(0.02, 0.5, blur(m, 2.0)) - m, 0, 1) * 0.6, C(30, 16, 10))
        p.lay(m, c * (0.85 + 0.3 * rng.random()) * (1 + 0.08 * N.blob(1.5))[..., None], 0.6, 2.0 + 0.03 * k)
    p.col = mix(p.col, C(40, 22, 14), 0.35 * smooth(0.5, 1.6, N.fbm(7, 2))[..., None] * (r < 0.85)[..., None])        # the sear
    return p.out()


@surface("plate_top", tile=(False, False))
def plate_top(W, H, rng):
    """A dinner plate from above, as the restaurant serves it: an orange clay-coloured plate, two enchiladas under red
    sauce and melted cheese, Mexican rice, refried beans, shredded lettuce with tomato and a spoon of sour cream"""
    N = Noise(W, H, rng)
    X, Y, cx, cy, r = _disc(W, H)
    plate = C(226, 110, 50) * (0.85 + 0.2 * pa.sphere_shade(X, Y, cx, cy, W / 2))[..., None]
    p = Pic(W, H, plate, 0.7)
    p.lay(smooth(0.96, 0.99, r), C(20, 18, 18), 0.2)
    well = smooth(0.74, 0.7, r)
    p.h = 3.0 * smooth(0.7, 0.95, r)
    # rice, lower right
    rice_m = well * smooth(-0.02, 0.02, (X - cx) / W - 0.02) * smooth(-0.02, 0.02, (Y - cy) / H + 0.04)
    grains = Noise(W, H, rng).blob(1.4, 3.0, 0.6) + Noise(W, H, rng).blob(1.4, 3.0, -0.9)
    p.lay(rice_m, mix(C(214, 120, 50), C(244, 176, 96), smooth(-0.5, 1.2, grains)[..., None]), 0.25, 5.0)
    # beans, lower left, with crumbled cheese
    beans_m = well * smooth(0.02, -0.02, (X - cx) / W + 0.0) * smooth(-0.02, 0.02, (Y - cy) / H - 0.0)
    p.lay(beans_m, C(110, 64, 44) * (1 + 0.15 * N.fbm(8, 3))[..., None], 0.45, 4.0)
    p.lay(beans_m * N.specks(0.12, 1.6), C(240, 232, 210), 0.3, 6.0)
    # enchiladas across the top, sauce and cheese
    for k, ey in enumerate((-0.3, -0.12)):
        m = Mask(W, H).line([(cx - W * 0.25, cy + ey * H), (cx + W * 0.27, cy + ey * H + 6)], H * 0.15).get() * smooth(0.8, 0.76, r)
        p.lay(m, C(176, 44, 28) * (1 + 0.12 * N.fbm(10, 3))[..., None], 0.7, 9.0)
        p.lay(m * smooth(0.2, 1.2, N.fbm(14, 3)), C(250, 214, 120), 0.6, 10.0)
    # lettuce and tomato on the right, a spoon of sour cream
    let_m = Mask(W, H).ellipse(cx + W * 0.2, cy - H * 0.2, W * 0.13, H * 0.12).get()
    shred = Noise(W, H, rng).blob(1.0, 9.0, 0.8) + Noise(W, H, rng).blob(1.0, 9.0, -0.5)
    p.lay(let_m, mix(C(96, 160, 60), C(200, 226, 140), smooth(-0.6, 1.0, shred)[..., None]), 0.3, 12.0)
    p.lay(let_m * N.specks(0.08, 3.0), C(214, 50, 40), 0.5, 13.0)
    p.lay(Mask(W, H).ellipse(cx + W * 0.14, cy - H * 0.06, W * 0.06, H * 0.05).get(), C(250, 248, 240), 0.6, 14.0)
    return p.out()


@surface("menu_cover", tile=(False, False))
def menu_cover(W, H, rng):
    """A menu's red cover: grained, a gold cartwheel and 'Menu'"""
    N = Noise(W, H, rng)
    X, Y = coords(W, H)
    F1, F2, _ = worley(W, H, rng, 4000)
    p = Pic(W, H, C(168, 34, 36) * (0.9 + 0.12 * smooth(0, 2.6, F2 - F1) + 0.05 * N.fbm(40, 3))[..., None], 0.4)
    border = np.maximum(np.abs(X - W / 2) - (W / 2 - 34), np.abs(Y - H / 2) - (H / 2 - 34))
    p.lay(smooth(-5, -3, border) * smooth(0, -2, border), C(226, 186, 96), 0.7, 1.0)
    _wheel(p, X, Y, W / 2, H * 0.4, H * 0.19, C(226, 186, 96), C(120, 24, 26))
    p.lay(Mask(W, H, ss=3).text(W / 2, H * 0.82, "Menu", BRUSH, H * 0.2, anchor="ms").get(), C(226, 186, 96), 0.7, 1.0)
    return p.out()


@surface("papel_picado", tile=(False, False))
def papel_picado(W, H, rng):
    """Two papel picado flags side by side (each half the cell wide, the whole cell tall), white tissue so vertex
    colours dye them, their cut-outs and the scallops along their lower edge black: against a dark ceiling the black
    reads as the holes it stands for. Left: a star in a lattice; right: a bell with holly"""
    X, Y = coords(W, H)
    col = np.ones((H, W, 3)) * C(246, 244, 240)
    cut = np.zeros((H, W))
    hw = W / 2.0
    for side in (0, 1):
        x0 = side * hw
        u = (X - x0) / hw                         # 0..1 across this flag
        v = Y / H                                 # 0 at the string, 1 at the fringe
        inflag = (X >= x0) & (X < x0 + hw)
        m = Mask(W, H, ss=3)
        # lattice of small diamonds round the border
        for i in range(9):
            for j in range(11):
                cu, cv = (i + 0.5) / 9.0, 0.06 + (j + 0.5) / 11.0 * 0.78
                if 0.2 < cu < 0.8 and 0.2 < cv < 0.72:
                    continue
                px, py, rr = x0 + cu * hw, cv * H, hw * 0.034
                m.poly([(px - rr, py), (px, py - rr * 1.3), (px + rr, py), (px, py + rr * 1.3)])
        ccx, ccy = x0 + hw * 0.5, H * 0.45
        if side == 0:                             # an eight-pointed star cut out round a kept disc
            pts = []
            for k in range(16):
                rr = hw * (0.27 if k % 2 == 0 else 0.13)
                a = k * math.pi / 8
                pts.append((ccx + rr * math.cos(a), ccy + rr * math.sin(a)))
            m.poly(pts)
            m.ellipse(ccx, ccy, hw * 0.07, v=0)
            for k in range(8):
                a = k * math.pi / 4 + math.pi / 8
                m.ellipse(ccx + hw * 0.3 * math.cos(a), ccy + hw * 0.3 * math.sin(a), hw * 0.022)
        else:                                     # a bell: cut round it (a ring of slots), holly leaves cut either side
            for k in range(22):
                a = k * 2 * math.pi / 22
                bx_, by_ = ccx + hw * 0.27 * math.cos(a), ccy + hw * 0.29 * math.sin(a)
                m.ellipse(bx_, by_, hw * 0.028, hw * 0.028)
            m.poly([(ccx - hw * 0.05, ccy - hw * 0.2), (ccx + hw * 0.05, ccy - hw * 0.2), (ccx + hw * 0.16, ccy + hw * 0.1),
                    (ccx + hw * 0.2, ccy + hw * 0.14), (ccx - hw * 0.2, ccy + hw * 0.14), (ccx - hw * 0.16, ccy + hw * 0.1)])
            m.poly([(ccx - hw * 0.03, ccy - hw * 0.15), (ccx + hw * 0.03, ccy - hw * 0.15), (ccx + hw * 0.11, ccy + hw * 0.09),
                    (ccx - hw * 0.11, ccy + hw * 0.09)], v=0)
            m.ellipse(ccx, ccy + hw * 0.19, hw * 0.035)
        # the scalloped lower edge: everything below the scallops is cut away
        sc = 5
        su = (u * sc) % 1.0
        edge_v = 0.9 + 0.085 * np.sqrt(np.clip(1 - (2 * su - 1) ** 2, 0, 1))
        below = (v > edge_v) & inflag
        side_gap = ((u < 0.02) | (u > 0.98)) & inflag
        cut = np.maximum(cut, m.get() * inflag)
        cut = np.maximum(cut, below.astype(float))
        cut = np.maximum(cut, side_gap.astype(float))
        fold = 0.96 + 0.04 * np.sin(u * 14.0 + side) * np.sin(v * 9.0)
        col = np.where(inflag[..., None], col * fold[..., None], col)
    col = mix(col, C(6, 6, 7), cut)
    return np.clip(col, 0, 1), 0.06 + 0.0 * cut, -1.0 * cut


if __name__ == "__main__":
    pa.main(prefix="Carreta", label="La Carreta")
