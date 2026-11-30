"""Finds new sites for the puzzles a smaller island leaves without ground (release S, step S3), on a trial's land.

  python tools/sites/resite.py <layout.json>        (the layout's trial land must exist: shrinkplan.py builds it)

Each puzzle in the layout's "move" list gets the free spot that needs the least levelling for its footprint, 70 m or
more from every other site, off the plaza, the lake, the airfield, the gondola's line, the dinosaurs' homes and the
ski face's runs (the face's middle, within 0.5 radians of its bearing and above its last 120 m), biggest puzzles first,
nearer the plaza preferred. Writes the layout back with the new sites (and "moved": old -> new).
"""
import json, math, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import shrinkplan as sp

PLAZA = np.array([-705.0, -795.0])


def main():
    lf = sys.argv[1]
    layout = json.load(open(lf))
    name = os.path.splitext(os.path.basename(lf))[0]
    x0, z0, cell, g = sp.read_land(os.path.join(sp.TRIAL, name + ".land"))
    H, W = g.shape
    fp = sp.footprints()
    kn = layout["knobs"]
    peak = np.array([kn.get("peakX", -2250.0), kn.get("peakZ", -1900.0)])
    ski_r, bearing = kn.get("skiRadius", 1450.0), kn.get("skiBearing", 0.32)
    fixed = {n: np.array(xz, float) for n, xz in layout["sites"].items() if n not in layout["move"]}
    taken = [(xz, math.hypot(*fp.get(n, (20, 20))) / 2) for n, xz in fixed.items() if n not in ("WinterIsle", "BwmTutorial", "IslandGear", "Dinosaurs")]
    avoid = [(PLAZA, 90.0), (np.array([-822.0, -1012.0]), 70.0)]
    avoid += [(np.array(h, float), 55.0) for h in layout.get("dinoHomes", [])]
    # the airfield: its strip and apron (WinterIsleAirport), as a few circles
    F = np.array([math.sin(math.radians(70)), math.cos(math.radians(70))]); R = np.array([F[1], -F[0]])
    for u in range(-95, 96, 30): avoid.append((np.array([-530.0, -870.0]) + F * u, 35.0))
    for u in (-30, 0, 30): avoid.append((np.array([-530.0, -870.0]) + F * u + R * 40, 40.0))
    def on_runs(p):
        d = p - peak; r = math.hypot(*d)
        off = math.atan2(d[1], d[0]) - bearing
        off = (off + math.pi) % (2 * math.pi) - math.pi
        return r < ski_r - 120 and abs(off) < 0.5
    def gondola(p):
        a, b = PLAZA, peak; t = np.clip(np.dot(p - a, b - a) / np.dot(b - a, b - a), 0, 1)
        return np.linalg.norm(p - (a + (b - a) * t)) < 30
    out = {}
    order = sorted(layout["move"], key=lambda n: -math.hypot(*fp.get(n, (20, 20))))
    for n in order:
        rad = math.hypot(*fp.get(n, (20, 20))) / 2
        best = None
        for j in range(4, H - 4, 3):
            for i in range(4, W - 4, 3):
                p = np.array([x0 + i * cell, z0 + j * cell])
                if np.isnan(g[j, i]) or g[j, i] < 3 or g[j, i] > 120: continue
                if any(np.linalg.norm(p - q) < max(70.0, r + rad + 20) for q, r in taken): continue
                if any(np.linalg.norm(p - q) < r + rad for q, r in avoid): continue
                if on_runs(p) or gondola(p): continue
                k = int(math.ceil(rad / cell))
                patch = g[max(0, j - k):j + k + 1, max(0, i - k):i + k + 1]
                if np.isnan(patch).any(): continue
                relief = float(np.nanmax(patch) - np.nanmin(patch))
                ring = g[max(0, j - k - 8):j + k + 9, max(0, i - k - 8):i + k + 9]
                if np.isnan(ring).sum() > 0.05 * ring.size: continue      # (not on the coast's edge)
                score = relief * 3.0 + np.linalg.norm(p - PLAZA) * 0.01
                if best is None or score < best[0]: best = (score, p, relief)
        if best is None:
            print("  no room for", n); continue
        _, p, relief = best
        out[n] = [round(float(p[0])), round(float(p[1]))]
        taken.append((p, rad))
        print("  %-18s -> %6.0f %6.0f  (levelling %.1f m across its %.0f m, %.0f m from the plaza)" % (n, p[0], p[1], relief, rad * 2, np.linalg.norm(p - PLAZA)))
    layout.setdefault("moved", {})
    for n, xz in out.items():
        layout["moved"][n] = [layout["sites"].get(n), xz]
        layout["sites"][n] = xz
    json.dump(layout, open(lf, "w"), indent=1)


if __name__ == "__main__":
    main()
