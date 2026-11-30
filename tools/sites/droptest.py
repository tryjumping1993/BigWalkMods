"""Checks the Crystal Cavern's way down has floor under every part of its walkway: sets the test player down 1 m over the
floor at points along it and to either side, out to just inside the edge of the band where the rock's floor has no
collider (0.74 of the passage's half-width), and reports any that fall, and any point where Winter Walk does not count
the player as inside the cave (CrystalDriver.Cave below 1: the mist and the sky's light would come in). Also a fan round
the bend at the corkscrew's foot. Reads the path as the cavern's last build laid it (unity/Land/CrystalCavern.descent).
Needs the game hosting a walk (bwm.ps1 play); about 2.5 s a point.

  python droptest.py [--every 3] [--edge 0.7] [--ends]
--edge: how far out, as a share of the half-width (0.74 is the band's edge); --ends: also a 0.5 m grid 4 m across round each
end of the walkway (where the path crosses 0.5 m below the cave's floor), where a rock face can lose its collider with only
part of it over the ramp (release S: one at the upper end, which a walk up fell through and the 3 m set-downs missed)
"""
import argparse, math, os, re, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "record"))
from rec import g

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ap = argparse.ArgumentParser()
ap.add_argument("--every", type=int, default=3)
ap.add_argument("--edge", type=float, default=0.7)
ap.add_argument("--ends", action="store_true")
a = ap.parse_args()
nodes = []
for row in open(os.path.join(REPO, "unity", "Land", "CrystalCavern.descent")):
    if row.startswith("#") or not row.strip():
        continue
    nodes.append(tuple(float(v) for v in row.split()))
n = len(nodes)
floorJ = nodes[-1][1]
J = [float(v) for v in [r for r in open(os.path.join(REPO, "unity", "Land", "WinterIsle.mine")) if r.startswith("J")][0].split()[1:]]
plate, into = (J[1], J[2], J[3]), (J[4], J[5])


def past_plate(x, z):      # metres past the plate into the cave (the path's last points run 0.8 m into the island's adit)
    return (x - plate[0]) * into[0] + (z - plate[2]) * into[1]


def side(k):
    p, q = nodes[max(k - 1, 0)], nodes[min(k + 1, n - 1)]
    t = (q[0] - p[0], q[2] - p[2]); tl = math.hypot(*t)
    return (t[1] / tl, -t[0] / tl)


points = []
for k in range(1, n - 1, a.every):
    if nodes[k][1] > nodes[0][1] - 0.6:      # (the level start in the grotto: no walkway, the cave's own floor)
        continue
    if past_plate(nodes[k][0], nodes[k][2]) < 0.5:      # (the island's adit, 1.35 m wide: not the cave's)
        continue
    r = side(k)
    for lat in (0.0, a.edge * nodes[k][3], -a.edge * nodes[k][3]):
        points.append((k, lat, nodes[k][0] + r[0] * lat, nodes[k][1], nodes[k][2] + r[1] * lat))
foot = next(k for k in range(n) if abs(nodes[k][1] - floorJ) < 0.02)      # the first point on the level floor
for ang in range(0, 360, 30):
    for share in (0.4, a.edge):
        rad = share * nodes[foot][3]
        points.append((foot, rad, nodes[foot][0] + rad * math.sin(math.radians(ang)), nodes[foot][1], nodes[foot][2] + rad * math.cos(math.radians(ang))))

if a.ends:
    top = nodes[0][1]      # the cave's floor where the way down leaves the grotto
    for k in range(1, n):
        if (nodes[k - 1][1] > top - 0.5) != (nodes[k][1] > top - 0.5):
            for gx in range(-4, 5):
                for gz in range(-4, 5):
                    points.append((k, 0.5 * math.hypot(gx, gz), nodes[k][0] + gx * 0.5, nodes[k][1], nodes[k][2] + gz * 0.5))
g("render?awake=1")
fell, dim = [], []
for k, lat, x, y, z in points:
    g("teleport?x=%.2f&y=%.2f&z=%.2f" % (x, y + 1.0, z))
    time.sleep(2.2)
    py = float(re.findall(r"-?\d+\.\d+", g("player").splitlines()[0])[1])
    cave = float(re.findall(r"-?\d+\.?\d*", g("get?path=WinterWalk.CrystalDriver.Cave"))[-1])
    if y - py > 0.6:
        fell.append((k, lat)); print("FELL: point %d %+.1f m: floor %.2f, player at %.2f" % (k, lat, y, py), flush=True)
    if cave < 0.99:
        dim.append((k, lat)); print("OUTSIDE the cave's boxes: point %d %+.1f m (Cave %.2f)" % (k, lat, cave), flush=True)
print("%d set-downs over %d points of the path (the corkscrew's foot at point %d): %d fell, %d outside the cave's boxes"
      % (len(points), n, foot, len(fell), len(dim)), flush=True)
sys.exit(1 if fell else 0)
