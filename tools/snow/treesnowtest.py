"""The snow in the firs' crowns and its falling (winterwalk/TreeSnow.cs), tried from the running game (bwm.ps1 play).
Stands the player south of an open-standing fir and shoots it (and its neighbours) from a fixed camera into
shots/tree-*.png:
  thaw   the authored winter, then a forced sun at Rate times the weather's pace: a shot every --every seconds
  storm  a forced blizzard after it, the crowns filling again
  drop   TreeSnow.TestDrop with the game slowed: a clump of snow leaving a bough, frame by frame
  reset  the authored winter back (the host saves it at its next checkpoint)
  video  twenty seconds of the fir thawing, filmed into videos/treesnow.mp4 (--frames 240)
  drips  meltwater under it, from close by
The snowpack of the test save is changed by 'thaw' and 'storm'.

  python tools/snow/treesnowtest.py [thaw] [storm] [drop] [drips] [video] [reset] [--at x z] [--rate 3] [--every 12]
"""
import math, os, re, struct, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "record"))
from rec import g, setv, getv, Scene

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
DRESSING = os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.dressing")
d = open(os.path.join(REPO, "unity", "Land", "WinterIsle.land"), "rb").read()
X0, Z0, CELL, NX, NZ = struct.unpack_from("<fffii", d, 0)
ROW = NX + 1
H = struct.unpack_from("<%df" % (ROW * (NZ + 1)), d, 20)


def ground(x, z):
    fi, fj = (x - X0) / CELL, (z - Z0) / CELL
    i, j = int(fi), int(fj); u, v = fi - i, fj - j
    return (H[j*ROW+i]*(1-u)+H[j*ROW+i+1]*u)*(1-v)+(H[(j+1)*ROW+i]*(1-u)+H[(j+1)*ROW+i+1]*u)*v


def arg(name, n=1, default=None):
    if name not in sys.argv: return default
    i = sys.argv.index(name)
    v = sys.argv[i + 1:i + 1 + n]
    return v[0] if n == 1 else v


def firs():
    for line in open(DRESSING):
        if not line.startswith("fir:"): continue
        f = line.split("\t"); m = int(f[0][4:])
        if 30 <= m < 38: continue                       # birches
        tall = 4.5 + m // 2 if m < 20 else 7 + (m - 20) // 2 * 2.5 if m < 30 else 9 + (m - 38) // 2 * 2.5
        yield float(f[1]), float(f[2]), float(f[3]), tall * float(f[7])


def pick(near_x, near_z):
    """A fir of 8 to 14 m near the point with a clear view from 11 m south of it (the sunny side)"""
    all_ = list(firs())
    best = None
    for x, y, z, h in all_:
        d0 = math.hypot(x - near_x, z - near_z)
        if d0 > 120 or not 8 <= h <= 14: continue
        cx, cz = x - 1.5, z - 12.0
        gy = ground(cx, cz)
        if not (gy > 1.5 and abs(gy - y) < 2.5): continue
        blocked = 0
        for ox, oy, oz, oh in all_:
            if (ox, oz) == (x, z) or abs(ox - x) > 15 or abs(oz - cz) > 15: continue
            # distance from the line camera -> tree
            t = max(0.0, min(1.0, ((ox - cx) * (x - cx) + (oz - cz) * (z - cz)) / ((x - cx) ** 2 + (z - cz) ** 2)))
            if t < 0.85 and math.hypot(ox - (cx + (x - cx) * t), oz - (cz + (z - cz) * t)) < 0.24 * oh + 0.8: blocked += 1
        score = blocked * 100 + d0
        if best is None or score < best[0]: best = (score, x, y, z, h, cx, gy, cz, blocked)
    return best


parts = [a for a in sys.argv[1:] if a in ("thaw", "storm", "drop", "close", "reset", "video", "drips")] or ["thaw"]
at = arg("--at", 2)
nx, nz = (float(at[0]), float(at[1])) if at else (-900.0, -1530.0)
rate = float(arg("--rate", default="3")); every = float(arg("--every", default="12"))
_, tx, ty, tz, h, cx, cy, cz, blocked = pick(nx, nz)
print("fir at %.1f, %.1f, %.1f, %.1f m tall; camera at %.1f, %.1f, %.1f (%d trunks in the way)" % (tx, ty, tz, h, cx, cy, cz, blocked))
camera = "cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f" % (cx, cy + 2.2, cz, tx, ty + h * 0.45, tz)


def shot(name):
    g("shot?file=tree-%s&%s" % (name, camera))


def state():
    print("    ", getv("WinterWalk.TreeSnow.State"))


g("render?awake=1"); g("active?name=GameOverlay&on=0"); g("render?quality=4")
g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=0" % (cx - 2.0, cy + 1.6, cz - 1.0)); time.sleep(4)
g("press?action=jump&ms=200"); time.sleep(2)
setv("WinterWalk.WeatherDriver.ForceBlizzard", 0); setv("WinterWalk.SnowClimate.ForceSun", 0)

