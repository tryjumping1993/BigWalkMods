"""Tests the Dino Fight Club in the mine's hall from the running game (bwm.ps1 play): stands the test player on the pad
of the dinosaur that will win the coming minute (FightClub.Winner, ported below), moves the clock to 30 s into the minute
(FightClub.Shift), shoots the fight from the hall's middle side, and reports whether a trophy reached the pad.

  python tools/record/fightclub.py [lose]        (lose: stand on the loser's pad instead: no trophy should come)

Shots: shots/fight-<phase>.png.
"""
import math, os, re, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rec import g, setv, getv

lose = "lose" in sys.argv


def winner(minute):
    m = (1 << 64) - 1
    h = (minute * 0x9E3779B97F4A7C15) & m
    h ^= h >> 29
    h = (h * 0xBF58476D1CE4E5B9) & m
    h ^= h >> 32
    return h & 1


def where(name):
    for row in g("find?name=" + name.replace(" ", "%20") + "&max=20").splitlines():
        if " | " in row and row.split(" | ")[0].endswith("/" + name):
            return [float(v) for v in row.split(" | ")[1].split(",")]
    raise SystemExit("not found: " + name)


def num(path):
    return float(getv(path).split("=")[-1].strip())


def clock():
    return float(re.search(r"-?[0-9.]+", getv("Mirror.NetworkTime.time")).group(0))


club = where("Fight Club")
pads = [where("Bet Pad Red"), where("Bet Pad Blue")]
setv("WinterWalk.FightClub.Shift", 0)
t = clock()
shift = (30.0 - (t % 60.0)) % 60.0
minute = math.floor((t + shift) / 60.0)
w = winner(minute)
side = 1 - w if lose else w
pad = pads[side]
print("minute %d: %s will win; standing on the %s pad" % (minute, ["Red Horn", "Blue Plates"][w], ["red", "blue"][side]))
g("teleport?x=%.2f&y=%.2f&z=%.2f" % (pad[0], pad[1] + 1.0, pad[2])); time.sleep(3)
g("press?action=jump&ms=200"); time.sleep(1.5)
g("render?awake=1")
setv("WinterWalk.FightClub.Shift", shift + (clock() - t))      # (the clock moved on while the player was set down)
# a camera on the hall's middle side of the ring, looking at it
mid = [(pads[0][0] + pads[1][0]) / 2, club[1], (pads[0][2] + pads[1][2]) / 2]
inward = [mid[0] - club[0], mid[2] - club[2]]
n = math.hypot(*inward) or 1.0
cam = (club[0] + inward[0] / n * 9.0, club[1] + 4.2, club[2] + inward[1] / n * 9.0)
for phase in (34, 42.6, 46.2, 49.6, 50.8, 54):
    while True:
        p = (clock() + num("WinterWalk.FightClub.Shift")) % 60.0
        if p >= phase: break
        time.sleep(0.1)
    g("shot?file=fight-%d&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=70" % (int(phase * 10), cam[0], cam[1], cam[2], club[0], club[1] + 1.4, club[2]))
    print("  %.1f s: %s" % (p, getv("WinterWalk.FightClub.State")))
time.sleep(1.0)
print("last:", getv("WinterWalk.FightClub.Last"))
print("trophies:", getv("WinterWalk.FightClub.Trophies"), "(expected", "none on a pad)" if lose else "one on the %s pad)" % ["red", "blue"][side])
setv("WinterWalk.FightClub.Shift", 0)
