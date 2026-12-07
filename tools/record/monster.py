"""The monster's trailer: shots of it from the running game (host, solo), encoded and joined into one MP4.

  python monster.py [walk fire after night dino defeat sea landfall]     (no names: all, in that order)
  python monster.py join                                                  joins what has been shot, in story order

A frame is one of the companion's screenshots (about 0.4 s each), so the monster's clock (DinoDriver.TestClockRate)
and the game's (Time.timeScale) are slowed to 1 / (24 x seconds a frame): played at 24 fps the film runs in real time.
The player is kept out of the picture, 110 m or more from the monster (its fire reaches 95 m), but near enough that
the dressing round it is drawn. Clips: Z:\\Temp\\claude\\BigWalkMods\\videos\\monster_<shot>.mp4, joined monster_trailer.mp4.
"""
import math, os, re, subprocess, sys, time
import rec
from rec import g, setv, getv

FPS = 24
STORY = ["sea", "landfall", "walk", "fire", "after", "dino", "night", "defeat"]
spf = 0.40          # seconds a frame, measured as we go


def monster():
    m = re.search(r"at (-?\d+), (-?\d+), (-?\d+)", getv("WinterWalk.DinoDriver.MonsterState"))
    return [float(m.group(1)), float(m.group(2)), float(m.group(3))] if m else None


def ground(x, z):
    m = re.search(r"ground: (-?[0-9.]+)", g("ground?x=%.1f&z=%.1f&all=1" % (x, z)))
    return float(m.group(1)) if m else None


def pace(on):
    rate = 1.0 / (FPS * spf) if on else 1.0
    setv("WinterWalk.DinoDriver.TestClockRate", "%.4f" % rate)
    setv("UnityEngine.Time.timeScale", "%.4f" % rate)


def goto(x, z):
    setv("WinterWalk.DinoDriver.MonsterTestGotoX", "%.1f" % x)
    setv("WinterWalk.DinoDriver.MonsterTestGotoZ", "%.1f" % z)


def walk_to(x, z, within=6.0, limit=240):
    goto(x, z)
    t0 = time.time()
    while time.time() - t0 < limit:
        time.sleep(1.0)
        m = monster()
        if m and math.hypot(m[0] - x, m[2] - z) < within:
            return m
    return monster()


def hide_player(m, cam):
    # behind the camera, 115 m from the monster
    dx, dz = cam[0] - m[0], cam[2] - m[2]
    d = math.hypot(dx, dz) or 1.0
    x, z = m[0] + dx / d * 115, m[2] + dz / d * 115
    y = ground(x, z)
    if y is None or y < 1.0:
        x, z = cam[0], cam[2]; y = ground(x, z) or cam[1]
    g("teleport?x=%.1f&y=%.1f&z=%.1f&yaw=0" % (x, y + 1.2, z)); time.sleep(2.5)
    g("render?awake=1")


def cam_at(x, z, up):
    y = ground(x, z)
    return [x, (y if y is not None and y > 0 else 0.5) + up, z]


class Shot:
    def __init__(self, name, hour=13.0):
        self.s = rec.Scene("monster_" + name, FPS)
        self.hour, self.aim = hour, None

    def frames(self, n, cam, height=24.0, fov=58, each=None, target=None):
        global spf
        t0 = time.time()
        for i in range(n):
            if i % 8 == 0:
                g("time?hour=%.2f" % self.hour)
            if each: each(i)
            m = target or monster()
            if m:
                want = [m[0], m[1] + height, m[2]]
                self.aim = want if self.aim is None else [a + (w - a) * 0.3 for a, w in zip(self.aim, want)]
            if self.aim is None: self.aim = [-2700.0, 12.0, -1450.0]      # (not come yet: where it rises from the sea)
            c = cam(i) if callable(cam) else cam
            self.s.n += 1
            r = g("shot?file=v_%s_%04d&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=%d" % ((self.s.name, self.s.n) + tuple(c) + tuple(self.aim) + (fov,)))
            if not r.startswith("saved"): print("  shot:", r.strip()[:100])
        spf = 0.5 * spf + 0.5 * (time.time() - t0) / max(n, 1)

    def done(self):
        pace(False)
        self.s.encode()


def ashore():
    if monster() is None:
        setv("WinterWalk.DinoDriver.MonsterTestAshore", "true"); time.sleep(4)
    return monster()


def stage(a, b, cam_side, cam_along, up):
    # the monster at a, facing b; a camera cam_along metres along a->b and cam_side to its right
    m = walk_to(a[0], a[1])
    d = math.hypot(b[0] - a[0], b[1] - a[1]); ux, uz = (b[0] - a[0]) / d, (b[1] - a[1]) / d
    cam = cam_at(a[0] + ux * cam_along + uz * cam_side, a[1] + uz * cam_along - ux * cam_side, up)
    hide_player(m, cam)
    return m, cam, (ux, uz)


