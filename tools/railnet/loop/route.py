"""The half-size Winter Isle's railway (release S, 2026-11-29): a double-track line from the Plaza through North to
North-west, no summit spur. (A loop was planned, but the smaller island's lowland is a crescent round the mountain's
north and east sides, crowded with puzzles: no train can climb round the mountain's south at 5 %, and a loop inside the
crescent ran back through its own corridor. The line serves the long walks: the north-west lowland's puzzles are 0.9 to
1.5 km from the plaza on foot, the south-east's 0.8 km at most.)

  python tools/railnet/loop/route.py [land]      (land: a .land height grid of the new ground before any railway is
                                                  benched into it; default Z:/Temp/claude/BigWalkMods/trial/halfR4.land)
writes unity/Land/WinterIsle.railnet (the island's build reads it) and Z:/Temp/claude/BigWalkMods/railnet/loop/plan.png.

How: each station's 80 m platform (and 24 m of straight either side) is placed on level ground near where it is wanted,
clear of every puzzle site, the plaza, the lake, the airfield and the dinosaurs' homes, turned along the loop; the legs
between platforms are found by Dijkstra over a 6 m grid (8 neighbours) whose cost counts length, the ground's grade
beyond 4 %, ground far from the height the track will have there (interpolated between the stations' levels: deep
cuttings, tunnels and trestles cost), and forbids the sea and the keep-outs; the loop is smoothed (corner cutting and
relaxation with the platforms held) to curves of 70 m or more; the track's height is the ground smoothed along it, held
to grades of 5 % or less with the platforms level. The island's build decides from those heights where the line runs on
the ground, in a tunnel or on a trestle, and benches the ground to it.
"""
import heapq, json, math, os, struct, sys
import numpy as np
from scipy import ndimage
from PIL import Image, ImageDraw

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))))
OUT = r"Z:\Temp\claude\BigWalkMods\railnet\loop"
LAND = sys.argv[1] if len(sys.argv) > 1 else r"Z:\Temp\claude\BigWalkMods\trial\halfR4.land"
os.makedirs(OUT, exist_ok=True)

d = open(LAND, "rb").read()
X0, Z0, CELL, NX, NZ = struct.unpack("<fffii", d[:20])
G = np.frombuffer(d, dtype="<f4", count=(NX + 1) * (NZ + 1), offset=20).reshape((NZ + 1, NX + 1)).astype(np.float64)
SEA = np.isnan(G) | (G < 1.0)
GF = np.where(np.isnan(G), -10.0, G)
GS = ndimage.gaussian_filter(GF, 2.5)


def ground(x, z, arr=GS):
    i = np.clip((np.asarray(x) - X0) / CELL, 0, NX); j = np.clip((np.asarray(z) - Z0) / CELL, 0, NZ)
    return ndimage.map_coordinates(arr, [np.atleast_1d(j), np.atleast_1d(i)], order=1, mode="nearest")


def sea(x, z):
    i = int(round((x - X0) / CELL)); j = int(round((z - Z0) / CELL))
    return not (0 <= i <= NX and 0 <= j <= NZ) or SEA[j, i]


def deep(x, z):
    """deeper than a short trestle over a cove's shallows can stand in (the relaxed line may cross 3 m of water)"""
    i = int(round((x - X0) / CELL)); j = int(round((z - Z0) / CELL))
    return not (0 <= i <= NX and 0 <= j <= NZ) or not (GF[j, i] > -3.0)


# ---- what the line keeps off: puzzle sites (radius + 30 m), the plaza, the lake, the airfield, dinosaurs' homes ----
layout = json.load(open(r"Z:\Temp\claude\BigWalkMods\trial\halfR4.json"))
FOOT = {}
for line in open(os.path.join(REPO, "logs", "unity-list.log"), encoding="utf-8", errors="replace"):
    if "[BWM] Puzzle: " in line:
        rest = line.split("[BWM] Puzzle: ")[1]; w, h = rest.split(", ")[1].split(" m)")[0].split(" x ")
        FOOT[rest.split(" (")[0]] = math.hypot(float(w), float(h)) / 2
KEEP = []
for n, (x, z) in layout["sites"].items():
    if n in ("WinterIsle", "BwmTutorial", "IslandGear", "Dinosaurs", "Airfield", "CrystalCavern") or x < -2250 or z < -2052: continue
    KEEP.append((x, z, FOOT.get(n, 15) + 22, n))
