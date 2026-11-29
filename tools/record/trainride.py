"""Rides a train of the Winter Isle's railway standing in a coach, from the running game (bwm.ps1 play): opens the
railway (TrainDriver.ForceOpen), waits for the train to stand at a station, sets the test player down in its first coach,
stands them up, sends the train off (TrainDriver.TestThrottle, as its throttle lever does) and samples where the player is
against the coach until it stops at the next station.

  python tools/record/trainride.py [train] [seconds]       (train: its number, default 0; seconds to sample, 90)
"""
import math, os, re, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rec import g, setv, getv

train = int(sys.argv[1]) if len(sys.argv) > 1 else 0
seconds = float(sys.argv[2]) if len(sys.argv) > 2 else 90.0
car = "Train %d Car 1" % train


def where():
    for row in g("find?name=" + car.replace(" ", "%20") + "&max=5").splitlines():
        if " | " in row and row.split(" | ")[0].endswith("/" + car):
            return [float(v) for v in row.split(" | ")[1].split(",")]
    raise SystemExit("no " + car)


def me():
    return [float(v) for v in re.findall(r"-?\d+\.\d+", g("player").splitlines()[0])[:3]]


setv("WinterWalk.TrainDriver.ForceOpen", "true")
g("render?awake=1")
last = None
for i in range(240):
    p = where()
    if last and math.dist(p, last) < 0.02 and p[1] > -5: break
    last = p; time.sleep(0.5)
print("%s stands at %.1f, %.1f, %.1f; %s" % (car, p[0], p[1], p[2], getv("WinterWalk.TrainDriver.State")[:120]))
g("teleport?x=%.2f&y=%.2f&z=%.2f" % (p[0], p[1] + 1.6, p[2])); time.sleep(1.0)
g("press?action=jump&ms=200"); time.sleep(1.5)
setv("WinterWalk.TrainDriver.TestThrottle", train)
t0 = time.time(); start = where(); worst = 0.0; moved = 0.0; off = 0
while time.time() - t0 < seconds:
    q = where(); m = me()
    d = math.hypot(m[0] - q[0], m[2] - q[2]); worst = max(worst, d)
    moved = max(moved, math.hypot(q[0] - start[0], q[2] - start[2]))
    if d > 5.0: off += 1
    if int(time.time() - t0) % 6 == 0:
        print("%5.1f s  train moved %6.1f m  player %4.2f m from the coach's middle, %5.2f m over its rails  %s" % (time.time() - t0, moved, d, m[1] - q[1], getv("WinterWalk.Riders.State").replace("String = ", "")[:40]))
    time.sleep(0.8)
print("RESULT: the train went %.0f m; the player was at most %.2f m from the coach's middle; %d samples off it" % (moved, worst, off))
setv("WinterWalk.TrainDriver.ForceOpen", "false")
