"""The snow plan's stage 4, tried from the running game (bwm.ps1 play), shot from the player's own camera into
shots/fx-*.png:
  drift  spindrift in a forced gale (SnowEffects.ForceGust)
  cover  the shore as authored, after a long thaw (forced sun at sixty times the weather's pace) and after a storm
The snowpack of the test save is changed by 'cover' (that is what the host saves); run 'reset' to put the authored
winter back (the host saves it at its next checkpoint).

  python tools/snow/effectstest.py [drift] [cover] [reset]
(The firs' snow and its falling: tools/snow/treesnowtest.py.)
"""
import math, os, re, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "record"))
from rec import g, setv, getv

parts = [a for a in sys.argv[1:]] or ["drift", "cover"]


def stand(x, z, yaw):
    g("teleport?x=%.2f&y=80&z=%.2f&yaw=%d" % (x, z, yaw)); time.sleep(1)
    m = re.search(r"ground: (-?\d+(?:\.\d+)?)", g("ground?x=%.2f&z=%.2f" % (x, z)))
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (x, (float(m.group(1)) if m else 20.0) + 1.5, z, yaw)); time.sleep(3)
    g("press?action=jump&ms=200"); time.sleep(2.5)


def shot(name):
    print("   ", g("shot?file=fx-%s" % name).strip())


g("render?awake=1"); g("active?name=GameOverlay&on=0"); g("time?hour=13")
setv("WinterWalk.WeatherDriver.ForceBlizzard", 0); setv("WinterWalk.SnowClimate.ForceSun", 0)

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