A, B = (-775.0, -925.0), (-700.0, -985.0)        # a stretch of lowland with firs, south-west of the plaza


def walk():
    ashore()
    walk_to(A[0] - 30, A[1] + 24)                 # so it arrives at A already walking A -> B
    m, cam, u = stage(A, B, 30, 50, 1.4)
    sh = Shot("walk"); pace(True); goto(*B)
    sh.frames(int(FPS * 7.5), cam, height=17, fov=66); sh.done()


def fire_target():
    m = re.search(r"fire at \((-?[0-9.]+), (-?[0-9.]+), (-?[0-9.]+)\)", getv("WinterWalk.DinoDriver.MonsterLast"))
    return [float(m.group(1)), float(m.group(2)), float(m.group(3))] if m else None


def fire(name="fire", hour=13.0, seconds=8.0, then_after=True):
    # from the side, wide: the mouth and where the fire lands both in the picture; then the burning place, close
    ashore()
    walk_to(B[0] + 30, B[1] - 24)
    m = walk_to(B[0], B[1])
    m = walk_to(B[0] + (A[0] - B[0]) * 0.1, B[1] + (A[1] - B[1]) * 0.1, within=4)      # a few steps towards A: it faces A
    cam = cam_at(m[0] + 40, m[2] + 70, 2.2)
    hide_player(m, cam)
    g("time?hour=%.2f" % hour); time.sleep(1.0)
    old = fire_target()
    sh = Shot(name, hour); pace(True)
    setv("WinterWalk.DinoDriver.MonsterTestFire", "true")
    at = None
    for _ in range(30):
        time.sleep(0.2); at = fire_target()
        if at and at != old: break
    at = at or [m[0] - 40, m[1], m[2] + 30]
    mid = [(m[0] + at[0]) / 2, m[1], (m[2] + at[2]) / 2]
    dx, dz = at[0] - m[0], at[2] - m[2]; d = math.hypot(dx, dz) or 1.0
    back = max(62.0, d * 1.05)
    sides = [cam_at(mid[0] + s * dz / d * back, mid[2] - s * dx / d * back, 7.0) for s in (1, -1)]      # (7 m up: over the small firs and the dinosaurs)
    cam = min(sides, key=lambda c: c[1])          # the lower side: not looking down from a hill through trees
    print("  fire at %.0f, %.0f (%.0f m); camera %.0f, %.1f, %.0f" % (at[0], at[2], d, cam[0], cam[1], cam[2]))
    sh.frames(int(FPS * seconds), cam, height=15, fov=68, target=mid); sh.done()
    if then_after:
        cam0 = cam_at(at[0] + (cam[0] - at[0]) / back * 26, at[2] + (cam[2] - at[2]) / back * 26, 1.8)
        sh = Shot("after", hour); pace(True)
        sh.frames(int(FPS * 7), lambda i: [cam0[0] + dx / d * i * 0.03, cam0[1] + i * 0.008, cam0[2] + dz / d * i * 0.03], height=5, fov=62, target=at); sh.done()


def after():
    pass          # (shot by fire(), straight after it)


def dino():
    ashore()
    best, bd = None, 1e9
    m = monster()
    for line in g("find?name=Dino%20&max=20").splitlines():
        mm = re.match(r"Dinosaurs/(Dino \d \w+) \| (-?[0-9.]+), (-?[0-9.]+), (-?[0-9.]+)", line)
        if not mm: continue
        p = [float(mm.group(2)), float(mm.group(3)), float(mm.group(4))]
        d = math.hypot(p[0] - m[0], p[2] - m[2])
        if d < bd and p[1] < 40: best, bd = mm.group(1), d
    print("  the dinosaur:", best, "%.0f m off" % bd)

    def where():
        return rec.find(best)[1]
    p = where()
    for _ in range(120):                          # up to it, at full speed
        p = where(); goto(p[0], p[2]); time.sleep(1.5)
        m = monster()
        if m and math.hypot(p[0] - m[0], p[2] - m[2]) < 46: break
    m = monster()
    dx, dz = p[0] - m[0], p[2] - m[2]; d = math.hypot(dx, dz) or 1.0
    sides = [cam_at(p[0] + dx / d * 6 + s * dz / d * 30, p[2] + dz / d * 6 - s * dx / d * 30, 2.0) for s in (1, -1)]
    cam = min(sides, key=lambda c: c[1])
    hide_player(m, [p[0] + dx / d * 60, 0, p[2] + dz / d * 60])
    sh = Shot("dino"); pace(True)
    state = {"p": p}

    def chase(i):
        if i % 6 == 0:
            state["p"] = where(); goto(state["p"][0], state["p"][2])
    for part in range(10):                        # the camera looks at the dinosaur, the monster comes into the picture
        q = state["p"]
        sh.aim = None if part == 0 else sh.aim
        sh.frames(int(FPS * 0.9), cam, height=7, fov=72, each=chase, target=[q[0], q[1], q[2]])
    sh.done()
    print("  ", getv("WinterWalk.DinoDriver.MonsterLast"))


