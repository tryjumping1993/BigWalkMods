"""The baby T-rex photographed (a walk hosted, the companion up).  python rex.py sleep|wake|follow|pet|isle <name> [hour]"""
import sys, time, re, math
from client import g, setv, getv, standing
from santa import shoot, sheet
MX, MZ, DX, DZ = -600, -880, -72, 78; L = math.hypot(DX, DZ); OX, OZ = DX / L, DZ / L; AX, AZ = -OZ, OX
def rex():
    m = re.search(r"at (-?[\d.]+), (-?[\d.]+) on (-?[\d.]+) heading (-?[\d.]+)", getv("WinterWalk.IcePuzzles.RexPlace")); return [float(x) for x in m.groups()]
def den(out, aside, y): return (MX + DX + OX * out + AX * aside, 600 + y, MZ + DZ + OZ * out + AZ * aside)
def about(dist, deg, y, aim=.6):      # round the T-rex: degrees from its nose, clockwise
    x, z, up, h = rex(); up += 600; a = math.radians(h + deg); return (MX + x + math.sin(a) * dist, up + y, MZ + z + math.cos(a) * dist), (MX + x, up + aim, MZ + z)
if __name__ == "__main__":
    what, name = sys.argv[1:3]; hour = sys.argv[3] if len(sys.argv) > 3 else "13"; g("time?hour=" + hour); g("active?name=GameOverlay&on=0"); out = "Z:/Temp/claude/BigWalkMods/sleigh/%s.jpg" % name; n = []
    def s(k, e, t, fov=50): g("time?hour=" + hour); shoot("%s-%s" % (name, k), e, t, fov); n.append("%s-%s" % (name, k))
    if what == "sleep":
        s("in", den(1.6, .9, 1.5), den(-.75, 0, .35)); s("near", den(.35, -1.2, .95), den(-.75, 0, .3), 45); s("top", den(-.2, .3, 2.05), den(-.75, 0, .2), 60); s("door", den(12, 1.5, 1.5), den(0, 0, 1), 50)
    else:
        for k, d, deg, y in (("front", 2.4, 25, 1.0), ("side", 2.6, 90, .9), ("back", 2.6, 200, 1.3), ("face", 1.25, 32, .95)): e, t = about(d, deg, y, .62 if k != "face" else .95); s(k, e, t, 45)
    sheet(n, out); print(getv("WinterWalk.IcePuzzles.RexPlace"), getv("WinterWalk.IcePuzzles.State")[-120:])
