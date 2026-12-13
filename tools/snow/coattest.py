"""Snow on the players and the players' bodies in the snow (Winter Walk's SnowCoat, 2026-12-13), tried from the running
game (bwm.ps1 play). This PC's own player is drawn whole for the shots (SnowCoat.TestSelf), as others see it.

  python tools/snow/coattest.py [look] [storm] [shake] [sit] [brush] [indoors] [feet] [--at x z]

  look     every patch held at a load (TestTop/Side/Low), shots from four sides
  storm    a forced blizzard: the snow builds on the player standing still (shots at 0, 40, 80 s), then a walk and a sprint
  shake    a jump with a coat on: what comes off (a shot as it falls)
  sit      sit down in the snow, get up, step away: the hollow (a shot from above), the seat's snow
  brush    brush past a fir (TreeSnow.TestBrush): its snow on the player
  indoors  into a cabin with a coat on: it melts
  feet     fresh powder (a storm at speed), a walk through it: the feet caked
Shots go to shots/coat-*.png; numbers to the console.
"""
import math, os, re, struct, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "record"))
from client import g, setv, getv

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
d = open(os.path.join(REPO, "unity", "Land", "WinterIsle.land"), "rb").read()
X0, Z0, CELL, NX, NZ = struct.unpack_from("<fffii", d, 0)
ROW = NX + 1
H = struct.unpack_from("<%df" % (ROW * (NZ + 1)), d, 20)
C = "WinterWalk.SnowCoat."


def ground(x, z):
    fi, fj = (x - X0) / CELL, (z - Z0) / CELL
    i, j = int(fi), int(fj); u, v = fi - i, fj - j
    return (H[j*ROW+i]*(1-u)+H[j*ROW+i+1]*u)*(1-v)+(H[(j+1)*ROW+i]*(1-u)+H[(j+1)*ROW+i+1]*u)*v


def arg(name, n=1, default=None):
    if name not in sys.argv: return default
    i = sys.argv.index(name); v = sys.argv[i + 1:i + 1 + n]
    return v[0] if n == 1 else v


def stand(x, z, yaw=0):
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (x, ground(x, z) + 1.6, z, yaw)); time.sleep(4)
    for _ in range(3):
        g("press?action=jump&ms=200"); time.sleep(2)
        if "isSittingLocal=True" not in g("player"): break


def where():
    m = re.search(r"position \(([-\d.]+), ([-\d.]+), ([-\d.]+)\)", g("player"))
    return (float(m.group(1)), float(m.group(2)), float(m.group(3))) if m else (0.0, 0.0, 0.0)


def me():
    s = getv(C + "State")
    m = re.search(r"this player: (.*)$", s)
    return m.group(1) if m else s


def shoot(name, dist=2.6, height=1.25, around=0.0, look=0.95):
    x, y, z = where()
    a = math.radians(around)
    cx, cz = x + dist * math.sin(a), z + dist * math.cos(a)
    print(name, g("shot?file=coat-%s&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=50" % (name, cx, y - 0.75 + height, cz, x, y - 0.75 + look, z)).strip())


def hold(top=-1, side=-1, low=-1):
    setv(C + "TestTop", top); setv(C + "TestSide", side); setv(C + "TestLow", low)


parts = [a for a in sys.argv[1:] if a in ("look", "storm", "shake", "sit", "brush", "indoors", "feet")] or ["look"]
at = arg("--at", 2)
px, pz = (float(at[0]), float(at[1])) if at else (-575.0, -890.0)
g("render?quality=4"); g("render?awake=1"); g("active?name=GameOverlay&on=0"); g("time?hour=12")
setv("WinterWalk.WeatherDriver.ForceBlizzard", -1); setv("WinterWalk.SnowClimate.ForceSun", -1)
setv(C + "TestSelf", "true")
hold()

if "look" in parts:
    stand(px, pz, 0); g("time?hour=12")
    hold(0.85, 0.6, 0.7); time.sleep(1.5)
    print("held:", me())
    for k, around in enumerate((0, 90, 180, 270)):
        g("time?hour=12"); shoot("look-%d" % k, around=around)
    shoot("look-top", dist=1.6, height=2.6, around=30)
    hold(0.3); time.sleep(1); shoot("look-light")
    hold()