def defeat():
    ashore()
    walk_to(A[0] - 30, A[1] + 24)
    m = walk_to(A[0], A[1])
    d = math.hypot(B[0] - A[0], B[1] - A[1]); ux, uz = (B[0] - A[0]) / d, (B[1] - A[1]) / d
    sides = [cam_at(A[0] + ux * 30 + s * uz * 78, A[1] + uz * 30 - s * ux * 78, 3.0) for s in (1, -1)]
    cam = min(sides, key=lambda c: c[1])
    hide_player(m, cam)
    sh = Shot("defeat"); pace(True); goto(*B)

    def hits(i):
        if i >= 12 and i % 8 == 0 and i < 12 + 8 * 11:
            setv("WinterWalk.DinoDriver.MonsterTestHit", 55 if i < 12 + 8 * 10 else 700)
    sh.frames(int(FPS * 9.5), cam, height=18, fov=64, each=hits); sh.done()


def wait_away(limit=70):
    t0 = time.time()
    while time.time() - t0 < limit and "away" not in getv("WinterWalk.DinoDriver.MonsterState"):
        time.sleep(2)


def sea():
    # (after a defeat, or before it has come: from the sea now) It starts 450 m out with the sea over its head, and rises
    # as the floor does: 20 m of it over the water 15 s on. Filmed from ahead of it, low over the water, 200 to 90 m off.
    if monster() is not None and "defeated" not in getv("WinterWalk.DinoDriver.MonsterState"):
        setv("WinterWalk.DinoDriver.MonsterTestHit", 9999)
    wait_away()
    g("teleport?x=-2140&y=22&z=-1330&yaw=270"); time.sleep(3); g("render?awake=1")
    setv("WinterWalk.DinoDriver.MonsterTestArrive", "true")
    t0 = time.time()
    while time.time() - t0 < 120:                 # the first of its way in, at full speed
        m = monster()
        if m and m[0] > SEA_FROM: break
        time.sleep(0.5)
    sh = Shot("sea"); pace(True)
    sh.frames(int(FPS * 15), SEA_CAM, height=30, fov=32); sh.done()
    print("  ", getv("WinterWalk.DinoDriver.MonsterState"))


SEA_FROM, SEA_CAM = -2575.0, [-2450.0, 2.2, -1205.0]      # (its head breaks the water about x -2600; the camera is ahead of it, to its left, low over the water)
LAND_END, LAND_CAM = (-1790.0, -812.0), [-1722.0, 24.0, -800.0]      # (on the rise behind the beach, looking out over it; the companion's ground height there is a tunnel's, so the height is given)


def landfall():
    end = LAND_END
    cam = LAND_CAM
    g("teleport?x=%.1f&y=%.1f&z=%.1f&yaw=270" % (cam[0] + 55, (ground(cam[0] + 55, cam[2]) or cam[1]) + 1.2, cam[2])); time.sleep(2.5); g("render?awake=1")
    t0 = time.time()
    while time.time() - t0 < 240:                 # wading round the coast at full speed
        m = monster()
        if m and math.hypot(m[0] - end[0], m[2] - end[1]) < 105: break      # (13 s of wading from the beach)
        time.sleep(1.0)
    print("   from", monster())
    sh = Shot("landfall"); pace(True)
    sh.frames(int(FPS * 16), cam, height=22, fov=48); sh.done()
    print("  ", getv("WinterWalk.DinoDriver.MonsterState"))

def join():
    clips = [os.path.join(rec.OUT, "monster_%s.mp4" % n) for n in STORY]
    clips = [c for c in clips if os.path.exists(c)]
    listing = os.path.join(rec.OUT, "monster_list.txt")
    with open(listing, "w") as f:
        for c in clips: f.write("file '%s'\n" % c.replace("\\", "/"))
    out = os.path.join(rec.OUT, "monster_trailer.mp4")
    subprocess.run([rec.FFMPEG, "-hide_banner", "-loglevel", "error", "-y", "-f", "concat", "-safe", "0", "-i", listing, "-c", "copy", "-movflags", "+faststart", out], check=True)
    os.remove(listing)
    print("joined %d clips -> %s (%.1f MB)" % (len(clips), out, os.path.getsize(out) / 1e6))


if __name__ == "__main__":
    names = sys.argv[1:] or ["walk", "fire", "after", "night", "dino", "defeat", "sea", "landfall", "join"]
    if names != ["join"]:
        g("active?name=GameOverlay&on=0"); g("render?quality=4"); g("render?awake=1")
        setv("WinterWalk.WeatherDriver.ForceBlizzard", -1)
    try:
        for n in names:
            print("==", n)
            if n == "night": fire("night", 0.0, 8.0, False)
            else: globals()[n]()
    finally:
        if names != ["join"]:
            pace(False); g("active?name=GameOverlay&on=1")
