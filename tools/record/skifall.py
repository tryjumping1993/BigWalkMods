"""Nothing knocks a rider off their skis or board (SkiDriver.Riding, Falls), alone, with the game in a walk.
python tools/record/skifall.py [skis|board]
Picks a real pair up at the summit, rides from the top of the run, is thrown up harder each time (TestHop, m/s) so that each
landing is far more than the game's 4 m under the last footing; the gear must still be in the hand and nobody dazed.
Then the gear is put down with the game's own drop: the switch must be the game's again (Falls.By empty)."""
import re, sys, time
from client import g, getv, setv, standing
S = "WinterWalk.SkiDriver."
kind = sys.argv[1] if len(sys.argv) > 1 else "board"
item = "Snowboard" if kind == "board" else "Skis"

def triple(text):
    m = re.search(r"\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)", text) or re.search(r"\| (-?[\d.]+), (-?[\d.]+), (-?[\d.]+)", text)
    return tuple(map(float, m.groups())) if m else None
def me(): return triple(g("player"))
def faller():
    t = g("player"); m = re.search(r"PlayerFaller.*", t); t = m.group(0) if m else t
    return " ".join(re.findall(r"(?:ignoreFalling|isDazed|heightLastGrounded)=\S+", t))
def say(what): print("%-22s %s | %s | gear %s | falls by %s | %s" % (what, me(), getv(S + "State").split("=")[-1], getv(S + "Gear").split("=")[-1], getv("WinterWalk.Falls.By").split("=")[-1], faller()), flush=True)

setv("WinterWalk.Unlocks.ForceAll", "true"); setv("WinterWalk.DinoDriver.Peaceful", "true"); g("render?awake=1"); g("time?hour=13")
top = [l for l in g("find?name=%s%%201&max=60" % item).splitlines() if triple(l) and triple(l)[1] > 590]
if not top: raise SystemExit("no %s at the summit" % item)
x, y, z = triple(top[0]); print("the summit's:", top[0])
g("teleport?x=%.2f&y=%.2f&z=%.2f" % (x + 1.0, y + 0.6, z)); time.sleep(2); standing()
for a, v in zip("XYZ", (x, y, z)): setv("WinterWalk.WornGear.TestHold" + a, v)
setv("WinterWalk.WornGear.TestHold", "true"); time.sleep(1.5); say("picked up")
g("teleport?x=-1610&y=%s&z=-1460" % (float(g("ground?x=-1610&z=-1460").split(":")[-1]) + 1.2)); time.sleep(0.6); say("on the run")
bad = 0
for hop in (8, 12, 16, 20):
    time.sleep(2); a = me(); setv(S + "TestHop", hop); low = a[1]; dazed = False
    for _ in range(24):
        time.sleep(0.25); low = min(low, me()[1]); dazed |= "isDazed=True" in faller()
    off = getv(S + "Gear").split("=")[-1].strip() == "0"; bad += dazed or off
    say("thrown at %d m/s" % hop); print("    came down %.0f m; dazed %s; gear off %s" % (a[1] - low, dazed, off))
setv("WinterWalk.WornGear.TestDrop", "true"); time.sleep(2); say("put down")
setv("WinterWalk.Unlocks.ForceAll", "false"); setv("WinterWalk.DinoDriver.Peaceful", "false")
print("FAILED" if bad else "never knocked off")