KEEP += [(-705, -795, 60, "plaza"), (-822, -1012, 55, "lake")]
KEEP += [(x, z, 45, "dinosaurs") for x, z in layout["dinoHomes"]]
F_ = (math.sin(math.radians(70)), math.cos(math.radians(70))); R_ = (F_[1], -F_[0])
for u in range(-100, 101, 25): KEEP.append((-530 + F_[0] * u, -870 + F_[1] * u, 32, "airfield"))
for u in (-40, 0, 40): KEEP.append((-530 + F_[0] * u + R_[0] * 40, -870 + F_[1] * u + R_[1] * 40, 40, "airfield"))
KP = np.array([[k[0], k[1], k[2]] for k in KEEP])


def kept_out(x, z, margin=0.0):
    return np.any((KP[:, 0] - x) ** 2 + (KP[:, 1] - z) ** 2 < (KP[:, 2] + margin) ** 2)


# ---- the stations: (name, where wanted), in running order round the loop (clockwise seen from above) ----
WANT = [("Plaza", (-800, -900)), ("North Shore", (-1150, -790)), ("Northwest", (-1560, -960))]
PLAT = 40.0 + 24.0      # half the platform and its straight lead either way


def place_station(name, want, heading_hint, prev=None):
    """prev: the station before it on the line; a level its 4.5 % grade cannot reach from there costs heavily"""
    best = None
    for r in range(0, 151, 6):
        for k in range(max(1, int(2 * math.pi * r / 12))):
            a = 2 * math.pi * k / max(1, int(2 * math.pi * r / 12))
            cx, cz = want[0] + r * math.cos(a), want[1] + r * math.sin(a)
            for dh in range(-10, 11, 5):
                th = heading_hint + math.radians(dh)
                s = np.linspace(-PLAT, PLAT, 33)
                xs, zs = cx + s * math.cos(th), cz + s * math.sin(th)
                if any(sea(x, z) for x, z in zip(xs, zs)) or any(kept_out(x, z, 4.0) for x, z in zip(xs[::4], zs[::4])): continue
                g = ground(xs, zs)
                level = float(np.median(g[8:25]))
                cost = float(np.mean(np.abs(g - level))) * 3 + r * 0.05 + abs(dh) * 0.02 + level * 0.15      # (low ground: the loop's grades)
                if prev is not None:
                    reach = 0.045 * max(1.0, math.hypot(cx - prev["c"][0], cz - prev["c"][1]) * 1.1 - 2 * PLAT)
                    cost += 20.0 * max(0.0, abs(level - prev["level"]) - reach)
                if best is None or cost < best[0]: best = (cost, cx, cz, th, level)
        if best is not None and r > 60: break
    if best is None: raise SystemExit("no room for the station " + name)
    print("  %-14s at %6.0f %6.0f heading %4.0f, level %5.1f m (%.0f m from where it was wanted)" % (name, best[1], best[2], math.degrees(best[3]), best[4], math.hypot(best[1] - want[0], best[2] - want[1])))
    return {"name": name, "c": (best[1], best[2]), "th": best[3], "level": best[4]}


def loop_headings():
    hs = []
    for i in range(len(WANT)):
        a = WANT[max(0, i - 1)][1]; b = WANT[min(len(WANT) - 1, i + 1)][1]
        hs.append(math.atan2(b[1] - a[1], b[0] - a[0]))
    return hs


# ---- a leg between two platforms' ends: Dijkstra over a 6 m grid ----
C = 6.0
GX0, GZ0 = X0, Z0
GW, GH = int((NX * CELL) / C) + 1, int((NZ * CELL) / C) + 1
gxs = GX0 + np.arange(GW) * C; gzs = GZ0 + np.arange(GH) * C
GGX, GGZ = np.meshgrid(gxs, gzs)
GG = ground(GGX.ravel(), GGZ.ravel()).reshape(GGX.shape)
BAD = np.zeros_like(GG, bool)
for j in range(GH):
    for i in range(GW):
        x, z = gxs[i], gzs[j]
        BAD[j, i] = sea(x, z) or kept_out(x, z)
NB = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)]


