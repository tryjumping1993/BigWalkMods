"""Release S's layout, worked out offline (the plan's step S3): the Winter Isle at half its area.

A layout (JSON) gives the island's knobs (box, ovals, the mountain's peak, height and radii; see WinterIslePuzzle's
KnobFile) and a site for every island puzzle. This runs the island's own build of the ground alone with those knobs
(bwm.ps1 build WinterIsle -NoExport -NoPreview with BWM_ISLE_KNOBS set; the island's scene is put back with git
afterwards), then measures what came out against the island as built (unity/Land/WinterIsle.land):
  the land's area, and what was taken away by region, split into ground that carried something (a puzzle, the
  railway, a mine station, a lit path) and ground that carried nothing;
  walking distances from the plaza to every puzzle over ground a player can climb (steps of 27 degrees or less);
  which puzzles stand off the new land, and how much each site would have to be levelled;
and draws both islands (shots/shrink/<name>-map.png). Usage:
  python tools/sites/shrinkplan.py <layout.json> [--no-build]
"""
import json, math, os, struct, subprocess, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy import ndimage
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import dijkstra

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
TRIAL = r"Z:\Temp\claude\BigWalkMods\trial"
OLD_LAND = os.path.join(REPO, "unity", "Land", "WinterIsle.land")
OUT = os.path.join(REPO, "shots", "shrink")
PLAZA = (-705.0, -795.0)
MAX_STEP = math.tan(math.radians(27.0))


def read_land(path):
    d = open(path, "rb").read()
    x0, z0, cell, nx, nz = struct.unpack("<fffii", d[:20])
    g = np.frombuffer(d, dtype="<f4", count=(nx + 1) * (nz + 1), offset=20).reshape((nz + 1, nx + 1)).astype(np.float64)
    return x0, z0, cell, g


def sites_now():
    out = {}
    for name in os.listdir(os.path.join(REPO, "unity", "Assets", "Puzzles")):
        f = os.path.join(REPO, "unity", "Assets", "Puzzles", name, "site.json")
        if os.path.exists(f):
            s = json.load(open(f)); out[name] = (s["x"], s["z"])
    return out


def footprints():
    fp = {}
    log = os.path.join(REPO, "logs", "unity-list.log")
    for line in open(log, encoding="utf-8", errors="replace"):
        if "[BWM] Puzzle: " not in line: continue
        rest = line.split("[BWM] Puzzle: ")[1]
        name = rest.split(" (")[0]
        w, h = rest.split(", ")[1].split(" m)")[0].split(" x ")
        fp[name] = (float(w), float(h))
    return fp


SCENERY = {"WinterIsle", "BwmTutorial", "IslandGear", "Airfield", "Dinosaurs", "CastIronPizza", "LaCarreta", "SummitDiscGolf", "TheTree", "CrystalCavern"}


def run_trial(layout, name):
    os.makedirs(TRIAL, exist_ok=True)
    fp = footprints()
    sites = []
    for n, (x, z) in layout["sites"].items():
        if n in SCENERY or n not in fp: continue
        sites += [x, z, math.hypot(*fp[n]) / 2.0]
    for x, z, r in layout.get("extraSites", []): sites += [x, z, r]
    k = dict(layout["knobs"]); k["sites"] = sites; k["landOut"] = os.path.join(TRIAL, name + ".land")
    k.setdefault("dropFormerSites", True)
    kf = os.path.join(TRIAL, name + ".knobs.json")
    json.dump(k, open(kf, "w"), indent=1)
    env = dict(os.environ, BWM_ISLE_KNOBS=kf)
    r = subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", os.path.join(REPO, "tools", "bwm.ps1"),
                        "build", "WinterIsle", "-NoExport", "-NoPreview", "-AllowIssues"], env=env, capture_output=True, text=True, cwd=REPO)
    # (the build of the ground alone leaves the island's scene nearly empty and its light strings' list unwritten)
    subprocess.run(["git", "checkout", "--", "unity/Assets/Puzzles/WinterIsle", "unity/Land/Strings/WinterIsle.strings"], cwd=REPO, capture_output=True)
    for line in (r.stdout or "").splitlines():
        if "trial" in line or "knobs" in line or "FAIL" in line or "error" in line.lower(): print("   ", line.strip()[:200])
    return k["landOut"]


def walk_graph(x0, z0, cell, g):
    """distance along climbable steps, from every land point (scipy's Dijkstra over the 8-neighbour grid)"""
    H, W = g.shape
    land = ~np.isnan(g)
    idx = -np.ones((H, W), dtype=np.int64); idx[land] = np.arange(land.sum())
    rows, cols, wts = [], [], []
    for dj, di in ((0, 1), (1, 0), (1, 1), (1, -1)):
        A = lambda arr: arr[0:H - dj, max(0, -di):W - max(0, di)]      # each point...
        B = lambda arr: arr[dj:H, max(0, di):W - max(0, -di)]          # ...and its neighbour at (dj, di)
        a, b, ga, gb, ia, ib = A(land), B(land), A(g), B(g), A(idx), B(idx)
        run = cell * math.hypot(dj, di)
        ok = a & b
        rise = np.abs(np.where(ok, gb - ga, 0.0))
        ok &= rise <= MAX_STEP * run
        rows.append(ia[ok]); cols.append(ib[ok]); wts.append(np.full(ok.sum(), run) + rise[ok] * 2.0)
    r = np.concatenate(rows); c = np.concatenate(cols); w = np.concatenate(wts)
    n = int(land.sum())
    m = coo_matrix((np.concatenate([w, w]), (np.concatenate([r, c]), np.concatenate([c, r]))), shape=(n, n)).tocsr()
    return idx, m