if "storm" in parts:
    stand(px + 6, pz, 0)
    hold(0, 0, 0); time.sleep(0.5); hold()
    setv("WinterWalk.WeatherDriver.ForceBlizzard", 1)
    t0 = time.time()
    for k, at_s in enumerate((0, 40, 80)):
        while time.time() - t0 < at_s: time.sleep(1)
        g("time?hour=12"); print("%3d s standing:" % at_s, me()); shoot("storm-%d" % k, around=210)
    g("press?action=moveY&ms=6000"); print("after a 6 s walk:", me())
    g("press?action=sprint,moveY&ms=5000"); print("after a 5 s sprint:", me())
    setv("WinterWalk.WeatherDriver.ForceBlizzard", -1)

if "shake" in parts:
    stand(px + 12, pz, 0); g("time?hour=12")
    hold(0.9, 0.5, 0.3); time.sleep(1); hold()
    print("before:", me())
    g("press?action=jump&ms=150"); time.sleep(0.25)
    shoot("shake-0", around=200)
    time.sleep(2); print("after a jump:", me())
    print("spray:", getv("WinterWalk.SnowSpray.State"))

if "sit" in parts:
    sx, sz = px + 18, pz
    stand(sx, sz, 0); g("time?hour=12")
    print("before:", getv(C + "State"))
    g("press?action=sit&ms=200"); time.sleep(3)
    print("sitting:", me())
    shoot("sit-0", around=150)
    for _ in range(3):
        g("press?action=jump&ms=200"); time.sleep(1.5)
        if "isSittingLocal=False" in g("player"): break
    g("press?action=moveY&ms=1500"); time.sleep(1)
    print("stood up and stepped on:", me())
    x, y, z = where()
    print(g("shot?file=coat-sit-hollow&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=45" % (sx + 1.6, ground(sx, sz) + 1.9, sz - 0.5, sx, ground(sx, sz), sz)).strip())
    print("coat:", getv(C + "State"))
    print("prints:", getv("WinterWalk.SnowSteps.State"))

if "brush" in parts:
    bx, bz = (-900.0, -1512.0) if not at else (px, pz)
    stand(bx, bz, 0); g("time?hour=12")
    print("before:", me())
    setv("WinterWalk.TreeSnow.TestBrush", 1); time.sleep(2)
    print("brush:", getv("WinterWalk.TreeSnow.LastBrush"))
    print("after:", me(), "|", getv(C + "Last"))
    shoot("brush-0", around=160)

if "indoors" in parts:
    # the lodge (its floor 68.5 m): find?name=Room Light Cabin lists the lamps inside
    hold(0.9, 0.5, 0.4); time.sleep(1); hold()
    g("teleport?x=-997&y=70.2&z=-1190&yaw=0"); time.sleep(3); g("press?action=jump&ms=200"); time.sleep(2)
    for k in range(4):
        print("%2d s indoors:" % (k * 15), me()); time.sleep(15)

if "feet" in parts:
    stand(px + 24, pz, 0)
    setv("WinterWalk.SnowClimate.Rate", 30); setv("WinterWalk.WeatherDriver.ForceBlizzard", 1)
    time.sleep(25)
    setv("WinterWalk.WeatherDriver.ForceBlizzard", -1); setv("WinterWalk.SnowClimate.Rate", 1)
    x, y, z = where()
    setv("WinterWalk.SnowTrails.ProbeX", x + 3); setv("WinterWalk.SnowTrails.ProbeZ", z)
    print("the snow ahead:", getv("WinterWalk.SnowTrails.ProbeHere"))
    hold(0, 0, 0); time.sleep(0.5); hold()
    g("press?action=moveY&ms=5000"); time.sleep(0.5)
    print("after a walk through it:", me())
    g("time?hour=12"); shoot("feet-0", dist=1.8, height=0.7, around=200, look=0.15)

setv(C + "TestSelf", "false"); hold()
print(getv(C + "State"))
