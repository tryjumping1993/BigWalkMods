"""Records the Crystal Cavern from the running game (bwm.ps1 play): the way in, the chamber, and the puzzle played
through with test shots. Frames are the companion's 'shot'; the videos go to Z:\\Temp\\claude\\BigWalkMods\\videos\\.

  python cavern.py [way] [hall] [puzzle] [down] [stills]  (the three videos with no argument; down: the way down to the
                                                          mine; stills: the gallery's)

The outside camera is one no player has. The player stands where the scene wants the sky and the lamps to be:
Winter Walk goes by the player's own camera (outside: snowfall and daylight; inside: none).
"""
import math, re, sys, time
from rec import g, setv, getv, Scene, stand_at

C = (-1490.0, 97.0, -1093.0)                     # the cavern's centre and floor (CrystalCavernPuzzle.Centre, Floor)
TURN = 40.0                                      # ...and its frame's yaw (CrystalCavernPuzzle.Turn; release S, 2026-11-29)
_c, _s = math.cos(math.radians(TURN)), math.sin(math.radians(TURN))
IN, MOUTH, MOUTH_Z, BEND, RISE = -39.0, -96.0, 1.0, -7.0, 2.4
TOP = 0.6                                        # the mound's top above the floor


def w(l):
    """the cavern's frame (local metres) to the world: turned by TURN as Unity turns a yaw"""
    return (C[0] + l[0] * _c + l[2] * _s, C[1] + l[1], C[2] - l[0] * _s + l[2] * _c)


def passage(s, up=1.5):
    c = min(1.0, max(0.0, s))
    return (IN + (MOUTH - IN) * s, RISE * c * c * (3 - 2 * c) + up, MOUTH_Z * s + BEND * math.sin(math.pi * c))


def lerp(a, b, t):
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(3))


def ease(t):
    return t * t * (3 - 2 * t)


def park(local, yaw=90, wait=4.0):
    p = w(local)
    g("teleport?x=%.1f&y=%.1f&z=%.1f&yaw=%d" % (p[0], p[1], p[2], yaw + TURN)); time.sleep(wait)
    g("time?hour=13")


def way():
    """From the slope outside, through the icicles, down the passage and out into the chamber."""
    sc = Scene("cavern_way", 24)
    park((-124, 9, 12), 100)
    for i in range(70):                          # the approach: the camera rides 1.7 m over the snow
        t = ease(i / 69.0)
        a = lerp((-127.0, 0, 13.0), (-100.5, 0, 1.6), t)
        b = lerp((-97.0, 0, 1.0), (-88.0, 0, -2.0), t)
        ca, cb = w(a), w(b)
        m = re.search(r"-?[0-9.]+", g("ground?x=%.2f&z=%.2f" % (ca[0], ca[2])).split(":")[-1])
        y = (float(m.group(0)) if m else C[1] + RISE) + 1.7
        sc.shot((ca[0], y, ca[2]), (cb[0], C[1] + RISE + 1.6, cb[2]), 62)
    park((16, TOP + 1.2, 22), 200)               # inside from here on: no snowfall, the cave's own light
    n = 150
    for i in range(n):                           # the passage
        s = 1.04 - 1.1 * i / (n - 1.0)
        sc.shot(w(passage(s)), w(passage(s - 0.14, 1.9 if s < 0.2 else 1.5)), 72)
    a, b = passage(-0.06), (-21.0, 3.2, 0.0)
    for i in range(1, 46):                       # out into the chamber, rising a little
        t = ease(i / 45.0)
        sc.shot(w(lerp(a, b, t)), w(lerp(passage(-0.2, 1.9), (0.0, 13.0, 0.0), t)), 72 + 10 * t)
    sc.encode()


def hall():
    """Round the mound once, then up at the roof."""
    sc = Scene("cavern_hall", 24)
    park((-30, 1.5, -14), 60)
    n = 200
    for i in range(n):
        t = i / (n - 1.0)
        a = math.pi + t * 2 * math.pi
        r = 21.0 - 3.0 * math.sin(t * math.pi)
        cam = (r * math.cos(a), 3.2 + 3.0 * math.sin(t * math.pi), r * math.sin(a))
        sc.shot(w(cam), w((0.0, 9.0 + 9.0 * math.sin(t * math.pi), 0.0)), 82)
    cam = (-21.0, 3.2, 0.0)
    for i in range(1, 41):                       # the roof and its heart
        t = ease(i / 40.0)
        sc.shot(w(lerp(cam, (-9.0, 2.4, 0.0), t)), w(lerp((0.0, 9.0, 0.0), (1.0, 34.0, 0.0), t)), 82)
    sc.encode()