def route(a, b, ha, hb, forbid_back=None):
    ia, ja = int(round((a[0] - GX0) / C)), int(round((a[1] - GZ0) / C))
    ib, jb = int(round((b[0] - GX0) / C)), int(round((b[1] - GZ0) / C))
    total = math.hypot(b[0] - a[0], b[1] - a[1])
    dist = {(ia, ja): 0.0}; prev = {}
    pq = [(0.0, ia, ja)]
    while pq:
        c, i, j = heapq.heappop(pq)
        if (i, j) == (ib, jb): break
        if c > dist.get((i, j), 1e18): continue
        for di, dj in NB:
            ni, nj = i + di, j + dj
            if not (0 <= ni < GW and 0 <= nj < GH) or (BAD[nj, ni] and (ni, nj) != (ib, jb)): continue
            if forbid_back is not None and forbid_back[nj, ni]: continue
            run = C * math.hypot(di, dj)
            x, z = gxs[ni], gzs[nj]
            da, db = math.hypot(x - a[0], z - a[1]), math.hypot(x - b[0], z - b[1])
            t = da / max(1e-3, da + db)
            want_h = ha + (hb - ha) * t
            g0, g1 = GG[j, i], GG[nj, ni]
            grade = abs(g1 - g0) / run
            off = abs(g1 - want_h)
            cost = run * (1.0 + 4.0 * max(0.0, grade - 0.04)) + run * 0.06 * max(0.0, off - 6.0)
            nc = c + cost
            if nc < dist.get((ni, nj), 1e18):
                dist[(ni, nj)] = nc; prev[(ni, nj)] = (i, j); heapq.heappush(pq, (nc, ni, nj))
    if (ib, jb) not in prev: raise SystemExit("no way from %s to %s" % (a, b))
    path = [(ib, jb)]
    while path[-1] != (ia, ja): path.append(prev[path[-1]])
    return [(gxs[i], gzs[j]) for i, j in path[::-1]]


def simplify(pts, tol):
    """Douglas-Peucker"""
    pts = np.asarray(pts, float)
    if len(pts) < 3: return pts
    a, b = pts[0], pts[-1]; ab = b - a; L = np.linalg.norm(ab) or 1e-9
    d = np.abs((pts[:, 0] - a[0]) * ab[1] - (pts[:, 1] - a[1]) * ab[0]) / L
    k = int(np.argmax(d))
    if d[k] <= tol: return np.array([a, b])
    return np.vstack([simplify(pts[:k + 1], tol)[:-1], simplify(pts[k:], tol)])


def hermite_chain(ctrl, ta, tb, step=1.0):
    """a smooth curve through the control points, leaving the first along ta and arriving at the last along tb"""
    ctrl = np.asarray(ctrl, float); n = len(ctrl)
    tans = []
    for i in range(n):
        if i == 0: t = np.asarray(ta) * np.linalg.norm(ctrl[1] - ctrl[0])
        elif i == n - 1: t = np.asarray(tb) * np.linalg.norm(ctrl[-1] - ctrl[-2])
        else: t = (ctrl[i + 1] - ctrl[i - 1]) / 2.0
        tans.append(t)
    out = []
    for i in range(n - 1):
        p0, p1, m0, m1 = ctrl[i], ctrl[i + 1], tans[i], tans[i + 1]
        seg = max(2, int(np.linalg.norm(p1 - p0) / step))
        for s in np.linspace(0, 1, seg, endpoint=False):
            h00, h10, h01, h11 = 2 * s ** 3 - 3 * s ** 2 + 1, s ** 3 - 2 * s ** 2 + s, -2 * s ** 3 + 3 * s ** 2, s ** 3 - s ** 2
            out.append(h00 * p0 + h10 * m0 + h01 * p1 + h11 * m1)
    out.append(ctrl[-1])
    return np.array(out)


def min_radius(pts, span=3):
    pts = resample(pts, 4.0); best = 1e9
    for i in range(span, len(pts) - span):
        a, b, c = pts[i - span], pts[i], pts[i + span]
        ab, bc, ca = np.linalg.norm(b - a), np.linalg.norm(c - b), np.linalg.norm(a - c)
        area = abs((b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])) / 2
        if area > 1e-6: best = min(best, ab * bc * ca / (4 * area))
    return best