def walk_from(x0, z0, cell, g, start, targets):
    idx, m = walk_graph(x0, z0, cell, g)
    H, W = g.shape
    def near(x, z):
        i, j = int(round((x - x0) / cell)), int(round((z - z0) / cell))
        best = None
        for r in range(0, 12):
            for dj in range(-r, r + 1):
                for di in range(-r, r + 1):
                    jj, ii = j + dj, i + di
                    if 0 <= jj < H and 0 <= ii < W and idx[jj, ii] >= 0: return idx[jj, ii]
        return -1
    s = near(*start)
    dist = dijkstra(m, indices=s, directed=False)
    out = {}
    for n, (x, z) in targets.items():
        t = near(x, z)
        out[n] = float(dist[t]) if t >= 0 and np.isfinite(dist[t]) else float("inf")
    return out


def resample(src, dst):
    """src's heights on dst's grid (both on the same 3 m lattice)"""
    sx0, sz0, cell, sg = src; dx0, dz0, _, dg = dst
    out = np.full(dg.shape, np.nan)
    oi, oj = int(round((dx0 - sx0) / cell)), int(round((dz0 - sz0) / cell))
    H, W = dg.shape
    for j in range(H):
        sj = j + oj
        if not 0 <= sj < sg.shape[0]: continue
        i0, i1 = max(0, -oi), min(W, sg.shape[1] - oi)
        if i1 > i0: out[j, i0:i1] = sg[sj, i0 + oi:i1 + oi]
    return out


