"""Big Christmas Walk: the 75 s cut trailer (2026-12-10; the user: "Cut a new trailer for the winter isle that's 75s long
showing the environment and locations/features with cameos from the dinosaurs and monsters", "Use the big walk theme for
the music"). Shots of the isle's places, rides and creatures from the running game (bwm.ps1 play), each shot's frames
encoded to a 1080p clip; then cut together on the menu theme's beat.

  python tools/trailer/cut.py list                    the shots, in story order
  python tools/trailer/cut.py shoot [name ...]        shoots those (no names: every shot without a clip yet)
  python tools/trailer/cut.py preview name ...        three stills of each (first, middle, last frame): framing checks
  python tools/trailer/cut.py assemble                the trailer from the clips, on the music (edit list: EDIT below)

Every frame is one of the companion's screenshots (about 0.4 s each), so the game is slowed while a shot is taken: the
game's own time (Time.timeScale: animations, particles, snowfall, physics) and the film clock that the dinosaurs, the
monsters, the trains, the gondola and lifts, the mantrips and the fight club run on (DinoDriver.TestClockRate) both run at
1 / (24 x seconds a frame). Played at 24 fps, everything moves at its real speed. Many things follow the player's own
camera (the dressing, the scatter, the lamps and room lights, the cavern's and the warehouse's indoor light, the tunnels'
snowfall), so the player is parked near each shot's camera, out of its view. The HUD (GameOverlay, with the
"reconnection" banner) is hidden, the blizzard held off, Very High quality.

Clips: Z:\\Temp\\claude\\BigWalkMods\\trailer2\\clips\\<shot>.mp4 (1920 x 1080, 24 fps, CRF 14: the masters); stills for
review beside them. The PNG frames are deleted once a clip is encoded.
"""
import glob, math, os, re, subprocess, sys, time

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, os.path.join(REPO, "tools", "record"))
import rec                                          # noqa: E402
from rec import g, setv, getv                       # noqa: E402
import monster                                      # noqa: E402

OUT = r"Z:\Temp\claude\BigWalkMods\trailer2"
CLIPS = os.path.join(OUT, "clips")
FPS = 24
FFMPEG = rec.FFMPEG
MUSIC = r"Z:\Temp\claude\BigWalkMods\audio\menu-theme.wav"
spf = 0.42                                          # seconds a frame takes, measured as we go


# ------------------------------------------------------------------------------------------------ encoding