def smooth_leg(raw, ta, tb):
    """the loosest fit to the found path that keeps off the sea and the keep-outs (12 m inside their margins at most)"""
    best = None
    for tol in (90, 70, 55, 42, 32, 24, 18, 12, 8):
        ctrl = simplify(raw, tol)
        curve = hermite_chain(ctrl, ta, tb)
        if any(sea(x, z) or kept_out(x, z, -16.0) for x, z in curve[::3]): continue
        r = min_radius(curve)
        if best is None or r > best[0]: best = (r, curve, tol)
        if r >= 90: break
    if best is None: return resample(raw, 4.0), 0.0
    return best[1], best[0]


def resample(pts, step):
    pts = np.asarray(pts, float)
    seg = np.hypot(*np.diff(pts, axis=0).T); s = np.concatenate([[0], np.cumsum(seg)])
    n = max(2, int(round(s[-1] / step)) + 1)
    t = np.linspace(0, s[-1], n)
    return np.stack([np.interp(t, s, pts[:, 0]), np.interp(t, s, pts[:, 1])], axis=1)


def catmull(ctrl, step=1.0):
    ctrl = np.asarray(ctrl, float)
    ext = np.vstack([ctrl[0] * 2 - ctrl[1], ctrl, ctrl[-1] * 2 - ctrl[-2]])
    out = []
    for i in range(1, len(ext) - 2):
        p0, p1, p2, p3 = ext[i - 1], ext[i], ext[i + 1], ext[i + 2]
        n = max(2, int(np.linalg.norm(p2 - p1) / step))
        for t in np.linspace(0, 1, n, endpoint=False):
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    out.append(ext[-2])
    return np.array(out)


def whole_line(st, raws, tols):
    """one smooth curve: three points on each platform (its middle and 40 m either way along it) and, between, the
    found legs simplified to 'tols'"""
    ctrl, marks = [], []
    for k, s in enumerate(st):
        c = np.array(s["c"]); u = np.array([math.cos(s["th"]), math.sin(s["th"])])
        for q in (-1, 0, 1):
            ctrl.append(c + u * 40.0 * q)
        marks.append(len(ctrl) - 2)
        if k < len(raws):
            pts = simplify(raws[k], tols[k])
            ctrl += [tuple(p) for p in pts[1:-1]]
    return catmull(ctrl), ctrl, marks


def bezier_line(st, ths, tens):
    """platform straights joined by cubic Beziers that leave and arrive along the platforms (smooth at every join)"""
    out = []
    for k, s in enumerate(st):
        c = np.array(s["c"]); u = np.array([math.cos(ths[k]), math.sin(ths[k])])
        out += [c + u * a for a in np.arange(-PLAT, PLAT + 0.01, 2.0)]
        if k == len(st) - 1: break
        n_ = st[k + 1]; cn = np.array(n_["c"]); un = np.array([math.cos(ths[k + 1]), math.sin(ths[k + 1])])
        b0, b3 = c + u * PLAT, cn - un * PLAT
        dd = np.linalg.norm(b3 - b0) * tens[k]
        b1, b2 = b0 + u * dd, b3 - un * dd
        for t in np.linspace(0, 1, max(4, int(np.linalg.norm(b3 - b0) / 2.0)))[1:-1]:
            out.append((1 - t) ** 3 * b0 + 3 * (1 - t) ** 2 * t * b1 + 3 * (1 - t) * t ** 2 * b2 + t ** 3 * b3)
    return np.array(out)


# ---- fairing: the line's points moved (platforms held) to bend gently everywhere, stay evenly spaced, and keep off the
# puzzle sites and deep water; a smooth penalty problem solved by L-BFGS with its gradient worked out by hand ----
DEEPD = ndimage.distance_transform_edt(~(GF <= -3.0)) * CELL
DGZ, DGX = np.gradient(DEEPD, CELL)


def field(arr, P):
    i = (P[:, 0] - X0) / CELL; j = (P[:, 1] - Z0) / CELL
    return ndimage.map_coordinates(arr, [j, i], order=1, mode="nearest")


