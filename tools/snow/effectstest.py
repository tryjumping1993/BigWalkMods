"""The snow plan's stage 4, tried from the running game (bwm.ps1 play), shot from the player's own camera into
shots/fx-*.png:
  shed   firs in the grove shed their snow (SnowEffects.TestRelease), shot in slow motion (Time.timeScale 0.25)
  drift  spindrift in a forced gale (SnowEffects.ForceGust)
  cover  the shore as authored, after a long thaw (forced sun at sixty times the weather's pace) and after a storm
The snowpack of the test save is changed by 'cover' (that is what the host saves); run 'reset' to put the authored
winter back (the host saves it at its next checkpoint).

  python tools/snow/effectstest.py [shed] [drift] [cover]
"""
import math, os, re, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "record"))
from rec import g, setv, getv

parts = [a for a in sys.argv[1:]] or ["shed", "drift", "cover"]


def stand(x, z, yaw):
    g("teleport?x=%.2f&y=80&z=%.2f&yaw=%d" % (x, z, yaw)); time.sleep(1)
    m = re.search(r"ground: (-?\d+(?:\.\d+)?)", g("ground?x=%.2f&z=%.2f" % (x, z)))
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (x, (float(m.group(1)) if m else 20.0) + 1.5, z, yaw)); time.sleep(3)
    g("press?action=jump&ms=200"); time.sleep(2.5)


def shot(name):
    print("   ", g("shot?file=fx-%s" % name).strip())


g("render?awake=1"); g("active?name=GameOverlay&on=0"); g("time?hour=13")
setv("WinterWalk.WeatherDriver.ForceBlizzard", 0); setv("WinterWalk.SnowClimate.ForceSun", 0)

DRESSING = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.dressing")


def next_fir(px, pz, fx, fz):
    """The fir SnowEffects.TestRelease takes first (its rule: the nearest of 3 m or more within 35 m, in front)"""
    def model(i):
        if i < 20: return 4.5 + i // 2, 0.3
        if i < 30: return 7 + (i - 20) // 2 * 2.5, 0.19
        if i < 38: return 0, 0
        return 9 + (i - 38) // 2 * 2.5, 0.22
    best = None
    for line in open(DRESSING):
        if not line.startswith("fir:"): continue
        f = line.split("	"); h, r = model(int(f[0][4:]))
        if r == 0: continue
        x, y, z, s = float(f[1]), float(f[2]), float(f[3]), float(f[7])
        dx, dz = x - px, z - pz; d = math.hypot(dx, dz)
        if d > 35 or d < 3 or h * s < 3 or (dx * fx + dz * fz) / d < 0.35: continue
        if best is None or d < best[0]: best = (d, x, y, z, h * s)
    return best


if "shed" in parts:
    setv("WinterWalk.SnowClimate.ForceSun", 0); setv("WinterWalk.SnowEffects.ForceGust", 0)      # (no releases of their own meanwhile)
    stand(-900, -1560, 0)
    st = g("status")
    px, py, pz = [float(v) for v in re.search(r"player: (-?[\d.]+), (-?[\d.]+), (-?[\d.]+)", st).groups()]
    fx, fy_, fz = [float(v) for v in re.search(r"facing (-?[\d.]+), (-?[\d.]+), (-?[\d.]+)", st).groups()]
    d, x, y, z, h = next_fir(px, pz, fx, fz)
    ux, uz = (px - x) / d, (pz - z) / d
    cam = "cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f" % (x + ux * (h * 0.9 + 3), y + h * 0.45, z + uz * (h * 0.9 + 3), x, y + h * 0.5, z)
    print("framing the fir at %.2f, %.2f, %.2f (%.1f m tall, %.1f m off)" % (x, y, z, h, d))
    def frame(n): g("shot?file=fx-shed-%s&%s" % (n, cam))
    frame("00")
    setv("UnityEngine.Time.timeScale", 0.2)
    setv("WinterWalk.SnowEffects.TestRelease", 1)
    for i in range(1, 13): frame("%02d" % i)
    setv("UnityEngine.Time.timeScale", 1)
    time.sleep(4); frame("13")
    print("released:", getv("WinterWalk.SnowEffects.Last"))
    print("effects:", getv("WinterWalk.SnowEffects.State")[:300])
    # snowfall loads it again: a storm at twenty times the pace
    setv("WinterWalk.SnowClimate.Rate", 20); setv("WinterWalk.WeatherDriver.ForceBlizzard", 1); time.sleep(20)
    setv("WinterWalk.WeatherDriver.ForceBlizzard", 0); setv("WinterWalk.SnowClimate.Rate", 1); time.sleep(5)
    g("time?hour=13"); frame("14-recharged")
    print("effects:", getv("WinterWalk.SnowEffects.State")[:300])
    setv("WinterWalk.SnowEffects.ForceGust", -1)

if "drift" in parts:
    stand(-1474, -1438, 70)      # the lift's top stand: open snow up high
    setv("WinterWalk.SnowEffects.ForceGust", 0)
    time.sleep(2); shot("drift-0-calm")
    setv("WinterWalk.SnowEffects.ForceGust", 1)
    time.sleep(4); shot("drift-1-gale")
    print("effects:", getv("WinterWalk.SnowEffects.State")[:300])
    setv("WinterWalk.SnowEffects.ForceGust", -1)

if "cover" in parts:
    # the open, sunny flat by the plaza (band: height 6-15 m, open, sunny): the authored winter, a long thaw, then a storm
    setv("WinterWalk.SnowClimate.TestReset", "true"); time.sleep(2)
    stand(-752, -900, 20)
    setv("WinterWalk.SnowTrails.ProbeX", -746); setv("WinterWalk.SnowTrails.ProbeZ", -888)
    g("time?hour=13")
    print("authored:", getv("WinterWalk.SnowTrails.ProbeHere")[:240])
    shot("cover-0-authored")
    setv("WinterWalk.SnowClimate.Rate", 60); setv("WinterWalk.SnowClimate.ForceSun", 1)
    time.sleep(15)
    g("time?hour=13")
    print("thawing:", getv("WinterWalk.SnowTrails.ProbeHere")[:240])
    time.sleep(3); shot("cover-1-thawed")
    setv("WinterWalk.SnowClimate.ForceSun", 0); setv("WinterWalk.WeatherDriver.ForceBlizzard", 1)
    time.sleep(25)
    setv("WinterWalk.WeatherDriver.ForceBlizzard", 0); setv("WinterWalk.SnowClimate.Rate", 1)
    time.sleep(6); g("time?hour=13")
    print("stormed:", getv("WinterWalk.SnowTrails.ProbeHere")[:240])
    shot("cover-2-after-storm")

if "reset" in parts:
    setv("WinterWalk.SnowClimate.Rate", 1); setv("WinterWalk.SnowClimate.TestReset", "true")

setv("WinterWalk.WeatherDriver.ForceBlizzard", -1); setv("WinterWalk.SnowClimate.ForceSun", -1)
