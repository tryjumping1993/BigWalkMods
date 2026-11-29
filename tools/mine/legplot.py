"""Draws the mine's line as the island's last build routed it (logs/mine-route.txt, written even when the build fails on a
leg over 30 s) over the island's ground, with the stops, each leg's ride time and what the route had to keep off.

  python tools/mine/legplot.py [land]      (land: the height grid to draw; default unity/Land/WinterIsle.land, or the
                                            half-size trial's Z:/Temp/claude/BigWalkMods/trial/halfR4.land)
writes Z:/Temp/claude/BigWalkMods/mine/legs.png
"""
import math, os, struct, sys
import numpy as np
from PIL import Image, ImageDraw

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LAND = sys.argv[1] if len(sys.argv) > 1 else os.path.join(REPO, "unity", "Land", "WinterIsle.land")
OUT = r"Z:\Temp\claude\BigWalkMods\mine"
os.makedirs(OUT, exist_ok=True)
d = open(LAND, "rb").read()
X0, Z0, C, NX, NZ = struct.unpack("<fffii", d[:20])
G = np.frombuffer(d, dtype="<f4", count=(NX + 1) * (NZ + 1), offset=20).reshape((NZ + 1, NX + 1)).astype(float)
G = np.where(np.isnan(G), -10, G)
H, W = G.shape
img = np.zeros((H, W, 3), np.uint8)
img[:] = (25, 55, 90)
land = G > 0.3
low = (G > 0.3) & (G < 2.6)            # ground the mine may not pass under (WinterIsleMine.FindRoute: under 2.6 m)
shade = np.clip(170 + G * 0.25, 0, 255).astype(np.uint8)
img[land] = np.stack([shade, shade, shade], -1)[land]
img[low] = (120, 170, 200)
im = Image.fromarray(img[::-1]); dr = ImageDraw.Draw(im)


def Q(x, z): return ((x - X0) / C, H - 1 - (z - Z0) / C)


pts = []
for row in open(os.path.join(REPO, "logs", "mine-route.txt")):
    if row.startswith("#") or not row.strip(): continue
    f = row.split(); pts.append((float(f[0]), float(f[1]), float(f[2]), int(f[3]), int(f[4])))
n = len(pts)
for i in range(n):
    a, b = pts[i], pts[(i + 1) % n]
    col = (220, 120, 0) if a[3] == 0 else (40, 40, 40) if a[3] == 2 else (170, 20, 30)
    dr.line([Q(a[0], a[2]), Q(b[0], b[2])], fill=col, width=2)
stops = [i for i, p in enumerate(pts) if p[4]]
for k, i in enumerate(stops):
    q = Q(pts[i][0], pts[i][2])
    dr.rectangle([q[0] - 5, q[1] - 5, q[0] + 5, q[1] + 5], fill=(255, 255, 255) if pts[i][4] == 1 else (60, 200, 220), outline=(0, 0, 0))
    dr.text((q[0] + 7, q[1] - 6), str(k), fill=(0, 0, 0))
im.save(os.path.join(OUT, "legs.png"))
print("wrote", os.path.join(OUT, "legs.png"), n, "points,", len(stops), "stops")
