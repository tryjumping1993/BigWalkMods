"""Rides a mantrip standing on its front deck, from one stop to the next, and reports whether the test player stayed
aboard (release S, 2026-11-29: the tunnels are tall enough for a standing rider, and nobody is sat down any more).

  python tools/record/ridestand.py [trip] [seconds]      (trip: the mantrip's number, default 1; seconds to ride, 45)

Waits for the mantrip to stand at a station, teleports the test player onto its front deck, stands them up (a
teleported player is seated), and samples twice a second: where the player is against the mantrip, the player's
ground and Riders' state. The mine is forced open for the test.
"""
import math, os, re, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rec import g, setv, getv, find

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
trip = int(sys.argv[1]) if len(sys.argv) > 1 else 1
seconds = float(sys.argv[2]) if len(sys.argv) > 2 else 45.0
name = "Mantrip %d" % trip

line = []
for row in open(os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.mineline")):
    f = row.split()
    if len(f) >= 5 and f[0] not in ("L", "#"):
        line.append((float(f[0]), float(f[1]), float(f[2]), int(f[3]), int(f[4])))
stations = [p for p in line if p[4] == 1 and p[3] == 0]


def at():
    return find(name)[1]


setv("WinterWalk.MineDriver.ForceOpen", "true")
g("render?awake=1")
time.sleep(3)
# wait for the mantrip to stand still at a station
last, still = None, 0
for i in range(400):
    p = at()
    near = min(stations, key=lambda s: math.hypot(s[0] - p[0], s[2] - p[2]))
    d = math.hypot(near[0] - p[0], near[2] - p[2])
    if last and math.dist(p, last) < 0.05 and d < 3: still += 1
    else: still = 0
    last = p
    if still >= 1: break
    time.sleep(0.25)
else:
    raise SystemExit("the mantrip never stood at a station")
# its way on: the line's next points from the nearest one
k = min(range(len(line)), key=lambda j: math.hypot(line[j][0] - p[0], line[j][2] - p[2]))
a, b = line[k], line[(k + 3) % len(line)]
fx, fz = b[0] - a[0], b[2] - a[2]; fl = math.hypot(fx, fz); fx, fz = fx / fl, fz / fl
deck = (p[0] + fx * 1.85, p[1] + 0.54 + 0.85, p[2] + fz * 1.85)
yaw = math.degrees(math.atan2(fx, fz))
print("%s stands at %.1f, %.1f, %.1f (station %.0f, %.0f); onto its front deck" % (name, p[0], p[1], p[2], near[0], near[2]))
g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (deck[0], deck[1], deck[2], yaw)); time.sleep(0.6)
g("press?action=jump&ms=200"); time.sleep(1.0)
t0 = time.time()
worst, off, rows = 0.0, 0, []
moved = 0.0
start = at()
while time.time() - t0 < seconds:
    p = at()
    me = [float(v) for v in re.findall(r"-?\d+\.\d+", g("player").splitlines()[0])[:3]]
    flat = math.hypot(me[0] - p[0], me[2] - p[2]); up = me[1] - p[1]
    moved = max(moved, math.hypot(p[0] - start[0], p[2] - start[2]))
    state = getv("WinterWalk.Riders.State")
    rows.append((time.time() - t0, flat, up, state))
    worst = max(worst, flat)
    if flat > 3.5 or up < -1: off += 1
    print("%5.1f s  mantrip moved %6.1f m  player %4.2f m from its middle, %5.2f m over its rails  %s" % (time.time() - t0, moved, flat, up, state[:60]))
    time.sleep(0.5)
print("RESULT: the mantrip went %.0f m; the player was at most %.2f m from its middle; %d samples off it" % (moved, worst, off))
setv("WinterWalk.MineDriver.ForceOpen", "false")
