"""Can a player sit down the game's own way? From the running game (the companion), with Winter Walk's SeatAssist off:
for each seat, the test player is stood in front of it at 0.9, 1.3 and 1.8 m (and at 1.3 m on its other three sides),
turned to face it, the view level or tilted 30 or 60 degrees down, and use pressed with the game's own input. Prints a
table of which tries sat the player.

  python tools/record/seattest.py [name-filter ...]      (default: a pizzeria chair, a cabin seat, a coach seat)

A seat is given as (label, object name, path part): the first object of that name whose path holds the part.
"""
import math, os, re, sys, time, urllib.parse
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rec import g, setv, getv, pitch, look_to

SEATS = [("pizzeria chair", "Table Chair ", ""),      # (a name ending in a space: the first whose name starts so)
         ("cabin seat", "Cabin Seat Hamlet 1 1", ""),
         ("coach seat", "Seat 2L", "Train 7 Car 2")]
DISTANCES = (0.9, 1.3, 1.8)


def find(name, part):
    for line in g("find?name=" + urllib.parse.quote(name) + "&max=60").splitlines():
        if " | " not in line: continue
        path, at = line.split(" | ")[:2]
        last = path.split("/")[-1]
        if part in path and (last == name or (name.endswith(" ") and last.startswith(name))):
            return path, [float(v) for v in at.split(",")]
    return None, None


def seated():
    for l in g("player").splitlines():
        if l.startswith("pose"):
            return "none" not in l.lower() and "null" not in l.lower(), l.strip()
    return False, "?"


def camera():
    m = re.findall(r"-?\d+\.?\d*", getv("UnityEngine.Camera.main.transform.position"))
    return [float(v) for v in m[:3]]


def facing_of(path):
    # sit the player in it (the companion's sit, as the game's own click would), read the way the view turns, stand up
    g("sit?path=" + urllib.parse.quote(path)); time.sleep(2.5)
    m = re.search(r"\(([-0-9.]+), ([-0-9.]+), ", getv("UnityEngine.Camera.main.transform.eulerAngles"))
    yaw = float(m.group(2)) if m else 0.0
    g("press?action=jump&ms=200"); time.sleep(2.0)
    return yaw


def stand(x, y, z, yaw):
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (x, y, z, yaw)); time.sleep(3.0)
    g("press?action=jump&ms=200"); time.sleep(2.0)
    g("render?awake=1")


def run(label, name, part):
    path, s = find(name, part)
    if path is None:
        print(label, ": not found:", name, part); return []
    front = facing_of(path)
    print("%s: %s at %.2f, %.2f, %.2f, facing %.0f" % (label, path, s[0], s[1], s[2], front))
    rows = []
    for side, turn in (("front", 0), ("right", 90), ("back", 180), ("left", -90)):
        a = math.radians(front + turn)
        for d in DISTANCES:
            if side != "front" and d != 1.3: continue
            x, z = s[0] + math.sin(a) * d, s[2] + math.cos(a) * d
            toward = (math.degrees(math.atan2(s[0] - x, s[2] - z)) + 360) % 360
            # (a player's eyes are about 0.6 m over the ground, level with a seat's click box: no aiming needed)
            for down in (0.0, 30.0, 60.0):
                if side != "front" and down == 60.0: continue
                look = "level" if down == 0 else "%.0f" % down
                stand(x, s[1] + 0.6, z, toward)
                got = look_to(down)
                reach = g("use").split("\n")[0].strip()[:70]
                g("press?action=use&ms=200"); time.sleep(1.5)
                sat, p = seated()
                rows.append((side, d, look, got, sat, reach))
                print("  %-5s %.1f m  %-5s %4.0f deg down  %s   reach: %s" % (side, d, look, got, "SAT" if sat else "-", reach))
                if sat:
                    g("press?action=jump&ms=200"); time.sleep(2.0)
    return rows


if __name__ == "__main__":
    want = sys.argv[1:]
    print("SeatAssist off:", setv("WinterWalk.SeatAssist.Off", "true").strip())
    setv("UnityEngine.Application.targetFrameRate", 30)
    g("time?hour=13")
    total = {}
    for label, name, part in SEATS:
        if want and not any(w in label for w in want): continue
        rows = run(label, name, part)
        total[label] = rows
    print()
    for label, rows in total.items():
        front = [r for r in rows if r[0] == "front"]
        print("%-15s sat %d of %d tries (front %d of %d)" % (label, sum(r[4] for r in rows), len(rows), sum(r[4] for r in front), len(front)))
    setv("WinterWalk.SeatAssist.Off", "false")