def target(k):
    r = g("find?name=Crystal%%20Target%%20%d&max=1" % k).splitlines()
    p = [float(v) for v in r[0].split(" | ")[1].split(",")]
    dx, dz = p[0] - C[0], p[2] - C[2]
    return (dx * _c - dz * _s, p[1] - C[1], dx * _s + dz * _c)


def puzzle():
    """The puzzle from behind a player on the mound: the altar's row, each crystal shot out, one wrong shot, the win."""
    sc = Scene("cavern_puzzle", 6)
    g("puzzle?name=CrystalCavern&do=stop"); time.sleep(1)
    stand = (1.2, TOP + 1.0, 1.5)
    p = w(stand)
    stand_at(p[0], p[1], p[2], 270)
    g("time?hour=13")
    setv("WinterWalk.CrystalDriver.BeamSeconds", 1.6)
    print(g("puzzle?name=CrystalCavern&do=start").strip()[:70]); time.sleep(1.5)
    state = getv("CrystalShots.State")
    order = [int(v) for v in state.split("|")[1].split(",")]
    print("order", order)
    for i in range(14):                          # the altar's row, read from the mound
        sc.shot(w((0.4, TOP + 1.7, 0.0)), w((-3.7, TOP + 1.15, 0.0)), 50)
    eye = (stand[0], TOP + 1.4, stand[2])

    def fire(k, before=3, after=7):
        t = target(k)
        d = (t[0] - eye[0], t[2] - eye[2]); n = math.hypot(*d)
        cam = (eye[0] - d[0] / n * 4.6 - d[1] / n * 1.6, eye[1] + 1.5, eye[2] - d[1] / n * 4.6 + d[0] / n * 1.6)
        look = lerp(eye, t, 0.62)
        for _ in range(before): sc.shot(w(cam), w(look), 78)
        setv("WinterWalk.CrystalDriver.TestShot", k); time.sleep(0.12)
        for _ in range(after): sc.shot(w(cam), w(look), 78)
        print("  shot at", k, "->", getv("CrystalShots.State"))

    wrong = [k for k in range(1, 8) if k not in order][0]
    fire(order[0]); fire(order[1])
    fire(wrong, 3, 9)                            # every crystal relights, the altar flares red
    for i in range(8):
        sc.shot(w((0.4, TOP + 1.7, 0.0)), w((-3.7, TOP + 1.15, 0.0)), 50)
    for k in order: fire(k, 2, 6)
    for i in range(30):                          # won: the heart over the mound
        t = ease(i / 29.0)
        sc.shot(w(lerp((-8.0, 2.2, -6.0), (-14.0, 3.0, -10.0), t)), w(lerp((0.0, 6.0, 0.0), (0.0, 22.0, 0.0), t)), 80)
    setv("WinterWalk.CrystalDriver.BeamSeconds", 0.35)
    print(g("puzzle?name=CrystalCavern").strip()[:70])
    sc.encode()


