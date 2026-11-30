"""The snow plan's stage 2, tried from the running game (bwm.ps1 play): a walked track and the test pattern, then a storm
at twenty times the weather's pace (the tracks should fill in), then sun at the same pace (the snow should melt and the
tracks show again), then a fresh walk across the old track in the new powder. Probes the track and the snowpack at the
walked line's middle after each step (WinterWalk.SnowTrails.ProbeHere) and shoots it (shots/snowtest-<step>.png).

  python tools/snow/snowtest.py [x z] [--rate 20]
"""
import math, os, re, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "record"))
from rec import g, setv, getv

rate = float(sys.argv[sys.argv.index("--rate") + 1]) if "--rate" in sys.argv else 20.0
nums = [a for a in sys.argv[1:] if re.match(r"^-?\d+(\.\d+)?$", a) and sys.argv[sys.argv.index(a) - 1] != "--rate"]
x, z = (float(nums[0]), float(nums[1])) if len(nums) >= 2 else (-760.0, -860.0)      # open lowland beside the plaza


def probe(label):
    setv("WinterWalk.SnowTrails.ProbeX", PX); setv("WinterWalk.SnowTrails.ProbeZ", PZ)
    print("%-14s %s" % (label, getv("WinterWalk.SnowTrails.ProbeHere").replace("String = ", "")[:300]))


def shot(label):
    g("time?hour=13")
    print("   ", g("shot?file=snowtest-%s&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f" % (label, PX - 4, Y + 1.6, PZ - 4, PX, Y - 0.3, PZ)).strip())


def pos():
    return [float(v) for v in re.findall(r"-?\d+\.\d+", g("player").splitlines()[0])[:3]]


def walk(seconds, at=(0.5,)):
    """Walks forward; returns where the player was at those fractions of the walk (on the track, whatever way they went)
    and the distance."""
    a = pos(); seen = []; done = 0.0
    g("press?action=moveY&value=1&ms=%d" % int(seconds * 1000))
    for f in at:
        time.sleep(seconds * (f - done)); done = f; seen.append(pos())
    time.sleep(seconds * (1 - done) + 0.5)
    b = pos()
    return (seen[0] if len(seen) == 1 else seen), math.hypot(b[0] - a[0], b[2] - a[2])


g("render?awake=1"); g("active?name=GameOverlay&on=0"); g("time?hour=13")
setv("WinterWalk.WeatherDriver.ForceBlizzard", 0); setv("WinterWalk.SnowClimate.ForceSun", 0)
# the island's height here: the companion's ground answers in whole metres, so stand the player up and read their own height
g("teleport?x=%.2f&y=60&z=%.2f&yaw=0" % (x, z)); time.sleep(1)
m = re.search(r"ground: (-?\d+(?:\.\d+)?)", g("ground?x=%.2f&z=%.2f" % (x, z)))
g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=0" % (x, (float(m.group(1)) if m else 20.0) + 1.5, z)); time.sleep(3.5)
g("press?action=jump&ms=200"); time.sleep(2)
mid, dist = walk(6)
PX, PZ, Y = mid[0], mid[2], mid[1] - 0.75
print("walked %.1f m; the track's middle at %.1f, %.1f, ground %.2f" % (dist, PX, PZ, Y))
print("tracks:", getv("WinterWalk.SnowTrails.State")[:300])
probe("walked")
shot("1-walked")
setv("WinterWalk.SnowTrails.TestPattern", "true"); time.sleep(1)

# a storm at 'rate' times the pace: half a minute is ten minutes of weather at 20
setv("WinterWalk.SnowClimate.Rate", rate); setv("WinterWalk.WeatherDriver.ForceBlizzard", 1)
for i in range(3):
    time.sleep(10); probe("storm +%d s" % ((i + 1) * 10))
shot("2-after-storm")
# then sun: the fresh snow melts and the track shows again
setv("WinterWalk.WeatherDriver.ForceBlizzard", 0); setv("WinterWalk.SnowClimate.ForceSun", 1)
for i in range(4):
    time.sleep(15); probe("sun +%d s" % ((i + 1) * 15))
shot("3-after-sun")
# a fresh storm, then a walk back across the old track in the new powder
setv("WinterWalk.SnowClimate.ForceSun", 0); setv("WinterWalk.WeatherDriver.ForceBlizzard", 1); time.sleep(20)
setv("WinterWalk.WeatherDriver.ForceBlizzard", 0); setv("WinterWalk.SnowClimate.Rate", 1)
probe("new powder")
g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=90" % (PX - 5, Y + 1.5, PZ)); time.sleep(3.5); g("press?action=jump&ms=200"); time.sleep(2)
(early, late), dist2 = walk(7, at=(0.25, 0.85))
print("walked again %.1f m, through %.1f, %.1f and %.1f, %.1f" % (dist2, early[0], early[2], late[0], late[2]))
probe("at the crossing")
for label, q in (("new groove", early), ("new groove 2", late)):
    PX, PZ = q[0], q[2]
    probe(label)
shot("4-new-groove")
print("tracks:", getv("WinterWalk.SnowTrails.State")[:300])
setv("WinterWalk.WeatherDriver.ForceBlizzard", -1); setv("WinterWalk.SnowClimate.ForceSun", -1)