def fair(P0, hold, radius=95.0, s0=4.0, keep_clear=-16.0, iters=4000, straight=None):
    """straight: indices of points that must lie on a straight (the platforms): their bend is held near none"""
    from scipy.optimize import minimize
    P0 = np.asarray(P0, float); n = len(P0); free = ~hold
    c2 = np.full(n - 2, s0 * s0 / radius)          # the second difference of points s0 apart on a curve of that radius
    if straight is not None:
        for i in straight:
            if 1 <= i <= n - 2: c2[i - 1] = s0 * s0 / 20000.0
    KR = KP[:, 2] + keep_clear

    def f(xv):
        P = P0.copy(); P[free] = xv.reshape(-1, 2)
        g = np.zeros_like(P); E = 0.0
        d2 = P[:-2] - 2 * P[1:-1] + P[2:]
        m = np.linalg.norm(d2, axis=1) + 1e-12
        E += 1.0 * np.sum(m * m); gd = 2.0 * d2
        over = np.maximum(0.0, m - c2)
        E += 4000.0 * np.sum(over * over); gd += (2 * 4000.0 * over / m)[:, None] * d2
        g[:-2] += gd; g[1:-1] -= 2 * gd; g[2:] += gd
        e = P[1:] - P[:-1]; L = np.linalg.norm(e, axis=1) + 1e-12
        E += 0.2 * np.sum((L - s0) ** 2); ge = (2 * 0.2 * (L - s0) / L)[:, None] * e
        g[1:] += ge; g[:-1] -= ge
        v = P[:, None, :] - KP[None, :, :2]; dk = np.linalg.norm(v, axis=2) + 1e-9
        pen = np.maximum(0.0, KR[None, :] - dk)
        E += 50.0 * np.sum(pen * pen); g += np.sum((-2 * 50.0 * pen / dk)[:, :, None] * v, axis=1)
        D = field(DEEPD, P); pen = np.maximum(0.0, 6.0 - D)
        E += 50.0 * np.sum(pen * pen)
        g[:, 0] += -2 * 50.0 * pen * field(DGX, P); g[:, 1] += -2 * 50.0 * pen * field(DGZ, P)
        return E, g[free].ravel()

    r = minimize(f, P0[free].ravel(), jac=True, method="L-BFGS-B", options={"maxiter": iters, "maxfun": iters * 2})
    P = P0.copy(); P[free] = r.x.reshape(-1, 2)
    return P


def hold_ends(n):
    h = np.zeros(n, bool); h[0] = h[-1] = True
    return h


def hold_platforms(pts, st):
    hold = np.zeros(len(pts), bool)
    for s_ in st:
        c = np.array(s_["c"]); u = np.array([math.cos(s_["th"]), math.sin(s_["th"])])
        d = pts - c; along = d @ u; across = d @ np.array([-u[1], u[0]])
        on = (np.abs(along) <= 44.0) & (np.abs(across) < 25.0)
        pts[on] = c + np.outer(along[on], u); hold |= on
    hold[0] = hold[-1] = True
    return pts, hold