if "reset" in parts or "thaw" in parts:
    setv("WinterWalk.SnowClimate.TestReset", "true"); time.sleep(4)
    g("time?hour=13"); time.sleep(3)
    shot("00-full"); state()

if "thaw" in parts:
    setv("WinterWalk.SnowClimate.Rate", rate); setv("WinterWalk.SnowClimate.ForceSun", 1)
    for k in range(1, 9):
        time.sleep(every)
        g("time?hour=13"); time.sleep(0.5)
        shot("%02d-thaw" % k); state()
    setv("WinterWalk.SnowClimate.Rate", 1)

if "storm" in parts:
    setv("WinterWalk.SnowClimate.ForceSun", 0); setv("WinterWalk.WeatherDriver.ForceBlizzard", 1); setv("WinterWalk.SnowClimate.Rate", rate)
    for k in range(1, 4):
        time.sleep(every * 1.5)
        g("time?hour=13"); time.sleep(0.5)
        shot("storm-%d" % k); state()
    setv("WinterWalk.SnowClimate.Rate", 1); setv("WinterWalk.WeatherDriver.ForceBlizzard", -1)

if "close" in parts:
    # from 6 m, the lower boughs and the ground under them, at the weather's own pace
    camera = "cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f" % (tx - 1.0, ground(tx - 1.0, tz - 6.5) + 1.7, tz - 6.5, tx, ty + 1.8, tz)
    setv("WinterWalk.SnowClimate.TestReset", "true"); time.sleep(4)
    setv("WinterWalk.SnowClimate.ForceSun", 1); setv("WinterWalk.SnowClimate.Rate", 6); time.sleep(15); setv("WinterWalk.SnowClimate.Rate", 1)
    g("time?hour=13"); time.sleep(3)
    for k in range(12):
        shot("close-%02d" % k)
    state()

if "video" in parts:
    # a film of the fir thawing, shot from 10 m at a quarter of the game's speed and played at 12 frames a second of it;
    # the weather runs at five times its pace, so a good deal comes down in its twenty seconds
    cam = (tx - 1.5, ground(tx - 1.5, tz - 10.0) + 2.4, tz - 10.0)
    aim = (tx, ty + h * 0.36, tz)
    setv("WinterWalk.SnowClimate.TestReset", "true"); time.sleep(4)
    setv("WinterWalk.SnowClimate.ForceSun", 1); setv("WinterWalk.SnowClimate.Rate", 6); time.sleep(9)
    g("time?hour=13"); time.sleep(1)
    try:
        setv("UnityEngine.Time.timeScale", 0.25); setv("WinterWalk.SnowClimate.Rate", 1.25)
        film = Scene("treesnow", 12)
        for k in range(int(arg("--frames", default="240"))):
            film.shot(cam, aim, 55)
        film.encode()
    finally:
        setv("UnityEngine.Time.timeScale", 1); setv("WinterWalk.SnowClimate.Rate", 1)
    state()

if "drips" in parts:
    cam = (tx - 0.8, ground(tx - 0.8, tz - 4.2) + 1.5, tz - 4.2)
    camera = "cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=50" % (cam[0], cam[1], cam[2], tx, ty + 1.9, tz)
    setv("WinterWalk.SnowClimate.TestReset", "true"); time.sleep(4)
    setv("WinterWalk.SnowClimate.ForceSun", 1); setv("WinterWalk.SnowClimate.Rate", 3); time.sleep(6)
    g("time?hour=13"); time.sleep(1)
    for k in range(4):
        shot("drips-%d" % k); time.sleep(0.4)
    setv("WinterWalk.SnowClimate.Rate", 1); state()

if "drop" in parts:
    setv("WinterWalk.SnowClimate.TestReset", "true"); setv("WinterWalk.SnowClimate.ForceSun", 0); time.sleep(5)
    camera = "cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f" % (tx - 1.0, ground(tx - 1.0, tz - 8.0) + 2.2, tz - 8.0, tx, ty + h * 0.3, tz)
    g("time?hour=13"); time.sleep(2)
    setv("UnityEngine.Time.timeScale", 0.2)
    try:
        setv("WinterWalk.TreeSnow.TestX", "%.2f" % tx); setv("WinterWalk.TreeSnow.TestZ", "%.2f" % tz)
        setv("WinterWalk.TreeSnow.TestDrop", 3)
        for k in range(14):
            shot("drop-%02d" % k)
        print("   ", getv("WinterWalk.TreeSnow.Last"))
    finally:
        setv("UnityEngine.Time.timeScale", 1)
    state()

setv("WinterWalk.SnowClimate.ForceSun", -1)
