"""Tests the mine's stop buttons and the Crystal Cavern's halt chamber from the running game (bwm.ps1 play).

  python tools/record/minestop.py [trip]

1. The stop button: clicks "Mine Stop <trip>" as the game does (the companion's use), checks every mantrip stands still
   while held (MineDriver.HoldState), clicks it again and checks they move.
2. The halt chamber: shoots it from both ends and from the adit's mouth (shots/halt-*.png), and sets the test player
   down on its floor beside the track to see that it stands there.
"""
import math, os, re, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rec import g, setv, getv, find

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
trip = int(sys.argv[1]) if len(sys.argv) > 1 else 1
setv("WinterWalk.MineDriver.ForceOpen", "true")
g("render?awake=1")
time.sleep(2)


def trips():
    return [find("Mantrip %d" % k)[1] for k in range(5)]


before = trips()
print(g("use?name=Mine%%20Stop%%20%d" % trip).strip()[:120])
time.sleep(2.5)
print("hold:", getv("WinterWalk.MineDriver.HoldState"))
a = trips(); time.sleep(4); b = trips()
moved = max(math.dist(p, q) for p, q in zip(a, b))
print("RESULT held: the mantrips moved at most %.2f m in 4 s (expected 0)" % moved)
print(g("use?name=Mine%%20Stop%%20%d" % trip).strip()[:120])
time.sleep(2.5)
print("hold:", getv("WinterWalk.MineDriver.HoldState"))
a = trips(); time.sleep(3); b = trips()
moved = max(math.dist(p, q) for p, q in zip(a, b))
print("RESULT let go: the fastest mantrip moved %.1f m in 3 s (expected tens)" % moved)

# the halt chamber
line = []
for row in open(os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.mineline")):
    f = row.split()
    if len(f) >= 5 and f[0] not in ("L", "#"):
        line.append((float(f[0]), float(f[1]), float(f[2]), int(f[3]), int(f[4])))
j = [i for i, p in enumerate(line) if p[4] == 2][0]
J = [float(v) for v in [r for r in open(os.path.join(REPO, "unity", "Land", "WinterIsle.mine")) if r.startswith("J")][0].split()[1:]]
plate, into = (J[1], J[2], J[3]), (J[4], J[5])
c = line[j]
a, b = line[j - 3], line[j + 3]
fx, fz = (b[0] - a[0]) / math.dist((a[0], a[2]), (b[0], b[2])), (b[2] - a[2]) / math.dist((a[0], a[2]), (b[0], b[2]))
stand = (c[0] + into[0] * 4.0, c[1] + 1.0, c[2] + into[1] * 4.0)
g("teleport?x=%.2f&y=%.2f&z=%.2f" % stand); time.sleep(3)
g("press?action=jump&ms=200"); time.sleep(2)
me = [float(v) for v in re.findall(r"-?\d+\.\d+", g("player").splitlines()[0])[:3]]
print("RESULT floor: set down 4 m from the track at %.2f, stands at %.2f (the floor is at %.2f)" % (stand[1], me[1], c[1] - 0.17))
for name, cam, tgt in (("halt-end1", (c[0] - fx * 12.5 - into[0] * 2, c[1] + 2.6, c[2] - fz * 12.5 - into[1] * 2), (c[0] + fx * 4, c[1] + 1.2, c[2] + fz * 4)),
                       ("halt-end2", (c[0] + fx * 12.5 + into[0] * 2, c[1] + 2.6, c[2] + fz * 12.5 + into[1] * 2), (c[0] - fx * 4, c[1] + 1.2, c[2] - fz * 4)),
                       ("halt-adit", (c[0] - into[0] * 5.5, c[1] + 1.8, c[2] - into[1] * 5.5), (plate[0], plate[1] + 1.2, plate[2]))):
    g("shot?file=%s&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=75" % ((name,) + cam + tgt))
    print("  shot", name)
setv("WinterWalk.MineDriver.ForceOpen", "false")
