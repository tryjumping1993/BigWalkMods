"""The plan map for release S (step S3): today's island and the layout's, with the puzzles' moves, a sketch of the mine
on the new island (its stations, each leg's ride time at today's speeds), the cavern and its junction, the railway's
proposed stations, the airfield, the old and new peaks.
  python tools/sites/shrinkdraw.py <layout.json>      -> shots/shrink/<name>-plan.png and <name>-mine.json
"""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import shrinkplan as sp

SCALE = 1.5      # pixels per 3 m cell


def ride(track):      # MineDriver: 20 m/s, easing over 34 m into each stop (12.58 s for the first 68 m)
    return 12.58 + max(0.0, track - 68.0) / 20.0 if track >= 68.0 else 12.58 * track / 68.0


def font(size):
    for f in ("arialbd.ttf", "arial.ttf"):
        try: return ImageFont.truetype(f, size)
        except OSError: pass
    return ImageFont.load_default()


def main():
    lf = sys.argv[1]
    layout = json.load(open(lf))
    name = os.path.splitext(os.path.basename(lf))[0]
    ox0, oz0, cell, og = sp.read_land(sp.OLD_LAND)
    new = sp.read_land(os.path.join(sp.TRIAL, name + ".land"))
    ng = sp.resample(new, (ox0, oz0, cell, og))
    H, W = og.shape
    img = np.zeros((H, W, 3), np.float32); img[:] = (0.11, 0.24, 0.38)
    gy, gx = np.gradient(np.nan_to_num(ng, nan=0.0))
    shade = np.clip(0.85 + (-gx * 0.5 + gy * 0.7) * 0.22, 0.5, 1.15)
    keep = ~np.isnan(ng)
    hcol = np.clip(np.nan_to_num(ng, nan=0) / 600.0, 0, 1)[..., None]
    base = np.array([0.93, 0.95, 0.98]) * (1 - 0.25 * hcol) + np.array([0.62, 0.64, 0.7]) * 0.25 * hcol
    img[keep] = (base * shade[..., None])[keep]
    gone = ~np.isnan(og) & ~keep
    img[gone] = (0.62, 0.34, 0.3)
    im = Image.fromarray((np.clip(img[::-1], 0, 1) * 255).astype(np.uint8)).resize((int(W * SCALE), int(H * SCALE)), Image.BILINEAR)
    d = ImageDraw.Draw(im, "RGBA")
    def P(x, z): return ((x - ox0) / cell * SCALE, (H - 1 - (z - oz0) / cell) * SCALE)
    f12, f14, f18 = font(12), font(14), font(18)
    kn = layout["knobs"]
    peak_new = (kn.get("peakX", -2250.0), kn.get("peakZ", -1900.0))
    # the gondola, the airfield
    d.line([P(-705, -795), P(*peak_new)], fill=(200, 30, 30, 200), width=3)
    F = (math.sin(math.radians(70)), math.cos(math.radians(70))); R = (F[1], -F[0])
    strip = [P(-530 + F[0] * u + R[0] * v, -870 + F[1] * u + R[1] * v) for u, v in ((-95, -15), (95, -15), (95, 15), (-95, 15))]
    d.polygon(strip, fill=(70, 70, 80, 230))
    # the railway's proposed stations
    for (x, z) in layout.get("railStations", []):
        px, pz = P(x, z); d.rectangle([px - 6, pz - 6, px + 6, pz + 6], fill=(255, 255, 255, 255), outline=(120, 20, 30, 255), width=3)
    # the mine: legs and stations
    mine = layout.get("mine", {})
    st = mine.get("stations", [])
    legs = []
    for a in range(len(st)):
        b = (a + 1) % len(st)
        (x1, z1, n1), (x2, z2, n2) = st[a], st[b]
        straight = math.hypot(x2 - x1, z2 - z1); track = straight * mine.get("trackRatio", 1.15); t = ride(track)
        legs.append({"from": n1, "to": n2, "straight": round(straight), "track": round(track), "seconds": round(t, 1)})
        col = (40, 40, 45, 230) if t <= 30.0 else (220, 30, 30, 255)
        d.line([P(x1, z1), P(x2, z2)], fill=col, width=4)
        mx, mz = P((x1 + x2) / 2, (z1 + z2) / 2)
        d.text((mx + 4, mz - 14), "%.0f s" % t, fill=(20, 20, 25, 255) if t <= 30 else (220, 30, 30, 255), font=f14)
    for (x, z, n) in st:
        px, pz = P(x, z)
        junction = n.startswith("junction")
        if junction: d.regular_polygon((px, pz, 9), 4, rotation=45, fill=(140, 60, 200, 255), outline=(255, 255, 255, 255))
        else: d.rectangle([px - 7, pz - 7, px + 7, pz + 7], fill=(40, 40, 45, 255), outline=(255, 255, 255, 255), width=2)
    cav = mine.get("cavern")
    if cav:
        px, pz = P(*cav); d.regular_polygon((px, pz, 12), 6, fill=(140, 60, 200, 220), outline=(255, 255, 255, 255))
        d.text((px + 14, pz - 8), "Crystal Cavern", fill=(80, 20, 120, 255), font=f14)
    # puzzles
    sites = layout["sites"]
    moved = layout.get("moved", {})
    follows = set(layout.get("follows", []))
    for n, (x, z) in sites.items():
        if n in ("WinterIsle", "BwmTutorial", "IslandGear", "Dinosaurs", "SummitDiscGolf"): continue
        if n in moved:
            (ax, az), (bx, bz) = moved[n]
            d.line([P(ax, az), P(bx, bz)], fill=(250, 190, 40, 200), width=2)
            pa = P(ax, az); d.ellipse([pa[0] - 5, pa[1] - 5, pa[0] + 5, pa[1] + 5], outline=(250, 190, 40, 255), width=2)
            p = P(bx, bz); d.ellipse([p[0] - 7, p[1] - 7, p[0] + 7, p[1] + 7], fill=(30, 150, 70, 255), outline=(255, 255, 255, 255), width=2)
        elif n in follows:
            p = P(x, z); d.ellipse([p[0] - 7, p[1] - 7, p[0] + 7, p[1] + 7], fill=(240, 130, 30, 255), outline=(255, 255, 255, 255), width=2)
        else:
            p = P(x, z); d.ellipse([p[0] - 6, p[1] - 6, p[0] + 6, p[1] + 6], fill=(40, 100, 210, 255), outline=(255, 255, 255, 255), width=2)
        d.text((p[0] + 9, p[1] - 7), n, fill=(15, 20, 30, 255), font=f12)
    px, pz = P(-705, -795); d.regular_polygon((px, pz, 12), 3, fill=(20, 130, 60, 255), outline=(255, 255, 255, 255))
    px, pz = P(*peak_new); d.regular_polygon((px, pz, 13), 5, rotation=180, fill=(245, 200, 40, 255), outline=(255, 255, 255, 255))
    d.text((px + 14, pz - 9), "new summit", fill=(15, 20, 30, 255), font=f14)
    px, pz = P(-2250, -1900); d.line([px - 9, pz - 9, px + 9, pz + 9], fill=(255, 255, 255, 230), width=3); d.line([px - 9, pz + 9, px + 9, pz - 9], fill=(255, 255, 255, 230), width=3)
    d.text((px + 12, pz - 8), "old summit", fill=(255, 255, 255, 230), font=f14)
    out = os.path.join(sp.OUT, name + "-plan.png")
    im.save(out)
    json.dump({"legs": legs, "lap_seconds": round(sum(l["seconds"] for l in legs) + 7.0 * len(legs), 1), "track_m": sum(l["track"] for l in legs)},
              open(os.path.join(sp.OUT, name + "-mine.json"), "w"), indent=1)
    print("wrote", out)
    for l in legs: print("  %-22s -> %-22s %4d m straight, %4d m of track: %4.1f s" % (l["from"], l["to"], l["straight"], l["track"], l["seconds"]))
    print("  lap: %.0f s with a 7 s stop at each" % (sum(l["seconds"] for l in legs) + 7.0 * len(legs)))


if __name__ == "__main__":
    main()