def main():
    hints = loop_headings()
    st = []
    for (n_, w), h in zip(WANT, hints): st.append(place_station(n_, w, h, st[-1] if st else None))
    # each leg found between the platforms' ends, then the stations turned to the line the legs make, then found again
    for rnd in range(2):
        raws = []
        for k in range(len(st) - 1):
            s, nxt = st[k], st[k + 1]
            a = np.array(s["c"]) + np.array([math.cos(s["th"]), math.sin(s["th"])]) * PLAT
            b = np.array(nxt["c"]) - np.array([math.cos(nxt["th"]), math.sin(nxt["th"])]) * PLAT
            raws.append([tuple(a)] + route(tuple(a), tuple(b), s["level"], nxt["level"])[1:-1] + [tuple(b)])
        break
    best = None
    for tol in (90, 75, 60, 45, 34, 26, 20, 15, 11, 8):
        curve, ctrl, marks = whole_line(st, raws, [tol] * len(raws))
        bad = sum(1 for x, z in curve[::3] if sea(x, z) or kept_out(x, z, -20.0))
        r = min_radius(curve)
        score = (bad, -min(r, 120.0), -tol)
        if best is None or score < best[0]: best = (score, curve, tol, r, bad)
    _, curve, tol, r, bad = best
    print("  the line through the legs simplified to %d m: tightest curve %.0f m, %d points too near a keep-out or over the sea" % (tol, r, bad))
    pieces = [("leg", "line", resample(curve, 4.0))]
    centres = {s["name"]: np.array(s["c"]) for s in st}
    # the line: each station's straight (lead, platform, lead), and between stations a leg; the termini end at buffers
    pieces = []
    # relax the line's bending (each point towards (4 (p-1 + p+1) - (p-2 + p+2)) / 6: pulling each towards its neighbours'
    # middle shortens the line instead, straightening it between the platforms and piling the curvature onto their ends),
    # the platforms (40 m either side of
    # each station's middle) held on their straight, no point moved over the sea or nearer a puzzle site than its edge + 2 m
    pts = resample(curve, 4.0)
    # first with only the ends held; then each platform turned to the way the faired line runs there, held, and faired again
    hold = np.zeros(len(pts), bool); hold[0] = hold[-1] = True
    pts = fair(pts, hold)
    print("  faired freely: tightest curve %.0f m" % min_radius(pts))
    for s_ in st:
        c = np.array(s_["c"]); i = int(np.argmin(np.hypot(pts[:, 0] - c[0], pts[:, 1] - c[1])))
        a, b = pts[max(0, i - 10)], pts[min(len(pts) - 1, i + 10)]
        s_["th"] = math.atan2(b[1] - a[1], b[0] - a[0]); s_["c"] = tuple(pts[i])
    for rnd in range(3):
        pts = resample(pts, 4.0)
        straight = []
        for s_ in st:
            i = int(np.argmin(np.hypot(pts[:, 0] - s_["c"][0], pts[:, 1] - s_["c"][1])))
            straight += list(range(i - 11, i + 12))
        pts = fair(pts, hold_ends(len(pts)), straight=straight)
    for s_ in st:
        c = np.array(s_["c"]); i = int(np.argmin(np.hypot(pts[:, 0] - c[0], pts[:, 1] - c[1])))
        a, b = pts[max(0, i - 10)], pts[min(len(pts) - 1, i + 10)]
        s_["th"] = math.atan2(b[1] - a[1], b[0] - a[0]); s_["c"] = tuple(pts[i])
        dev = np.abs((pts[max(0, i - 10):i + 11] - pts[i]) @ np.array([-math.sin(s_["th"]), math.cos(s_["th"])])).max()
        print("  %-14s platform off its straight by %.2f m at most" % (s_["name"], dev))
    print("  faired with the platforms straight: tightest curve %.0f m" % min_radius(pts))
    # the termini: the line carries on 16 m straight past each end platform (the island's build puts a terminus's stop a
    # platform's half-length and 8 m in from the line's end, for the buffers)
    a0 = pts[0] - pts[1]; a0 /= np.linalg.norm(a0); a1 = pts[-1] - pts[-2]; a1 /= np.linalg.norm(a1)
    pts = np.vstack([[pts[0] + a0 * 4.0 * k for k in (4, 3, 2, 1)], pts, [pts[-1] + a1 * 4.0 * k for k in (1, 2, 3, 4)]])
    centres = {s["name"]: np.array(s["c"]) for s in st}      # (where the faired platforms' middles are)
    seg = np.hypot(*np.diff(pts, axis=0).T); sl = np.concatenate([[0], np.cumsum(seg)])
    L = sl[-1]; n = int(round(L / 4.0)) + 1
    t = np.linspace(0, L, n)
    P = np.stack([np.interp(t, sl, pts[:, 0]), np.interp(t, sl, pts[:, 1])], axis=1)
    stops = {nm: int(np.argmin(np.hypot(P[:, 0] - c[0], P[:, 1] - c[1]))) for nm, c in centres.items()}
    # each platform's level: its ground, but no further from the station before than a 4.5 % grade reaches
    prev_i = None
    for stn in st:
        i = stops[stn["name"]]
        if prev_i is not None:
            reach = 0.045 * max(4.0, (i - prev_i) * 4.0 - 2 * 64.0)
            prev_level = [x for x in st if stops[x["name"]] == prev_i][0]["level"]
            stn["level"] = min(max(stn["level"], prev_level - reach), prev_level + reach)
        prev_i = i
    # heights: the ground smoothed along the line, platforms level, grades 5 % or less
    g = ground(P[:, 0], P[:, 1])
    y = ndimage.gaussian_filter1d(g, 8, mode="nearest")
    level_at = {}
    for stn in st:
        c = stops[stn["name"]]
        for q in range(-16, 17):
            if 0 <= c + q < n: level_at[c + q] = stn["level"]
    for i, v in level_at.items(): y[i] = v
    for _ in range(200):
        for i in range(n - 1):
            if i + 1 not in level_at: y[i + 1] = min(max(y[i + 1], y[i] - 0.2), y[i] + 0.2)
        for i in range(n - 1, 0, -1):
            if i - 1 not in level_at: y[i - 1] = min(max(y[i - 1], y[i] - 0.2), y[i] + 0.2)
    def radius(i):
        a, b, c = P[max(0, i - 3)], P[i], P[min(n - 1, i + 3)]
        ab, bc, ca = np.linalg.norm(b - a), np.linalg.norm(c - b), np.linalg.norm(a - c)
        area = abs((b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])) / 2
        return 1e9 if area < 1e-6 else ab * bc * ca / (4 * area)
    rad = np.array([radius(i) for i in range(3, n - 3)])
    grade = np.abs(np.diff(y)) / 4.0
    gap = y - g
    tunnel = gap < -6.0; trestle = gap > 5.0
    for name, idx in stops.items():
        u = P[min(n - 1, idx + 10)] - P[max(0, idx - 10)]; u = u / np.linalg.norm(u)
        dev = np.abs((P[max(0, idx - 10):idx + 11] - P[idx]) @ np.array([-u[1], u[0]])).max()
        print("  %-14s stop at point %d; its 80 m of platform %.2f m off straight at most" % (name, idx, dev))
    print("line: %.0f m, %d points, %d stations; tightest curve %.0f m (%d points under 70 m), steepest grade %.1f %%; tunnel %.0f m, trestle %.0f m"
          % ((n - 1) * 4.0, n, len(stops), rad.min(), int((rad < 70).sum()), grade.max() * 100, tunnel.sum() * 4.0, trestle.sum() * 4.0))
    near = min(math.hypot(x - k[0], z - k[1]) - k[2] for x, z in P[::3] for k in KEEP)
    print("  closest to a keep-out: %.0f m inside its margin" % -near if near < 0 else "  every keep-out clear by %.0f m or more" % near)
    with open(os.path.join(REPO, "unity", "Land", "WinterIsle.railnet"), "w", newline="\n") as f:
        f.write("# the Winter Isle railway network, from tools/railnet/loop/route.py (release S: the half-size island; one double-track line, no summit spur)\n")
        f.write("# LINE name closed|open; P x y z (track level, the top of the ballast), every 4 m in running order; S index Name (the station's middle)\n")
        f.write("LINE line open\n")
        for (x, z), h in zip(P, y): f.write("P %.2f %.2f %.2f\n" % (x, h, z))
        for name, idx in sorted(stops.items(), key=lambda kv: kv[1]): f.write("S %d %s\n" % (idx, name))
    H, W = G.shape
    img = np.zeros((H, W, 3), np.uint8); img[:] = (25, 55, 90)
    land = ~SEA
    sh = np.clip(200 + GF * 0.15, 0, 255).astype(np.uint8)
    img[land] = np.stack([sh, sh, sh], axis=-1)[land]
    im = Image.fromarray(img[::-1]); dr = ImageDraw.Draw(im)
    def Q(x, z): return ((x - X0) / CELL, H - 1 - (z - Z0) / CELL)
    for x, z, r, nm in KEEP: q = Q(x, z); dr.ellipse([q[0] - r / CELL, q[1] - r / CELL, q[0] + r / CELL, q[1] + r / CELL], outline=(200, 160, 40))
    for i in range(n - 1):
        col = (20, 20, 20) if tunnel[i] else (255, 140, 0) if trestle[i] else (170, 20, 30)
        dr.line([Q(*P[i]), Q(*P[i + 1])], fill=col, width=3)
    for name, idx in stops.items():
        q = Q(*P[idx]); dr.rectangle([q[0] - 5, q[1] - 5, q[0] + 5, q[1] + 5], fill=(255, 255, 255), outline=(120, 20, 30), width=2); dr.text((q[0] + 8, q[1] - 6), name, fill=(0, 0, 0))
    im.save(os.path.join(OUT, "plan.png"))
    json.dump({"length_m": (n - 1) * 4.0, "stations": stops, "min_radius": float(rad.min()), "max_grade": float(grade.max()),
               "tunnel_m": float(tunnel.sum() * 4.0), "trestle_m": float(trestle.sum() * 4.0)}, open(os.path.join(OUT, "metrics.json"), "w"), indent=1)
    print("wrote unity/Land/WinterIsle.railnet and", os.path.join(OUT, "plan.png"))


if __name__ == "__main__":
    main()