def main():
    layout_file = sys.argv[1]
    layout = json.load(open(layout_file))
    name = os.path.splitext(os.path.basename(layout_file))[0]
    land_file = os.path.join(TRIAL, name + ".land")
    if "--no-build" not in sys.argv or not os.path.exists(land_file):
        print("trial build of", name, "...")
        land_file = run_trial(layout, name)
    old = read_land(sys.argv[sys.argv.index("--old") + 1] if "--old" in sys.argv else OLD_LAND)
    new = read_land(land_file)
    cell = old[2]
    og = old[3]; ng = resample(new, old)      # both on the old grid
    on, nn = ~np.isnan(og), ~np.isnan(ng)
    km2 = cell * cell / 1e6
    print("land: before %.3f km2, after %.3f km2 (%.0f %%)" % (on.sum() * km2, nn.sum() * km2, 100.0 * nn.sum() / on.sum()))
    # what was taken away, and whether anything stood on it
    H, W = og.shape
    xs = old[0] + np.arange(W) * cell; zs = old[1] + np.arange(H) * cell
    X, Z = np.meshgrid(xs, zs)
    used = np.zeros_like(on)
    fp = footprints()
    for n, (x, z) in sites_now().items():
        r = math.hypot(*fp.get(n, (20, 20))) / 2 + 30
        used |= (X - x) ** 2 + (Z - z) ** 2 < r * r
    for path, pick, rad in ((os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.railline"), "rail", 20.0),
                            (os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.lamps"), "lamps", 30.0)):
        pts = []
        for l in open(path):
            q = l.split()
            if not q or q[0].startswith("#"): continue
            if pick == "rail" and q[0] == "P": pts.append(((float(q[1]) + float(q[4])) / 2, (float(q[3]) + float(q[6])) / 2) if len(q) >= 8 else (float(q[1]), float(q[3])))
            if pick == "lamps" and len(q) >= 3: pts.append((float(q[0]), float(q[2])))
        for (x, z) in pts[::2]:
            j0, j1 = int((z - rad - old[1]) / cell), int((z + rad - old[1]) / cell) + 1
            i0, i1 = int((x - rad - old[0]) / cell), int((x + rad - old[0]) / cell) + 1
            j0, i0 = max(0, j0), max(0, i0)
            sub = (X[j0:j1, i0:i1] - x) ** 2 + (Z[j0:j1, i0:i1] - z) ** 2 < rad * rad
            used[j0:j1, i0:i1] |= sub
    removed = on & ~nn
    pk = (-2250.0, -1900.0)
    ang = np.degrees(np.arctan2(Z - pk[1], X - pk[0])) % 360
    dist = np.hypot(X - pk[0], Z - pk[1])
    region = np.full(og.shape, "the lowland", dtype=object)
    region[(dist < 1500)] = "the mountain's ski face (east)"
    region[(dist < 1500) & ((ang >= 75) & (ang < 165))] = "the mountain's north side"
    region[(dist < 1500) & ((ang >= 165) & (ang < 255))] = "the mountain's west and south-west sides"
    region[(dist < 1500) & ((ang >= 255) & (ang < 320))] = "the mountain's south side"
    region[X < -2300] = "the strip west of x -2300"
    rows = {}
    for r in sorted(set(region[removed])):
        sel = removed & (region == r)
        rows[r] = (float((sel & ~used).sum() * km2), float((sel & used).sum() * km2))
    print("taken away (km2: carried nothing / carried something):")
    for r, (a, b) in rows.items(): print("  %-42s %.3f / %.3f" % (r, a, b))
    # walking: the plaza to every puzzle, before and after
    sites_old = {n: xz for n, xz in sites_now().items() if n not in SCENERY or n in ("CastIronPizza", "TheTree")}
    sites_new = {n: tuple(xz) for n, xz in layout["sites"].items() if n in sites_old}
    kn = layout["knobs"]
    peak_new = (kn.get("peakX", -2250.0), kn.get("peakZ", -1900.0))
    before = walk_from(old[0], old[1], cell, og, PLAZA, dict(sites_old, **{"(the summit)": (-2250.0, -1900.0)}))
    after = walk_from(new[0], new[1], cell, new[3], PLAZA, dict(sites_new, **{"(the summit)": peak_new}))
    print("  the summit on foot: before %s, after %s" % (("%.0f m" % before["(the summit)"]) if np.isfinite(before["(the summit)"]) else "no way up",
                                                       ("%.0f m" % after["(the summit)"]) if np.isfinite(after["(the summit)"]) else "no way up"))
    before.pop("(the summit)"); after.pop("(the summit)")
    fin = lambda d: [v for v in d.values() if np.isfinite(v)]
    print("walking from the plaza (m, on slopes of 27 degrees or less): before median %.0f max %.0f; after median %.0f max %.0f" % (
        np.median(fin(before)), max(fin(before)), np.median(fin(after)), max(fin(after))))
    unreachable = [n for n, v in after.items() if not np.isfinite(v)]
    if unreachable: print("  NOT REACHABLE after:", ", ".join(sorted(unreachable)))
    off = [n for n, (x, z) in sites_new.items() if not (0 <= int(round((z - new[1]) / cell)) < new[3].shape[0] and 0 <= int(round((x - new[0]) / cell)) < new[3].shape[1]) or np.isnan(new[3][int(round((z - new[1]) / cell)), int(round((x - new[0]) / cell))])]
    if off: print("  OFF THE NEW LAND:", ", ".join(sorted(off)))
    report = {"name": name, "before_km2": float(on.sum() * km2), "after_km2": float(nn.sum() * km2), "removed": rows,
              "walk_before": before, "walk_after": after, "off_land": off, "unreachable": unreachable, "knobs": layout["knobs"]}
    os.makedirs(OUT, exist_ok=True)
    json.dump(report, open(os.path.join(OUT, name + "-report.json"), "w"), indent=1)
    draw(old, ng, removed, used, sites_old, sites_new, os.path.join(OUT, name + "-map.png"))
    print("wrote", os.path.join(OUT, name + "-map.png"))


def draw(old, ng, removed, used, sites_old, sites_new, out):
    x0, z0, cell, og = old
    H, W = og.shape
    img = np.zeros((H, W, 3), np.float32)
    img[:] = (0.10, 0.22, 0.36)
    gy, gx = np.gradient(np.nan_to_num(ng, nan=0.0))
    shade = np.clip(0.85 + (-gx * 0.5 + gy * 0.7) * 0.25, 0.55, 1.15)
    keep = ~np.isnan(ng)
    img[keep] = (np.array([0.92, 0.94, 0.97])[None, :] * shade[keep][:, None])
    img[removed & ~used] = (0.55, 0.35, 0.32)
    img[removed & used] = (0.85, 0.25, 0.2)
    img = img[::-1]
    im = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)).resize((W // 2, H // 2))
    d = ImageDraw.Draw(im)
    def P(x, z): return ((x - x0) / cell / 2, (H - 1 - (z - z0) / cell) / 2)
    for n, (x, z) in sites_old.items():
        nxz = sites_new.get(n)
        a = P(x, z)
        if nxz and math.hypot(nxz[0] - x, nxz[1] - z) > 5:
            b = P(*nxz)
            d.line([a, b], fill=(255, 200, 40), width=2)
            d.ellipse([b[0] - 5, b[1] - 5, b[0] + 5, b[1] + 5], fill=(40, 160, 60), outline=(255, 255, 255))
            d.ellipse([a[0] - 4, a[1] - 4, a[0] + 4, a[1] + 4], outline=(255, 200, 40), width=2)
        else:
            d.ellipse([a[0] - 5, a[1] - 5, a[0] + 5, a[1] + 5], fill=(40, 100, 200), outline=(255, 255, 255))
        t = nxz or (x, z)
        p = P(*t)
        d.text((p[0] + 7, p[1] - 6), n, fill=(255, 255, 255))
    pz = P(*PLAZA); d.regular_polygon((pz[0], pz[1], 9), 3, fill=(20, 140, 60), outline=(255, 255, 255))
    im.save(out)


if __name__ == "__main__":
    main()
