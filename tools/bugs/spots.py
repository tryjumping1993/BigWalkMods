"""Shoots places the island build's seam checks listed (logs/seams.tsv), for looking at what a count means: for each
spot given (x,z), or the N biggest clusters of a check, a view from 14 m up and 10 m off, and one at eye height from
9 m, both looking at the spot; laid out as a contact sheet shots/bugs/spots-<name>.jpg with what the checks found there.

  python spots.py --check L1 --top 8 [--name l1]
  python spots.py --at "-2635,-1679" --at "-753,-999" [--name some]
"""
import argparse, math, os, sys, time
from collections import defaultdict
sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "record"))
from rec import g
from PIL import Image, ImageDraw

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ap = argparse.ArgumentParser()
ap.add_argument("--check")
ap.add_argument("--top", type=int, default=8)
ap.add_argument("--at", action="append", default=[])
ap.add_argument("--name", default="spots")
a = ap.parse_args()
finds = []
for row in open(os.path.join(REPO, "logs", "seams.tsv"), encoding="utf-8"):
    if row.startswith("#") or not row.strip(): continue
    x, y, z, c, d = row.rstrip("\n").split("\t", 4)
    finds.append((float(x), float(y), float(z), c, d))
spots = []
for s in a.at:
    x, z = (float(v) for v in s.split(","))
    near = [f for f in finds if math.hypot(f[0] - x, f[2] - z) < 12]
    y = sum(f[1] for f in near) / len(near) if near else float(g("ground?x=%.1f&z=%.1f" % (x, z)).split()[-1])
    spots.append((x, y, z, near))
if a.check:
    cl = defaultdict(list)
    for f in finds:
        if f[3] == a.check: cl[(round(f[0] / 16), round(f[2] / 16))].append(f)
    for k, fs in sorted(cl.items(), key=lambda kv: -len(kv[1]))[:a.top]:
        x = sum(f[0] for f in fs) / len(fs); y = sum(f[1] for f in fs) / len(fs); z = sum(f[2] for f in fs) / len(fs)
        spots.append((x, y, z, [f for f in finds if math.hypot(f[0] - x, f[2] - z) < 12]))
g("render?awake=1"); g("active?name=GameOverlay&on=0")
w, h = 640, 360
sheet = Image.new("RGB", (2 * w, len(spots) * (h + 34)), (18, 18, 22))
d = ImageDraw.Draw(sheet)
try:
    for n, (x, y, z, near) in enumerate(spots):
        g("teleport?x=%.1f&y=%.1f&z=%.1f" % (x + 10, y + 2, z + 4)); time.sleep(3.5); g("time?hour=13"); time.sleep(0.5)
        kinds = defaultdict(int)
        for f in near: kinds[f[3]] += 1
        d.text((6, n * (h + 34) + 3), "%.0f, %.0f, %.0f: %s" % (x, y, z, ", ".join("%s %d" % kv for kv in sorted(kinds.items()))), fill=(240, 240, 240))
        d.text((6, n * (h + 34) + 17), (near[0][4] if near else "")[:120], fill=(190, 190, 200))
        for c, (cam, tgt) in enumerate([((x + 10, y + 14, z + 4), (x, y, z)), ((x + 8, y + 1.7, z + 4), (x, y + 0.5, z))]):
            name = "spot_%s_%d_%d" % (a.name, n, c)
            g("shot?file=%s&cx=%.1f&cy=%.1f&cz=%.1f&tx=%.1f&ty=%.1f&tz=%.1f&fov=60" % ((name,) + cam + tgt))
            f = os.path.join(REPO, "shots", name + ".png")
            if os.path.exists(f):
                sheet.paste(Image.open(f).convert("RGB").resize((w, h)), (c * w, n * (h + 34) + 34)); os.remove(f)
finally:
    g("active?name=GameOverlay&on=1")
out = os.path.join(REPO, "shots", "bugs", "spots-%s.jpg" % a.name)
sheet.save(out, quality=82)
print(out)
