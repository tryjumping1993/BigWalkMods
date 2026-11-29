"""The Crystal Cavern's way down to the mine, laid out as CrystalCavernPuzzle.DesignDescent lays it out: from the
junction the island's last build chose (unity/Land/WinterIsle.mine, the "J" line) and the line
(WinterIsle.mineline). Prints the clearances and writes the path's floor points, in world metres, to
Z:/Temp/claude/BigWalkMods/descent-nodes.txt (x y z, one a metre), for walking and recording it.

  python descent.py

Keep the constants in step with CrystalCavernPuzzle.cs (ScrewRadius, ScrewFromLine, ScrewSlope, ScrewTop, the grotto).
"""
import math, os

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
CX, CY, CZ = -2392.0, 116.0, -2356.0
R, D, SLOPE, TOP = 19.0, 31.0, 0.28, -4.0
HALF_WIDTH, DEPTH = 1.45, 4.0
GROTTO_AT, GROTTO_HALF = (24.0, 4.0, -33.0), (12.0, 8.0, 11.0)
OUT = r"Z:\Temp\claude\BigWalkMods\descent-nodes.txt"

J = None
for row in open(os.path.join(REPO, "unity", "Land", "WinterIsle.mine")):
    p = row.split()
    if p and p[0] == "J":
        J = [float(v) for v in p[1:]]
if J is None:
    raise SystemExit("no junction in unity/Land/WinterIsle.mine: build WinterIsle first")
plate = (J[1] - CX, J[2] - CY, J[3] - CZ)
into = (J[4], J[5]); il = math.hypot(*into); into = (into[0] / il, into[1] / il)
across = (into[1], -into[0])
floorJ = plate[1]
lineAt = (plate[0] - into[0] * (HALF_WIDTH - 0.05 + DEPTH), plate[2] - into[1] * (HALF_WIDTH - 0.05 + DEPTH))
centre = (lineAt[0] + into[0] * D, lineAt[1] + into[1] * D)
tip = (GROTTO_AT[0] + GROTTO_HALF[0] * 0.83, 0.3, GROTTO_AT[2])
bottom = math.atan2(-into[1], -into[0])
towards = math.atan2(tip[2] - centre[1], tip[0] - centre[0])
beta = math.acos(min(1.0, R / max(math.hypot(tip[0] - centre[0], tip[2] - centre[1]), R + 0.01)))   # the way in meets the circle along it
drop = TOP - floorJ
best = None
for sense in (1, -1):
    t = ((bottom - (towards + sense * beta)) * sense) % (2 * math.pi)
    while drop / (t * R * 0.92) > SLOPE:
        t += 2 * math.pi
    if best is None or t < best[0]:
        best = (t, sense)
total, sense = best
top_a = bottom - sense * total
def ring(a, y, out=0.0): return (centre[0] + (R + out) * math.cos(a), y, centre[1] + (R + out) * math.sin(a))
def tangent(a): return (-math.sin(a) * sense, math.cos(a) * sense)
def smooth(t): t = min(1.0, max(0.0, t)); return t * t * (3 - 2 * t)

nodes = []
top = ring(top_a, TOP)
ex = (top[0] - tip[0], top[2] - tip[2]); el = math.hypot(*ex); ex = (ex[0] / el, ex[1] / el)
for s in range(-5, 5):
    nodes.append((tip[0] + ex[0] * s, 0.3, tip[2] + ex[1] * s))
p0 = (tip[0] + ex[0] * 4, 0.3, tip[2] + ex[1] * 4)
p1 = (p0[0] + ex[0] * 7, 0.3, p0[2] + ex[1] * 7)
tg = tangent(top_a)
p2 = (top[0] - tg[0] * 8, TOP, top[2] - tg[1] * 8)
steps = math.ceil(math.dist(p0, top) + 4)
for i in range(1, steps + 1):
    u = i / steps; v = 1 - u
    q = [v ** 3 * p0[k] + 3 * v * v * u * p1[k] + 3 * v * u * u * p2[k] + u ** 3 * top[k] for k in range(3)]
    q[1] = 0.3 + (TOP - 0.3) * smooth(u)
    nodes.append(tuple(q))
length = total * R
for i in range(1, math.ceil(length) + 1):
    u = i / math.ceil(length)
    nodes.append(ring(top_a + sense * total * u, TOP + (floorJ - TOP) * min(1.0, u / 0.92)))
foot = nodes[-1]
neck_end = (plate[0] - into[0] * 0.8, floorJ, plate[2] - into[1] * 0.8)
nl = math.hypot(neck_end[0] - foot[0], neck_end[2] - foot[2])
for s in range(1, int(nl) + 1):
    nodes.append((foot[0] + (neck_end[0] - foot[0]) * s / nl, floorJ, foot[2] + (neck_end[2] - foot[2]) * s / nl))

walked = sum(math.dist(nodes[i], nodes[i - 1]) for i in range(1, len(nodes)))
print("junction plate at (%.1f, %.1f, %.1f) local; corkscrew centre (%.1f, %.1f), %.2f turns (%s), ramp %.2f; %d m in all"
      % (plate[0], plate[1], plate[2], centre[0], centre[1], total / (2 * math.pi), "anticlockwise" if sense > 0 else "clockwise", drop / (length * 0.92), walked))
pts = []
for l in open(os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.mineline")):
    q = l.split()
    if len(q) < 4 or q[0] in ("L", "#") or q[3] == "2":
        continue
    pts.append((float(q[0]) - CX, float(q[1]) - 0.17 - CY, float(q[2]) - CZ))
worst = (1e9, None, None)
for n in nodes:
    if math.hypot(n[0] - plate[0], n[2] - plate[2]) < 9:
        continue
    pc = (n[0], n[1] + 2.0, n[2])
    for q in pts:
        if abs(q[0] - pc[0]) > 30 or abs(q[2] - pc[2]) > 30:
            continue
        c = math.dist(pc, (q[0], q[1] + 0.9, q[2])) - 3.3 - 1.6
        if c < worst[0]:
            worst = (c, n, q)
print("least rock between the way down and the line elsewhere: %.1f m (at %s, the line at %s)" % (worst[0], tuple(round(v, 1) for v in worst[1]), tuple(round(v, 1) for v in worst[2])))
with open(OUT, "w") as f:
    for n in nodes:
        f.write("%.2f %.2f %.2f\n" % (n[0] + CX, n[1] + CY, n[2] + CZ))
print("%d floor points written to %s" % (len(nodes), OUT))