def down():
    """The way down to the mine: from the south-east grotto along the crystals, round the corkscrew, through the lower
    grotto and the adit into the mine's tunnel. The path is the one the cavern's last build laid (unity/Land/CrystalCavern.descent). The player is
    moved along every 50 m so the lights near the camera are lit (Winter Walk lights what is near the player's own)."""
    import os
    repo = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
    nodes = [tuple(float(v) for v in l.split()[:3]) for l in open(os.path.join(repo, "unity", "Land", "CrystalCavern.descent")) if l.strip() and not l.startswith("#")]
    J = None
    for row in open(os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "unity", "Land", "WinterIsle.mine")):
        q = row.split()
        if q and q[0] == "J":
            J = [float(v) for v in q[1:]]
    plate = (J[1], J[2], J[3]); into = (J[4], 0.0, J[5])
    line = (plate[0] - into[0] * 5.4, plate[1], plate[2] - into[2] * 5.4)
    sc = Scene("cavern_down", 24)
    steps = int((len(nodes) - 1) / 0.8)
    for i in range(steps + 1):
        f = i * 0.8
        k = min(int(f), len(nodes) - 2)
        u = f - k
        cam = lerp(nodes[k], nodes[k + 1], u)
        ahead = nodes[min(len(nodes) - 1, k + 9)]
        if i % 60 == 0:
            stay = nodes[min(k, len(nodes) - 16)]          # (never into the adit: a passing mantrip carries off whoever stands on it)
            g("teleport?x=%.2f&y=%.2f&z=%.2f" % (stay[0], stay[1] + 1.0, stay[2])); time.sleep(2.5); g("time?hour=13")
        sc.shot((cam[0], cam[1] + 1.7, cam[2]), (ahead[0], ahead[1] + 1.5, ahead[2]), 78)
    # through the plate and the adit to the tunnel, then a look along it
    a = (plate[0] + into[0] * 0.5, plate[1] + 1.4, plate[2] + into[2] * 0.5)
    bpt = (line[0] + into[0] * 0.6, line[1] + 1.0, line[2] + into[2] * 0.6)
    for i in range(1, 41):
        t = ease(i / 40.0)
        p = lerp(a, bpt, t)
        sc.shot(p, (line[0] - into[0] * 2, line[1] + 0.9, line[2] - into[2] * 2), 75)
    for i in range(1, 31):
        t = ease(i / 30.0)
        look = lerp((line[0] - into[0] * 2, line[1] + 0.9, line[2] - into[2] * 2), (line[0] + into[2] * 12, line[1] + 0.9, line[2] - into[0] * 12), t)
        sc.shot(bpt, look, 75)
    sc.encode()


def stills():
    """The gallery's pictures of the cavern (tools/gallery/raw/CrystalCavern-<view>.png, the gallery's view names)."""
    import os, shutil
    raw = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "gallery", "raw")
    shots = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "shots")
    os.makedirs(raw, exist_ok=True)
    g("puzzle?name=CrystalCavern&do=stop"); time.sleep(1)
    park((16, TOP + 1.2, 22), 200)

    def still(view, cam, tgt, fov):
        c, t = w(cam), w(tgt)
        g("shot?file=gal_cavern&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=%d" % (c[0], c[1], c[2], t[0], t[1], t[2], fov))
        shutil.move(os.path.join(shots, "gal_cavern.png"), os.path.join(raw, "CrystalCavern-%s.png" % view))
        print("  still", view)

    still("aerial", (-30.0, 7.0, -4.0), (4.0, 11.0, 2.0), 84)                   # (no view from above: the mountain is over it)
    still("start-out", (-1.6, TOP + 1.8, -5.0), (3.4, TOP + 1.2, 0.2), 66)
    still("start-in", (0.6, TOP + 1.7, 0.4), (-3.7, TOP + 1.2, 0.0), 56)
    still("s", (0.0, 4.0, -26.0), (0.0, 12.0, 6.0), 84)
    still("e", (27.0, 4.0, 0.0), (-6.0, 12.0, 0.0), 84)
    still("n", (0.0, 4.0, 26.0), (0.0, 12.0, -6.0), 84)
    still("w", passage(0.05, 1.8), (0.0, 10.0, 0.0), 84)
    g("puzzle?name=CrystalCavern&do=start"); time.sleep(1.5)
    setv("WinterWalk.CrystalDriver.BeamSeconds", 4.0)
    order = [int(v) for v in getv("CrystalShots.State").split("|")[1].split(",")]
    setv("WinterWalk.CrystalDriver.TestShot", order[0]); time.sleep(0.3)
    t = target(order[0])
    still("running", (0.4 - (t[0] - 0.4) * 0.12, TOP + 2.6, -(t[2]) * 0.12), lerp((0.4, TOP + 1.4, 0.0), t, 0.7), 80)
    setv("WinterWalk.CrystalDriver.BeamSeconds", 0.35)
    g("puzzle?name=CrystalCavern&do=stop")
    open(os.path.join(raw, "CrystalCavern.log"), "w", encoding="utf-8").write("CrystalCavern at (%.1f, %.1f, %.1f)" % C)


if __name__ == "__main__":
    which = sys.argv[1:] or ["way", "hall", "puzzle"]
    g("active?name=GameOverlay&on=0"); g("render?awake=1")
    for name in which:
        {"way": way, "hall": hall, "puzzle": puzzle, "stills": stills, "down": down}[name]()
    g("active?name=GameOverlay&on=1")
