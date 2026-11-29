"""The snow plan's persistence gate (docs/winter-isle-snow-plan.md, stage 5), tried alone from the running game:

  python tools/snow/persisttest.py make            a crossing walk on the flat by the plaza and a ski line down from the
                                                   lift's top; the points along them noted in Z:/Temp/claude/BigWalkMods/persist.json
  python tools/snow/persisttest.py away            to the mainland (well over 100 m off the island), the packs reloaded
                                                   (game reload), and back
  python tools/snow/persisttest.py check <label>   every noted point probed again: its stored relief and the snowpack's net
                                                   at the pass must be what 'make' noted; shots/persist-<label>-*.png

Run make, check fresh, away, check reloaded; then game quit, bwm.ps1 play, check restarted.
"""
import json, math, os, re, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "record"))
from rec import g, setv, getv

NOTES = "Z:/Temp/claude/BigWalkMods/persist.json"
cmd = sys.argv[1] if len(sys.argv) > 1 else "check"
label = sys.argv[2] if len(sys.argv) > 2 else "check"


def pos():
    return [float(v) for v in re.findall(r"-?\d+\.\d+", g("player").splitlines()[0])[:3]]


def stand(x, z, yaw):
    g("teleport?x=%.2f&y=80&z=%.2f&yaw=%d" % (x, z, yaw)); time.sleep(1)
    m = re.search(r"ground: (-?\d+(?:\.\d+)?)", g("ground?x=%.2f&z=%.2f" % (x, z)))
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (x, (float(m.group(1)) if m else 20.0) + 1.5, z, yaw)); time.sleep(3)
    for _ in range(4):      # (a teleported player is seated until a jump stands them up, and the first one does not always take)
        g("press?action=jump&ms=200"); time.sleep(2.5)
        if "isSittingLocal=True" not in g("player"): break


def walk(seconds, at):
    seen, done = [], 0.0
    g("press?action=moveY&value=1&ms=%d" % int(seconds * 1000))
    for f in at:
        time.sleep(seconds * (f - done)); done = f; seen.append(pos())
    time.sleep(seconds * (1 - done) + 0.5)
    return seen


def probe(x, z):
    setv("WinterWalk.SnowTrails.ProbeX", x); setv("WinterWalk.SnowTrails.ProbeZ", z)
    s = getv("WinterWalk.SnowTrails.ProbeHere")
    m = re.search(r"relief (-?\d+) mm, net at the pass (-?\d+) mm", s)
    return (int(m.group(1)), int(m.group(2))) if m else None


g("render?awake=1"); g("active?name=GameOverlay&on=0")
if cmd == "make":
    points = []
    stand(-746, -894, 0)      # (the open flat the stage 2 test walks: at -760, -906 a rock stopped the walker)
    for p in walk(5, (0.3, 0.5, 0.7)): points.append(("walk north", p[0], p[2]))
    mid = points[1]
    stand(mid[1] - 4.5, points[0][2], 90)      # (across the first walk near its start: a fallen log lies by its middle)
    for p in walk(5, (0.3, 0.5, 0.7)): points.append(("walk east", p[0], p[2]))
    stand(-1474, -1438, 70)
    setv("WinterWalk.SkiDriver.OffPisteSeconds", 600); setv("WinterWalk.SkiDriver.Gear", 1); setv("WinterWalk.SkiDriver.Straight", "true")
    for p in walk(5, (0.4, 0.6, 0.8)): points.append(("ski", p[0], p[2]))
    setv("WinterWalk.SkiDriver.Gear", 0); setv("WinterWalk.SkiDriver.Straight", "false"); setv("WinterWalk.SkiDriver.OffPisteSeconds", 20)
    notes = []
    for name, x, z in points:
        r = probe(x, z)
        notes.append({"name": name, "x": x, "z": z, "relief": r[0] if r else None, "net0": r[1] if r else None})
        print("%-10s %8.2f %9.2f  %s" % (name, x, z, r))
    json.dump({"points": notes, "cam": [mid[1] - 3, mid[2] - 5]}, open(NOTES, "w"), indent=1)
    print("noted", len(notes), "points in", NOTES)
elif cmd == "away":
    g("teleport?x=-260&y=45&z=-470&yaw=0"); time.sleep(4)
    print("on the mainland:", g("status").splitlines()[2])
    print(g("reload").strip()[:200]); time.sleep(25)
    stand(-752, -900, 0)
    print("back:", g("status").splitlines()[2])
else:
    notes = json.load(open(NOTES))
    same = 0
    for n in notes["points"]:
        r = probe(n["x"], n["z"])
        ok = r is not None and n["relief"] is not None and r == (n["relief"], n["net0"])
        same += ok
        print("%-10s %8.2f %9.2f  noted %s, now %s%s" % (n["name"], n["x"], n["z"], (n["relief"], n["net0"]), r, "" if ok else "   <- DIFFERENT"))
    cx, cz = notes["cam"]
    stand(-752, -900, 0)      # (tracks and the dressing are drawn round the player's own camera: stand near the crossing, off it)
    time.sleep(2); g("time?hour=13")
    m = re.search(r"ground: (-?\d+(?:\.\d+)?)", g("ground?x=%.2f&z=%.2f" % (cx, cz)))
    y = float(m.group(1)) if m else 8.0
    g("shot?file=persist-%s-cross&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f" % (label, cx, y + 1.4, cz, cx + 3, y - 0.2, cz + 5))
    print("%s: %d of %d points as noted" % (label, same, len(notes["points"])))
