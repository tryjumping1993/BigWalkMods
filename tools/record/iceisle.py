"""Views of the ice island (a walk hosted, the companion up).  python iceisle.py <name> [hour]"""
import sys, time
from client import g
from santa import shoot, sheet
V = {"all": ((-70, 95, -190), (0, 0, 5), 62), "stand": ((2, 2.2, -50), (-4, 4, 0), 70), "garden": ((-30, 2.2, 12), (-8, 3, 40), 70), "south": ((-30, 4, -88), (4, 2.5, -112), 62), "west": ((-84, 3, -40), (-108, 2.5, -32), 62), "flake": ((60, 2.5, 62), (84, 4, 82), 60),
     "east": ((62, 3, -50), (110, 2, -28), 70), "arch": ((-6, 1.8, 18), (-6, 3, 60), 60), "north": ((-44, 3, 50), (-70, 2, 110), 70), "walk": ((30, 1.7, 22), (60, 2, 78), 70), "rim": ((100, 2, 30), (70, 1, 90), 70), "top": ((0, 190, -1), (0, 0, 0), 75)}
if __name__ == "__main__":
    name = sys.argv[1]; hour = sys.argv[2] if len(sys.argv) > 2 else "13"; g("active?name=GameOverlay&on=0"); W = lambda p: (-600 + p[0], 600 + p[1], -880 + p[2])
    for k, (e, t, f) in V.items(): g("time?hour=" + hour); shoot("%s-%s" % (name, k), W(e), W(t), f)
    sheet(["%s-%s" % (name, k) for k in V], "Z:/Temp/claude/BigWalkMods/sleigh/%s.jpg" % name, 3, 800, 450)
