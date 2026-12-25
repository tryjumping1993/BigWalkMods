"""Getting out of the gondola (winterwalk/LiftDismount.cs), alone, with the game in a walk on the test save.
python tools/record/gondolatest.py [before] [bottom] [line]
  before: with LiftDismount off, what the game itself does with a rider who stands up in the station
  bottom: seated in a cabin in the bottom station, jump: on the deck beside it, and able to walk
  line:   stands up out on the line (stays aboard, on the floor), then jumps in the top station"""
import math, re, sys, time
from client import g, getv, setv, standing

BOTTOM, TOP = (-751.4, -824.5), (-1789.9, -1483.6)
L = "WinterWalk.LiftDismount."

def triple(text):
    m = re.search(r"\(\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)\s*\)", text)
    return tuple(map(float, m.groups())) if m else None

def cabins():
    """Every cabin's place, from one look (a find goes through the whole world: 16 of them took seconds)."""
    out = {}
    for line in g("find?name=Gondola%20Cabin%20&max=60").splitlines():
        m = re.search(r"Gondola Cabin (\d+)\s*\|\s*(-?[\d.]+), (-?[\d.]+), (-?[\d.]+)", line)
        if m: out.setdefault(int(m.group(1)), tuple(map(float, m.groups()[1:])))
    return out
def cabin(k): return cabins()[k]
def me(): return triple(g("player"))
def far(p, at): return math.hypot(p[0] - at[0], p[2] - at[1])
def say(what): print("%-26s me %s | %s | %s" % (what, me(), getv(L + "State"), getv(L + "Last")), flush=True)
def jump(): g("press?action=jump&ms=200"); time.sleep(1.2)

def board(near_top=False):
    """Sits the test player in a cabin in the bottom station, or in one on its way up some 250 m short of the top; its number."""
    last = {}
    for _ in range(25):
        now = cabins()
        for k, p in now.items():
            if near_top: good = 150 < far(p, TOP) < 330 and k in last and far(p, TOP) < far(last[k], TOP) - 1
            else: good = far(p, BOTTOM) < 5
            if not good: continue
            g("teleport?x=%.2f&y=%.2f&z=%.2f" % (p[0] + 1.6, p[1] - 4.3 if not near_top else p[1] - 2.4, p[2]))
            if not near_top: time.sleep(1.5); standing()
            print(g("sit?path=WinterIsle/Gondola%%20Cabins/Gondola%%20Cabin%%20%d/Seat%%20Left" % k)); time.sleep(1.5)
            if "seated in" in getv(L + "State") or getv(L + "Off").endswith("True"): return k
        last = now; time.sleep(0.5)
    raise RuntimeError("never seated")

def walks():
    a = me(); g("press?action=moveY&value=1&ms=700"); time.sleep(1); b = me()
    print("   walked %.1f m; %s" % (math.dist(a, b), g("player").splitlines()[1]))

if __name__ == "__main__":
    want = sys.argv[1:] or ["before", "bottom", "line"]
    setv("WinterWalk.GondolaDriver.ForceOpen", "true"); time.sleep(2)
    if "before" in want:
        setv(L + "Off", "true"); k = board(); print("== without the fix, cabin", k)
        jump(); say("stood up"); walks(); jump(); say("jumped again"); time.sleep(4); print("   cabin", cabin(k), "me", me()); setv(L + "Off", "false")
        g("teleport?x=-720&y=12&z=-800"); time.sleep(3)
    if "bottom" in want:
        k = board(); print("== bottom station, cabin", k); say("seated"); jump(); say("jumped"); time.sleep(2); say("2 s on"); walks()
    if "line" in want:
        k = board(near_top=True); print("== out on the line, cabin", k)
        say("seated"); jump(); say("stood up on the line")
        for _ in range(90):
            time.sleep(0.5)
            c, p = cabin(k), me(); under = c[1] - p[1]      # (3.48 less 0.75 = 2.73: standing on the cabin's floor)
            if _ % 4 == 0: print("   %.0f m from the top, %.2f m under the grip, %.2f m aside | %s" % (far(c, TOP), under, math.hypot(c[0] - p[0], c[2] - p[2]), getv("WinterWalk.Riders.State")))
            if far(c, TOP) < 5: break
        print("   at the top: cabin", c, "me", p, "apart %.2f" % math.dist(c, p)); say("aboard still"); jump(); say("jumped at the top"); walks()