def encode_clip(name, fps=FPS):
    """shots/v_<name>_####.png -> clips/<short>.mp4 at 1920 x 1080 (cropped to 16:9 from the window's shape)"""
    short = name[3:] if name.startswith("tr_") else name
    os.makedirs(CLIPS, exist_ok=True)
    frames = sorted(glob.glob(os.path.join(rec.SHOTS, "v_%s_*.png" % name)))
    if not frames:
        print("  no frames for", name); return None
    out = os.path.join(CLIPS, short + ".mp4")
    vf = "crop='min(iw,ih*16/9)':'min(ih,iw*9/16)',scale=1920:1080:flags=lanczos,format=yuv420p"
    subprocess.run([FFMPEG, "-hide_banner", "-loglevel", "error", "-y", "-framerate", str(fps), "-i",
                    os.path.join(rec.SHOTS, "v_%s_%%04d.png" % name), "-vf", vf, "-c:v", "libx264", "-preset", "slow",
                    "-crf", "14", "-movflags", "+faststart", out], check=True)
    for k, f in enumerate((frames[0], frames[len(frames) // 2], frames[-1])):      # three stills to look at
        subprocess.run([FFMPEG, "-hide_banner", "-loglevel", "error", "-y", "-i", f, "-vf", vf.replace("format=yuv420p", "scale=960:540"),
                        os.path.join(CLIPS, "%s_%d.jpg" % (short, k))])
    for f in frames:
        os.remove(f)
    print("  %s: %d frames (%.1f s) -> %s" % (short, len(frames), len(frames) / fps, out))
    return out


def _scene_encode(self):
    encode_clip(self.name, self.fps)


rec.Scene.encode = _scene_encode                     # (monster.py's shots land here too, as clips)


# ------------------------------------------------------------------------------------------------ the world and the camera

def pace(on):
    """slow the game and the film clock so that each frame is 1/24 s of the world's time (or put both back)"""
    rate = min(1.0, 1.0 / (FPS * spf)) if on else 1.0
    setv("WinterWalk.DinoDriver.TestClockRate", "%.4f" % rate)
    setv("UnityEngine.Time.timeScale", "%.4f" % rate)
    monster.spf = spf


def ground(x, z):
    m = re.search(r"ground: (-?[0-9.]+)", g("ground?x=%.1f&z=%.1f&all=1" % (x, z)))
    return float(m.group(1)) if m else None


def park(x, z, y=None, yaw=0, wait=3.0):
    """the player to (x, z), on the ground there (or at y), awake"""
    if y is None:
        y = (ground(x, z) or 2.0) + 1.3
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (x, y, z, yaw)); time.sleep(wait)
    g("render?awake=1")


def find(name):
    for row in g("find?name=%s&max=30" % name.replace(" ", "%20")).splitlines():
        if " | " in row and row.split(" | ")[0].split("/")[-1] == name:
            return [float(v) for v in row.split(" | ")[1].split(",")[:3]]
    return None


def num(path, fallback=0.0):
    m = re.search(r"(-?[0-9]+(?:\.[0-9]+)?(?:[eE][-+]?[0-9]+)?)\s*$", getv(path))
    return float(m.group(1)) if m else fallback


def lerp(a, b, t):
    return [a[i] + (b[i] - a[i]) * t for i in range(len(a))]


def ease(t, k=0.35):
    """mostly steady, eased a little at both ends"""
    return (1 - k) * t + k * (0.5 - 0.5 * math.cos(math.pi * t))


def path(keys, t):
    """Catmull-Rom through key positions at t in 0..1 (keys spaced evenly in t)"""
    n = len(keys) - 1
    if n == 0: return list(keys[0])
    u = min(max(t, 0.0), 1.0) * n
    i = min(int(u), n - 1); f = u - i
    p0, p1, p2, p3 = keys[max(i - 1, 0)], keys[i], keys[i + 1], keys[min(i + 2, n)]
    return [0.5 * (2 * p1[j] + (-p0[j] + p2[j]) * f + (2 * p0[j] - 5 * p1[j] + 4 * p2[j] - p3[j]) * f * f
                   + (-p0[j] + 3 * p1[j] - 3 * p2[j] + p3[j]) * f * f * f) for j in range(3)]


class Take:
    """one shot's frames: a camera (fixed, a path, or a function of the frame) looking at a target"""
    def __init__(self, name, hour):
        self.s = rec.Scene("tr_" + name, FPS)
        self.hour = hour
        self.preview = PREVIEW

    def frames(self, n, cam, tgt, fov=55, each=None, slow=False):
        global spf
        if self.preview:
            for k, i in enumerate((0, n // 2, n - 1)):
                if each: each(i)
                c = cam(i / max(n - 1, 1)) if callable(cam) else cam
                t = tgt(i / max(n - 1, 1)) if callable(tgt) else tgt
                g("time?hour=%.2f" % self.hour); time.sleep(0.3)
                g("shot?file=trp_%s_%d&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=%d" % ((self.s.name[3:], k) + tuple(c) + tuple(t) + (fov,)))
            return
        if slow: pace(True)
        t0 = time.time()
        for i in range(n):
            if i % 8 == 0: g("time?hour=%.2f" % self.hour)
            if each: each(i)
            c = cam(i / max(n - 1, 1)) if callable(cam) else cam
            t = tgt(i / max(n - 1, 1)) if callable(tgt) else tgt
            self.s.n += 1
            r = g("shot?file=v_%s_%04d&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=%d" % ((self.s.name, self.s.n) + tuple(c) + tuple(t) + (fov,)), 120)
            if not r.startswith("saved"): print("  shot:", r.strip()[:100])
            if slow and i % 12 == 11:                 # keep the world's pace to the measured frame time
                spf = 0.7 * spf + 0.3 * (time.time() - t0) / (i + 1); pace(True)
        spf = 0.5 * spf + 0.5 * (time.time() - t0) / max(n, 1)
        if slow: pace(False)

    def done(self):
        pace(False)
        if not self.preview: self.s.encode()


def flight(name, hour, seconds, cams, tgts, fov=55, player=None, slow=True):
    """a camera flying through 'cams' looking along 'tgts' (both Catmull-Rom, eased)"""
    if player: park(*player)
    tk = Take(name, hour)
    tk.frames(int(FPS * seconds), lambda t: path(cams, ease(t)), lambda t: path(tgts, ease(t)), fov, slow=slow)
    tk.done()


# the warehouse's frame (PropHuntPuzzle: site and yaw), the cavern's (CrystalCavernPuzzle: centre, floor, turn)
WH, WH_YAW = (-1762.5, 600.5, -1554.952), -30.0
CAV, CAV_TURN = (-1490.0, 97.0, -1093.0), 40.0


def wh(x, y, z):
    a = math.radians(WH_YAW)
    return [WH[0] + math.cos(a) * x + math.sin(a) * z, WH[1] + y, WH[2] - math.sin(a) * x + math.cos(a) * z]


def cav(x, y, z):
    c, s = math.cos(math.radians(CAV_TURN)), math.sin(math.radians(CAV_TURN))
    return [CAV[0] + x * c + z * s, CAV[1] + y, CAV[2] - x * s + z * c]


PLAZA = (-705.0, -795.0)


# ------------------------------------------------------------------------------------------------ the shots

def s_bridge():
    # morning: in over the sea along the covered bridge to the isle, its mountain ahead
    flight("bridge", 9.5, 6.0, [(-332, 34, -683), (-363, 28, -697), (-394, 21, -712)],
           [(-470, 10, -750), (-500, 14, -770), (-540, 22, -800)], 50, player=(-388, -716))


def s_isle():
    # high over the plaza, out across the lowland to the mountain (from beyond the island's box its fog bank hides it)
    flight("isle", 10.5, 6.0, [(-620, 250, -735), (-690, 262, -785), (-760, 275, -835)],
           [(-1640, 250, -1420), (-1660, 255, -1430), (-1680, 262, -1440)], 50, player=(-700, -790))


def s_tree():
    # round The Tree on the plaza
    ring = lambda b, r, y: (PLAZA[0] + r * math.sin(math.radians(b)), y, PLAZA[1] + r * math.cos(math.radians(b)))
    cams = [ring(70, 100, 46), ring(30, 88, 48), ring(350, 84, 50), ring(318, 90, 54)]
    flight("tree", 11.0, 6.0, cams, [(PLAZA[0], 22, PLAZA[1])] * 4, 50, player=ring(20, 110, 0)[0::2])


def s_gondola():
    # the gondola's cabins climbing out of the plaza towards the mountain, the camera beside the line
    setv("WinterWalk.GondolaDriver.ForceOpen", "true"); time.sleep(4)
    a, b = find("Gondola Cabin 3"), find("Gondola Cabin 9")
    # a point on the line 160 m up from where the cabins are now, the camera 35 m to its side, a cabin passing it
    cabins = []
    for k in range(1, 16):
        p = find("Gondola Cabin %d" % k)
        if p: cabins.append((k, p))
    lo = min(cabins, key=lambda kp: kp[1][1])
    d = [b[0] - a[0], b[2] - a[2]]; dl = math.hypot(*d) or 1.0; d = [d[0] / dl, d[1] / dl]
    print("  cabins", [(k, [round(v) for v in p]) for k, p in cabins][:4])
    best = max(cabins, key=lambda kp: kp[1][1] if kp[1][1] < 120 else -1)      # a cabin out on the line, not in a station
    k, p = best
    cam = [p[0] - d[1] * 32 + d[0] * 40, p[1] + 6, p[2] + d[0] * 32 + d[1] * 40]
    park(cam[0] - d[1] * 8, cam[2] + d[0] * 8)
    tk = Take("gondola", 12.0)
    state = {"p": p}

    def follow(i):
        if i % 2 == 0:
            q = find("Gondola Cabin %d" % k)
            if q: state["p"] = q
    tk.frames(int(FPS * 6), cam, lambda t: [state["p"][0], state["p"][1] - 1.5, state["p"][2]], 48, each=follow, slow=True)
    tk.done()


def s_train():
    # a train leaving the north-west station, round the curve towards the camera
    setv("WinterWalk.TrainDriver.ForceOpen", "true"); time.sleep(3)
    cam = [-1505.0, 0.0, -848.0]
    cam[1] = (ground(cam[0], cam[2]) or 30.0) + 3.0
    park(-1490, -842)
    setv("WinterWalk.TrainDriver.TestThrottle", 1)
    t0 = time.time()
    while time.time() - t0 < 90:
        p = find("Train 1 Car 1")
        if p and math.hypot(p[0] - cam[0], p[2] - cam[2]) < 70: break
        time.sleep(0.5)
    tk = Take("train", 12.5)
    state = {"p": find("Train 1 Car 1")}

    def follow(i):
        if i % 2 == 0:
            q = find("Train 1 Car 1")
            if q: state["p"] = q
    tk.frames(int(FPS * 6), cam, lambda t: [state["p"][0], state["p"][1] + 1.2, state["p"][2]], 52, each=follow, slow=True)
    tk.done()


def s_mantrip():
    # a mantrip running through the mine, the camera behind it, the player riding (the mine's lamps follow the player)
    setv("WinterWalk.MineDriver.ForceOpen", "true"); time.sleep(2)
    print("  sit:", g("sit?path=" + "WinterIsle/Mine%20Trips/Mantrip%201/Seat%201").strip()[:80])
    time.sleep(2); g("render?awake=1")
    last = find("Mantrip 1"); t0 = time.time()
    while time.time() - t0 < 60:                       # until it is moving well, between stops
        time.sleep(1.0)
        p = find("Mantrip 1")
        if p and last and math.hypot(p[0] - last[0], p[2] - last[2]) > 8: break
        last = p
    tk = Take("mantrip", 12.0)
    state = {"p": find("Mantrip 1"), "d": (1.0, 0.0), "last": None}

    def follow(i):
        q = find("Mantrip 1")
        if q:
            if state["last"]:
                mv = (q[0] - state["last"][0], q[2] - state["last"][2]); m = math.hypot(*mv)
                if m > 0.05: state["d"] = (0.8 * state["d"][0] + 0.2 * mv[0] / m, 0.8 * state["d"][1] + 0.2 * mv[1] / m)
            state["last"] = q; state["p"] = q
    def cam(t):
        p, d = state["p"], state["d"]; n = math.hypot(*d) or 1.0
        return [p[0] - d[0] / n * 6.5, p[1] + 1.9, p[2] - d[1] / n * 6.5]
    def tgt(t):
        p, d = state["p"], state["d"]; n = math.hypot(*d) or 1.0
        return [p[0] + d[0] / n * 6.0, p[1] + 0.8, p[2] + d[1] / n * 6.0]
    tk.frames(int(FPS * 6), cam, tgt, 70, each=follow, slow=True)
    tk.done()
    g("sit?stand"); g("press?action=jump&ms=200")


def s_cavern():
    # round the Crystal Cavern's mound, the great crystals glowing
    p = cav(-30, 1.5, -14); park(p[0], p[2], p[1] + 0.2, 100, wait=4.0)
    tk = Take("cavern", 13.0)

    def cam(t):
        a = math.pi + 0.15 + t * 0.75 * math.pi; r = 21.0 - 2.0 * math.sin(t * math.pi)
        return cav(r * math.cos(a), 4.0 + 3.0 * t, r * math.sin(a))
    tk.frames(int(FPS * 6), cam, lambda t: cav(0.0, 12.0 + 6.0 * t, 0.0), 78, slow=True)
    tk.done()


def s_dinos():
    # a long-neck in its Christmas hat, wandering the snow near the plaza
    name = "Dino 0 Longneck"
    p = find(name)
    best = None
    for k in range(8):                                 # the dinosaur nearest the plaza, on low ground
        for nm in ("Dino %d Longneck" % k, "Dino %d Horned" % k, "Dino %d Plated" % k):
            q = find(nm)
            if q and q[1] < 25 and (best is None or math.hypot(q[0] - PLAZA[0], q[2] - PLAZA[1]) < math.hypot(best[1][0] - PLAZA[0], best[1][2] - PLAZA[1])):
                best = (nm, q)
    name, p = best or (name, p)
    print("  the dinosaur:", name, [round(v) for v in p])
    cam = [p[0] + 17.0, 0, p[2] + 9.0]; cam[1] = (ground(cam[0], cam[2]) or p[1]) + 1.6
    park(cam[0] + 10, cam[2] + 6)
    tk = Take("dinos", 14.5)
    state = {"p": p}

    def follow(i):
        if i % 2 == 0:
            q = find(name)
            if q: state["p"] = q
    tk.frames(int(FPS * 6), lambda t: [cam[0] - 4.0 * t, cam[1] + 0.6 * t, cam[2] - 2.0 * t], lambda t: [state["p"][0], state["p"][1] + 3.2, state["p"][2]], 56, each=follow, slow=True)
    tk.done()


def s_fight():
    # the Dino Fight Club in the mine's hall: Red Horn and Blue Plates charge
    club = find("Fight Ring") or [-1206.67, 30.0, -1328.32]
    hub = (-1200.0, -1310.0)
    out = [club[0] - hub[0], club[2] - hub[1]]; n = math.hypot(*out) or 1.0; out = [out[0] / n, out[1] / n]
    cam = [club[0] - out[0] * 8.5 + out[1] * 3.0, club[1] + 2.6, club[2] - out[1] * 8.5 - out[0] * 3.0]
    park(club[0] - out[0] * 14, club[2] - out[1] * 14, club[1] + 1.4)
    setv("WinterWalk.FightClub.Shift", 0)
    off, net = num("WinterWalk.DinoDriver.ClockOffset"), num("Mirror.NetworkTime.time")
    setv("WinterWalk.FightClub.Shift", "%.2f" % ((40.5 - ((net + off) % 60.0)) % 60.0))
    tk = Take("fight", 13.0)
    tk.frames(int(FPS * 8), lambda t: [cam[0] + out[1] * 1.5 * t, cam[1], cam[2] - out[0] * 1.5 * t], [club[0], club[1] + 1.4, club[2]], 60, slow=True)
    tk.done()


def s_airfield():
    # the airfield by the bridge: the hangar open, its planes, the strip
    setv("WinterWalk.PlaneDriver.ForceOpen", "true"); time.sleep(3)
    flight("airfield", 13.0, 6.0, [(-469, 15, -874), (-474, 14, -876), (-480, 13, -879)],
           [(-498, 11, -896), (-505, 11, -903), (-512, 11.5, -912)], 52, player=(-455, -858))


def s_summit():
    # the summit plateau: the prop hunt warehouse's front, its sign and wreath
    flight("summit", 15.0, 6.0, [wh(-26, 9, 78), wh(-12, 11, 66), wh(2, 12, 56)],
           [wh(0, 13, 25), wh(0, 13.5, 25), wh(0, 14, 25)], 54, player=wh(0, 0, 84)[0::2])


def s_warehouse():
    # inside the warehouse: down the middle of the floor towards the equipment bay and the back mezzanines
    p = wh(4, 1.7, 22); park(p[0], p[2], p[1], 0)
    tk = Take("warehouse", 13.0)
    tk.frames(int(FPS * 6), lambda t: wh(1.0, 2.6 + 1.6 * t, 19.5 - 15.0 * ease(t)), lambda t: wh(1.0 - 2.0 * t, 3.2, -22.0), 64, slow=True)
    tk.done()


def s_walk(): monster.walk()                       # (clips monster_walk...: from monster.py, slowed the same way)
def s_fire(): monster.fire()
def s_sea(): monster.sea()
def s_night(): monster.fire("night", 0.0, 8.0, False)


def bring_ashore():
    """the monster on the lowland now (after he has gone back to the sea, or before he has come)"""
    st = getv("WinterWalk.DinoDriver.MonsterState")
    if "making for the sea" in st or "going under" in st or "in the sea" in st:
        t0 = time.time()
        while time.time() - t0 < 120 and "away" not in getv("WinterWalk.DinoDriver.MonsterState").split(";")[0]:
            time.sleep(2)
    if monster.monster() is None or "away" in getv("WinterWalk.DinoDriver.MonsterState").split(";")[0]:
        setv("WinterWalk.DinoDriver.MonsterTestAshore", "true"); time.sleep(5)
    print("  monster:", getv("WinterWalk.DinoDriver.MonsterState")[:90])


def s_fly():
    # the monster, in his Santa suit, wings out, flying over the lowland: a long lens following him from the ground
    bring_ashore()
    m = monster.monster() or [-760.0, 20.0, -960.0]
    cam = [m[0] + 85.0, 0, m[2] + 60.0]; cam[1] = (ground(cam[0], cam[2]) or m[1]) + 3.0
    monster.hide_player(m, cam)
    setv("WinterWalk.DinoDriver.MonsterTestFly", "true"); time.sleep(1.5)
    tk = Take("fly", 13.5)
    state = {"m": monster.monster() or m, "aim": None}

    def follow(i):
        q = monster.monster()
        if q: state["m"] = q
    def tgt(t):
        want = [state["m"][0], state["m"][1] + 16.0, state["m"][2]]
        state["aim"] = want if state["aim"] is None else [a + (w - a) * 0.35 for a, w in zip(state["aim"], want)]
        return state["aim"]
    tk.frames(int(FPS * 9), cam, tgt, 34, each=follow, slow=True)
    tk.done()


def s_dusk():
    # dusk, the island's lights coming on: the monster on the lowland breathes fire
    bring_ashore()
    m = monster.monster() or [-760.0, 20.0, -960.0]
    best = None
    for b in range(0, 360, 30):                        # the lowest open ground 70 m off him: a camera looking up at him
        x, z = m[0] + 70.0 * math.sin(math.radians(b)), m[2] + 70.0 * math.cos(math.radians(b))
        y = ground(x, z)
        if y is None or y < 1.5: continue
        if best is None or y < best[1]: best = (x, y, z)
    cam = [best[0], best[1] + 2.5, best[2]] if best else [m[0] + 50.0, m[1] + 3.0, m[2] + 50.0]
    monster.hide_player(m, cam)
    g("time?hour=18.3"); time.sleep(1.0)
    tk = Take("dusk", 18.3)
    state = {"m": m, "aim": None}

    def each(i):
        if i == 8: setv("WinterWalk.DinoDriver.MonsterTestFire", "true")
        q = monster.monster()
        if q: state["m"] = q
    def tgt(t):
        want = [state["m"][0], state["m"][1] + 14.0, state["m"][2]]
        state["aim"] = want if state["aim"] is None else [a + (w - a) * 0.3 for a, w in zip(state["aim"], want)]
        return state["aim"]
    tk.frames(int(FPS * 9), cam, tgt, 56, each=each, slow=True)
    tk.done()


def s_mothra():
    # Mothra in her elf's costume, hanging over the plaza's south side, then a storm of golden scales
    setv("WinterWalk.DinoDriver.MothTestHere", "true"); time.sleep(6)
    q = None
    for _ in range(20):
        mm = re.search(r"at (-?\d+), (-?\d+), (-?\d+)", getv("WinterWalk.DinoDriver.MothState"))
        if mm: q = [float(mm.group(i)) for i in (1, 2, 3)]; break
        time.sleep(0.5)
    q = q or [-760.0, 70.0, -900.0]
    cam = [q[0] + 48.0, 0, q[2] + 40.0]; cam[1] = (ground(cam[0], cam[2]) or 10.0) + 2.0
    park(q[0] + 150.0, q[2] + 110.0)
    tk = Take("mothra", 14.0)
    state = {"q": q}

    def follow(i):
        mm = re.search(r"at (-?\d+), (-?\d+), (-?\d+)", getv("WinterWalk.DinoDriver.MothState"))
        if mm: state["q"] = [float(mm.group(k)) for k in (1, 2, 3)]
        if i == int(FPS * 2.5): setv("WinterWalk.DinoDriver.MothTestAttack", "true")
    tk.frames(int(FPS * 9), lambda t: [cam[0] - 6.0 * t, cam[1], cam[2] - 3.0 * t], lambda t: [state["q"][0], state["q"][1] - 6.0, state["q"][2]], 58, each=follow, slow=True)
    tk.done()


def s_cabin():
    # night: inside one of the hamlet's log cabins, the hearth and the tree lit
    hearth = find("Room Light Cabin Hamlet 2 Hearth FF8A3C 5.0 1.6") or [-740.65, 5.58, -841.36]
    lamp = find("Room Light Cabin Hamlet 2 FFC98A 7.0 1.7") or [-742.47, 6.83, -839.95]
    d = [hearth[0] - lamp[0], hearth[2] - lamp[2]]; n = math.hypot(*d) or 1.0; d = [d[0] / n, d[1] / n]
    park(lamp[0] - d[0] * 1.2, lamp[2] - d[1] * 1.2, lamp[1] - 0.4)
    tk = Take("cabin", 22.0)
    start = [lamp[0] - d[0] * 1.0 + d[1] * 0.4, lamp[1] - 0.3, lamp[2] - d[1] * 1.0 - d[0] * 0.4]
    tk.frames(int(FPS * 6), lambda t: [start[0] + d[0] * 0.9 * t, start[1] - 0.15 * t, start[2] + d[1] * 0.9 * t],
              [hearth[0], hearth[1] + 0.2, hearth[2]], 70, slow=True)
    tk.done()


def s_nightisle():
    # night over the plaza: the mountain strung like a Christmas tree, a firework flare going up
    park(-640, -760)
    tk = Take("nightisle", 19.3)

    def flare(i):
        if i == 6: g("flare?name=Plaza%20Fireworks%20Launcher&fire=1")
    tk.frames(int(FPS * 8), lambda t: path([(-575, 70, -705), (-600, 80, -730), (-628, 92, -752)], ease(t)),
              lambda t: path([(-900, 140, -950), (-1050, 220, -1080), (-1200, 300, -1200)], ease(t)), 52, each=flare, slow=True)
    tk.done()


SHOTS = ["bridge", "isle", "tree", "gondola", "train", "mantrip", "cavern", "dinos", "fight", "sea", "airfield", "summit",
         "warehouse", "walk", "fire", "fly", "mothra", "cabin", "nightisle", "dusk"]
CLIP_OF = {"walk": "monster_walk", "fire": "monster_fire", "sea": "monster_sea", "night": "monster_night"}


# ------------------------------------------------------------------------------------------------ the cut

# The menu theme runs at 96 bpm (a beat every 0.625 s; its strongest hits fall on every fourth beat from 1.586 s), found
# from its onsets. Starting it MUSIC_START into the track puts a bar line (2.5 s) at every multiple of 2.5 s of the
# trailer, so cuts on multiples of 1.25 s land on the beat and 75 s ends on a bar.
MUSIC_START, BAR = 1.586, 2.5
LENGTH = 75.0
# (clip, its in-point in seconds, length in seconds): the cut, in order
EDIT = [
    ("bridge", 0.5, 5.0), ("isle", 0.5, 5.0),                                  # the quiet start of the theme
    ("tree", 1.0, 3.75), ("gondola", 2.0, 2.5), ("train", 2.25, 3.75), ("mantrip", 3.0, 2.5), ("cavern", 0.9, 5.0),
    ("dinos", 0.9, 5.0), ("monster_sea", 10.0, 5.0),            # the fight club is an easter egg: not shown
    ("airfield", 2.0, 2.5), ("summit", 1.5, 3.75), ("warehouse", 0.9, 5.0),
    ("monster_walk", 3.5, 3.75), ("monster_fire", 4.0, 3.75), ("mothra", 4.5, 3.75), ("fly", 4.5, 3.75),
    ("cabin", 1.5, 2.5), ("dusk", 1.0, 3.75), ("nightisle", 2.95, 5.0),
]
NAME = "big-christmas-walk-trailer-2"


def assemble():
    total = sum(d for _, _, d in EDIT)
    if abs(total - LENGTH) > 0.01: raise SystemExit("the cut is %.2f s, not %.0f" % (total, LENGTH))
    t = 0.0
    for clip, i, d in EDIT:
        if abs((t / 1.25) - round(t / 1.25)) > 1e-6: print("  (off the beat: %s at %.3f s)" % (clip, t))
        t += d
    inputs, parts = [], []
    for k, (clip, i, d) in enumerate(EDIT):
        f = os.path.join(CLIPS, clip + ".mp4")
        if not os.path.exists(f): raise SystemExit("no clip " + f)
        inputs += ["-i", f]
        parts.append("[%d:v]trim=start=%.4f:duration=%.4f,setpts=PTS-STARTPTS,fps=%d[v%d]" % (k, i, d, FPS, k))
    n = len(EDIT)
    chain = ";".join(parts) + ";" + "".join("[v%d]" % k for k in range(n)) + "concat=n=%d:v=1:a=0," % n
    chain += "fade=t=in:st=0:d=1.0,fade=t=out:st=%.3f:d=2.0,format=yuv420p[v]" % (LENGTH - 2.0)
    chain += ";[%d:a]atrim=start=%.3f:duration=%.3f,asetpts=PTS-STARTPTS,afade=t=out:st=%.3f:d=2.5[a]" % (n, MUSIC_START, LENGTH, LENGTH - 2.5)
    inputs += ["-i", MUSIC]
    master = os.path.join(OUT, NAME + "-master.mp4")
    run = lambda extra, out: subprocess.run([FFMPEG, "-hide_banner", "-loglevel", "error", "-stats", "-y"] + inputs + ["-filter_complex", chain, "-map", "[v]", "-map", "[a]"] + extra + [out], check=True)
    run(["-c:v", "libx264", "-preset", "slow", "-crf", "16", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart"], master)
    print("master:", master, "%.1f MB" % (os.path.getsize(master) / 1e6))
    # the shared ones from the master: 1080p held under 14 MB (two passes at a fixed rate), and 720p
    v1080 = os.path.join(OUT, NAME + ".mp4")
    kbps = int((13.6 * 8 * 1000) / LENGTH - 160)
    common = [FFMPEG, "-hide_banner", "-loglevel", "error", "-stats", "-y", "-i", master, "-c:v", "libx264", "-preset", "slow", "-b:v", "%dk" % kbps, "-pix_fmt", "yuv420p"]
    passlog = os.path.join(OUT, "x264pass")
    subprocess.run(common + ["-pass", "1", "-passlogfile", passlog, "-an", "-f", "mp4", os.devnull], check=True)
    subprocess.run(common + ["-pass", "2", "-passlogfile", passlog, "-c:a", "aac", "-b:a", "160k", "-movflags", "+faststart", v1080], check=True)
    v720 = os.path.join(OUT, NAME + "-720p.mp4")
    subprocess.run([FFMPEG, "-hide_banner", "-loglevel", "error", "-stats", "-y", "-i", master, "-vf", "scale=1280:720:flags=lanczos", "-c:v", "libx264", "-preset", "slow", "-crf", "27", "-maxrate", "900k", "-bufsize", "1800k",
                    "-c:a", "aac", "-b:a", "128k", "-movflags", "+faststart", v720], check=True)
    for f in glob.glob(passlog + "*"): os.remove(f)
    print("1080p: %.1f MB, 720p: %.1f MB" % (os.path.getsize(v1080) / 1e6, os.path.getsize(v720) / 1e6))


def sheet(clip, every=0.5):
    """a contact sheet of a clip, a frame every 'every' seconds, numbered (for choosing in-points)"""
    f = os.path.join(CLIPS, clip + ".mp4"); out = os.path.join(OUT, "sheet_" + clip + ".jpg")
    subprocess.run([FFMPEG, "-hide_banner", "-loglevel", "error", "-y", "-i", f, "-vf",
                    (r"fps=%.3f,scale=384:216,drawtext=text='%%{pts\:hms}':x=4:y=4:fontsize=18:fontcolor=yellow,tile=6x3") % (1.0 / every),
                    "-frames:v", "1", "-update", "1", out], check=True)
    print(out)


PREVIEW = False

if __name__ == "__main__":
    args = sys.argv[1:]
    if not args or args[0] == "list":
        for s in SHOTS: print(s, "(have)" if os.path.exists(os.path.join(CLIPS, CLIP_OF.get(s, s) + ".mp4")) else "")
        raise SystemExit
    if args[0] == "assemble":
        assemble(); raise SystemExit
    if args[0] == "sheet":
        for c in args[1:]: sheet(c)
        raise SystemExit
    PREVIEW = args[0] == "preview"
    names = args[1:] or [s for s in SHOTS if not os.path.exists(os.path.join(CLIPS, CLIP_OF.get(s, s) + ".mp4"))]
    g("active?name=GameOverlay&on=0"); g("render?quality=4"); g("render?awake=1")
    setv("WinterWalk.WeatherDriver.ForceBlizzard", 0)
    try:
        for n in names:
            print("==", n); t0 = time.time()
            try:
                globals()["s_" + n]()
            except Exception as e:
                print("  FAILED:", type(e).__name__, e)
            finally:
                pace(False)
            print("  (%.0f s)" % (time.time() - t0))
    finally:
        pace(False)
        setv("WinterWalk.WeatherDriver.ForceBlizzard", -1)
        g("active?name=GameOverlay&on=1")
