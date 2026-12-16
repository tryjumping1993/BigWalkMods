"""Big Christmas Walk: the third trailer (2026-12-16; the user: "Cut an updated trailer for the mod, keeping Cast Iron Pizza
and Mothra/Godzilla hidden"). Filmed in real time inside the running game (bwm.ps1 play): the companion moves a camera of its
own along a path, or with a moving thing (follow?path=...), and grabs its picture at 1080p, 30 a second, whether or not the
game's window is in front. So players walk, ski and fly at their real pace, which cut.py's slowed screenshots could not show.

  python tools/trailer/film.py list                 the shots, and which have a clip
  python tools/trailer/film.py shoot [name ...]     films those (no names: every shot without a clip)
  python tools/trailer/film.py sheet name ...       a contact sheet of a clip, two frames a second
  python tools/trailer/film.py assemble             the trailer from the clips, on the menu theme (EDIT below)

Kept out of it, in the world and not just out of frame (secrets()): the monster and Mothra (MonsterOff, MothOff: start the
game fresh and film at once, he comes six minutes into a walk), Cast Iron Pizza, its terrace's disc golf and the teleporter
booths that name it. The Dino Fight Club is an easter egg and is not filmed either.

The snow: one storm at the weather's quick pace first (fresh()), so the lowland is white and the firs are loaded; the test save's
snow is put back to the authored winter at the end. Clips: Z:\\Temp\\claude\\BigWalkMods\\trailer3\\clips.
"""
import glob, math, os, re, subprocess, sys, threading, time
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.dirname(os.path.dirname(HERE))
sys.path.insert(0, os.path.join(REPO, "tools", "record"))
from client import g, setv, getv                    # noqa: E402

OUT = r"Z:\Temp\claude\BigWalkMods\trailer3"
CLIPS = os.path.join(OUT, "clips")
FFMPEG = r"Z:\Tools\ffmpeg\ffmpeg-9.0.1-essentials_build\bin\ffmpeg.exe"
MUSIC = r"Z:\Temp\claude\BigWalkMods\audio\menu-theme.wav"
FPS, W, H = 30, 1920, 1080
WW = "WinterWalk."


# ------------------------------------------------------------------------------------------------ the world

def ground(x, z, fallback=10.0):
    m = re.search(r"ground: (-?[0-9.]+)", g("ground?x=%.2f&z=%.2f&all=1" % (x, z)))
    return float(m.group(1)) if m else fallback


def find(name):
    for row in g("find?name=%s&max=40" % name.replace(" ", "%20")).splitlines():
        if " | " in row and row.split(" | ")[0].split("/")[-1] == name:
            return [float(v) for v in row.split(" | ")[1].split(",")[:3]]
    return None


def stand():
    for _ in range(5):
        if "isSittingLocal=False" in g("player"): return
        g("press?action=jump&ms=200"); time.sleep(1.4)
    print("  (the player did not stand up)")


def park(x, z, y=None, yaw=0, wait=3.5, up=False):
    if y is None: y = ground(x, z) + 1.2
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (x, y, z, yaw)); time.sleep(wait)
    if up: stand()
    g("render?awake=1")


def me(on):
    """this PC's player drawn whole, as the others see them (their gear stays the drivers' own: OtherGear.TestSelf draws only
    gear that was picked up, so skis put on by SkiDriver.Gear would be gone)"""
    setv(WW + "SnowCoat.TestSelf", "true" if on else "false")


def facing():
    m = re.search(r"camera: .*? facing (-?[0-9.]+), (-?[0-9.]+), (-?[0-9.]+)", g("status"))
    return math.degrees(math.atan2(float(m.group(1)), float(m.group(3)))) if m else 0.0


def face(yaw):
    """the player's view turned to a heading with the look stick (read back each time), so their head faces that way"""
    sign = 1
    for _ in range(7):
        off = (yaw - facing() + 180) % 360 - 180
        if abs(off) < 7: break
        ms = max(90, min(2400, int(abs(off) / 40.0 * 1000)))
        g("press?action=stickLookX&value=%d&ms=%d" % (sign if off > 0 else -sign, ms)); time.sleep(0.25)
        after = (yaw - facing() + 180) % 360 - 180
        if abs(after) > abs(off) + 3: sign = -sign
    return facing()


def hold(item, x, z, yaw):
    """a thing really in the hands (or on the feet), picked up with the game's own action (WornGear's test switches), what was held
    before let go: worn by the drivers' own test switches, the hands that hold it hung empty. At (x, z), facing yaw."""
    park(x, z, yaw=yaw, up=True)
    setv(WW + "WornGear.TestDrop", "true"); time.sleep(0.8)
    at = find(item)
    if not at: print("   no", item); return False
    a = math.radians(yaw); lx, lz = x + math.sin(a) * 0.9, z + math.cos(a) * 0.9; ly = ground(lx, lz) + 0.25
    g("move?name=VanillaItem&nx=%.2f&ny=%.2f&nz=%.2f&x=%.2f&y=%.2f&z=%.2f" % (at[0], at[1], at[2], lx, ly, lz)); time.sleep(0.3)
    for c, v in zip("XYZ", (lx, ly, lz)): setv(WW + "WornGear.TestHold" + c, v)
    setv(WW + "WornGear.TestHold", "true"); time.sleep(1.2)
    print("   hold:", getv(WW + "WornGear.State")[:110])
    return True


HIDE = ["CastIronPizza", "SummitDiscGolf"]
HIDE_PREFIX = ["Landing Teleporter", "Plaza Teleporter"]


def secrets():
    setv(WW + "DinoDriver.MonsterOff", "true"); setv(WW + "DinoDriver.MothOff", "true")
    a, b = getv(WW + "DinoDriver.MonsterState"), getv(WW + "DinoDriver.MothState")
    if "away" not in a or "away" not in b: raise SystemExit("a monster is about: %s / %s" % (a[:80], b[:80]))
    for n in HIDE: print("  hide", n, g("active?name=%s&on=0" % n).strip()[:80])
    for n in HIDE_PREFIX: print("  hide", n, g("active?prefix=%s&on=0" % n.replace(" ", "%20")).strip()[:80])


def fresh(seconds=14):
    C = WW + "SnowClimate."
    setv(C + "TestReset", "true"); time.sleep(2)
    setv(C + "Rate", 30); setv(WW + "WeatherDriver.ForceBlizzard", 1); time.sleep(seconds)
    setv(WW + "WeatherDriver.ForceBlizzard", 0); setv(C + "Rate", 0); time.sleep(6)
    print("  snow:", getv(C + "State")[:140])


# ------------------------------------------------------------------------------------------------ the camera

def num(v): return ",".join("%.3f" % x for x in v)


def film(name, hour, secs, keys, fov=50, ease=0.35, during=None, before=1.0, **kw):
    """keys: [(camera, target), ...]; kw: track, rel, aim, frame, soft (the companion's follow?path=). during() runs beside the film."""
    g("time?hour=%.2f" % hour)
    q = "follow?on=1&fov=%d&secs=%.2f&ease=%.2f&path=%s" % (fov, secs, ease, ";".join(num(tuple(c) + tuple(t)) for c, t in keys))
    q += "".join("&%s=%s" % (k, str(v).replace(" ", "%20")) for k, v in kw.items())
    r = g(q).strip()
    if r.startswith("ERR"): raise RuntimeError(r)
    time.sleep(before)
    g("time?hour=%.2f" % hour)
    raw = os.path.join(OUT, name + ".raw")
    r = g("grab?on=1&file=%s&w=%d&h=%d&fps=%d" % (raw, W, H, FPS)).strip()
    if not r.startswith("grabbing"): raise RuntimeError(r)
    th = threading.Thread(target=during) if during else None
    if th: th.start()
    time.sleep(secs + 0.15)
    print("  " + g("grab?on=0", 120).strip()[:60])
    if th: th.join()
    g("follow?on=0")
    encode(name, raw, secs)


def encode(name, raw, secs):
    os.makedirs(CLIPS, exist_ok=True)
    times = np.array([int(v) / 1000.0 for v in open(raw + ".times").read().split()])
    size = W * H * 4
    n = min(len(times), os.path.getsize(raw) // size)
    gaps = np.diff(times[:n]) * 1000
    print("  %s: %d frames in %.1f s, the longest gap %.0f ms, %d over 45 ms" % (name, n, times[n - 1] - times[0], gaps.max(), (gaps > 45).sum()))
    frames = np.memmap(raw, np.uint8, "r", shape=(n, H, W, 4))
    out = os.path.join(CLIPS, name + ".mp4")
    enc = subprocess.Popen([FFMPEG, "-y", "-v", "error", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", "%dx%d" % (W, H), "-r", str(FPS), "-i", "-",
                            "-vf", "vflip", "-c:v", "libx264", "-preset", "medium", "-crf", "13", "-pix_fmt", "yuv420p", out], stdin=subprocess.PIPE)
    for k in range(int(min(secs, times[n - 1] - times[0]) * FPS)):
        enc.stdin.write(frames[int(np.argmin(np.abs(times[:n] - (times[0] + k / FPS))))].tobytes())
    enc.stdin.close(); enc.wait()
    del frames
    os.remove(raw); os.remove(raw + ".times")
    sheet(name)


def sheet(name, every=0.5):
    src = os.path.join(CLIPS, name + ".mp4")
    subprocess.run([FFMPEG, "-v", "error", "-y", "-i", src, "-vf", "fps=%.3f,scale=480:270,tile=4x4" % (1 / every), "-frames:v", "1", "-update", "1",
                    os.path.join(OUT, "sheet_" + name + ".jpg")], check=True)


def ring(c, b, r, y): return (c[0] + r * math.sin(math.radians(b)), y, c[1] + r * math.cos(math.radians(b)))


WH, WH_YAW = (-1762.5, 600.5, -1554.952), -30.0      # the warehouse's frame (PropHuntPuzzle), the cavern's (CrystalCavernPuzzle)
CAV, CAV_TURN = (-1490.0, 97.0, -1093.0), 40.0


def wh(x, y, z):
    a = math.radians(WH_YAW)
    return (WH[0] + math.cos(a) * x + math.sin(a) * z, WH[1] + y, WH[2] - math.sin(a) * x + math.cos(a) * z)


def cav(x, y, z):
    c, s = math.cos(math.radians(CAV_TURN)), math.sin(math.radians(CAV_TURN))
    return (CAV[0] + x * c + z * s, CAV[1] + y, CAV[2] - x * s + z * c)


PLAZA = (-705.0, -795.0)


# ------------------------------------------------------------------------------------------------ the shots

def s_bridge():
    park(-388, -716)
    film("bridge", 8.6, 7, [((-332, 30, -683), (-470, 12, -750)), ((-363, 25, -697), (-500, 16, -770)), ((-394, 19, -712), (-540, 24, -800))])


def s_isle():
    park(-700, -790)
    film("isle", 9.5, 7, [((-455, 95, -640), (-1400, 120, -1230)), ((-590, 135, -730), (-1500, 170, -1300)), ((-730, 185, -825), (-1620, 230, -1400))])


def s_prints():
    # a player walking through fresh powder, flakes coming down, the prints behind them
    x, z, yaw = -728.0, -884.0, 240
    park(x, z, yaw=yaw, up=True); me(True)
    film("prints", 9.0, 7, [((1.9, 0.9, 2.9), (0.0, -0.45, -0.9)), ((1.2, 1.2, 3.3), (0.0, -0.5, -1.2))], fov=52, track="me", rel=1, soft=0.25,
         during=lambda: g("press?action=moveY&ms=7200"))
    me(False)


def away(x, z, within, but=()):
    """the wandering dinosaurs near (x, z) set down by the lake instead, out of the picture"""
    D = WW + "DinoDriver."
    for k, kind in enumerate(("Longneck", "Plated", "Longneck", "Horned", "Plated", "Longneck", "Horned", "Plated")):
        p = find("Dino %d %s" % (k, kind))
        if k in but or not p or math.hypot(p[0] - x, p[2] - z) > within: continue
        setv(D + "TestPlaceX", -746.0); setv(D + "TestPlaceZ", -930.0 + 8 * k); setv(D + "TestPlaceYaw", 0); setv(D + "TestPlace", k); time.sleep(1.2)
        print("   moved dinosaur", k)


FIR = (-735.4, -1219.5)      # (standing alone on level ground; once brushed past it has dropped its snow: --fresh before another take)


def s_firs():
    # past a fir, its boughs giving way round the walker and swinging back
    x, z = FIR
    setv(WW + "TreeSway.EyeClip", 0)
    away(x, z, 70)
    park(x + 1.0, z - 3.8, yaw=0, up=True); time.sleep(3); park(x + 1.0, z - 3.8, yaw=0, up=True, wait=1.0); me(True)
    gy = ground(x + 6.2, z + 0.6)
    film("firs", 12.5, 5.5, [((x + 6.2, gy + 1.4, z - 0.2), (x + 0.8, gy + 1.5, z - 0.5)), ((x + 5.6, gy + 1.3, z + 1.3), (x + 0.8, gy + 1.1, z + 1.0))], fov=50,
         during=lambda: (time.sleep(0.4), g("press?action=moveY&ms=4300")))
    me(False); setv(WW + "TreeSway.EyeClip", 0.5)


def s_tree():
    park(*ring(PLAZA, 20, 75, 0)[0::2])
    film("tree", 10.5, 7, [(ring(PLAZA, b, r, y), (PLAZA[0], 17, PLAZA[1])) for b, r, y in ((62, 62, 27), (38, 56, 25), (14, 52, 24))])


def puzzle(name, hour, keys, fov=52, secs=5, start=False, clip=None, during=None):
    g("teleport?puzzle=" + name); time.sleep(4); g("render?awake=1")
    if start: print("  ", g("puzzle?name=%s&do=start" % name).strip()[:80]); time.sleep(1.5)
    film(clip or name.lower(), hour, secs, keys, fov=fov, during=during)
    if start: g("puzzle?name=%s&do=stop" % name)


def s_maze():
    c = (-753.0, 11.0, -1251.0)
    puzzle("WhiteoutMaze", 9.5, [((c[0] - 24, c[1] + 11, c[2] - 26), (c[0], c[1] + 2, c[2])), ((c[0] - 10, c[1] + 9, c[2] - 27), (c[0] + 2, c[1] + 2, c[2]))], clip="maze")


def s_tower():
    c = (-1160.0, 96.5, -980.0)
    puzzle("BlizzardWalk", 15.5, [((c[0] - 22, c[1] + 13, c[2] - 24), (c[0], c[1] + 5, c[2])), ((c[0] - 12, c[1] + 15, c[2] - 27), (c[0], c[1] + 5, c[2]))], clip="tower")


def s_ice():
    c = (-843.0, 10.0, -1089.0)
    puzzle("ThinIce", 14.5, [((c[0] + 17, c[1] + 10, c[2] + 15), (c[0], c[1] + 1.5, c[2])), ((c[0] + 9, c[1] + 9, c[2] + 19), (c[0], c[1] + 1.5, c[2]))], clip="ice")


def s_lit():
    c = (-789.0, 10.5, -1410.0)
    puzzle("LightTheTree", 20.6, [((c[0] - 13, c[1] + 2.4, c[2] - 13), (c[0], c[1] + 4.4, c[2])), ((c[0] - 5, c[1] + 2.0, c[2] - 14), (c[0], c[1] + 4.8, c[2]))], clip="lit", start=True,
           during=lambda: (time.sleep(1.6), g("puzzle?name=LightTheTree&do=win")))


def s_dinos():
    # two of the dinosaurs on the open snow by the airfield
    D = WW + "DinoDriver."
    park(-560, -868); g("active?name=Airfield%20Marks&on=0")      # (the strip's marks stand proud of fresh snow like planks)
    for k, x, z, yaw in ((0, -575.0, -887.0, 75), (3, -562.0, -893.0, 40)):
        setv(D + "TestPlaceX", x); setv(D + "TestPlaceZ", z); setv(D + "TestPlaceYaw", yaw); setv(D + "TestPlace", k); time.sleep(1.2)
    setv(D + "TestActDino", 0); setv(D + "TestAct", 2)
    y = ground(-560, -875)
    film("dinos", 9.2, 7, [((-560.5, y + 1.2, -878), (-571, y + 3.2, -889)), ((-564.5, y + 1.5, -876.5), (-570.5, y + 3.0, -889.5))], fov=56)
    setv(D + "TestActDino", -1); g("active?name=Airfield%20Marks&on=1")


def s_ride():
    # a player riding the three-horned one
    D = WW + "DinoDriver."
    park(-600, -884); away(-590, -890, 90, but=(0, 3)); park(-600, -884); g("active?name=Airfield%20Marks&on=0")
    setv(D + "TestPlaceX", -610.0); setv(D + "TestPlaceZ", -899.0); setv(D + "TestPlaceYaw", 70); setv(D + "TestPlace", 3); time.sleep(1.5)
    setv(D + "TestPlaceX", -576.0); setv(D + "TestPlaceZ", -868.0); setv(D + "TestPlaceYaw", 200); setv(D + "TestPlace", 0); time.sleep(1.2)      # (a long-neck looking on from the far side)
    me(True); setv(D + "TestRide", 3); time.sleep(2.5)
    print("  ", getv(D + "RideState")[:120])
    setv(D + "TestRideStick", 1.0); time.sleep(1.0)
    film("ride", 9.5, 7, [((5.5, 0.4, 6.5), (0, -0.3, 0.5)), ((7.5, 0.6, 1.0), (0, -0.3, 0.8))], track="me", rel=1, soft=0.25, fov=52)
    setv(D + "TestRideStick", 0); time.sleep(0.5); g("press?action=jump&ms=200"); time.sleep(1.5); me(False); g("active?name=Airfield%20Marks&on=1")


def s_gondola():
    setv(WW + "GondolaDriver.ForceOpen", "true"); time.sleep(3)
    cabins = [(k, p) for k in range(1, 16) for p in [find("Gondola Cabin %d" % k)] if p]
    time.sleep(2)
    k, p = min(cabins, key=lambda kp: abs(kp[1][1] - 130))      # a cabin out on the line
    park(p[0] + 15, p[2] + 15)
    film("gondola", 15.8, 7, [((9, 3.5, -13), (0, -0.5, 4)), ((12, 2.0, -3), (0, -0.5, 4))], track="Gondola Cabin %d" % k, rel=1, soft=0.3, fov=55)


def s_ski():
    S = WW + "SkiDriver."
    x, z = -1610.0, -1460.0
    setv(S + "Gear", 0)
    park(x, z, ground(x, z, 600) + 1.5, 77, up=True); me(True)
    setv(S + "Straight", "true"); setv(S + "OffPisteSeconds", 600); setv(S + "Gear", 1); time.sleep(1.5)
    setv(S + "TestWeavePeriod", 2.6)
    def go(): g("press?action=moveY&value=1&ms=1500"); setv(S + "TestWeave", 28)
    film("ski", 9.5, 12, [((-1.2, 3.4, -5.4), (0, -0.6, 1.5)), ((2.2, 3.0, -5.0), (0, -0.6, 1.5)), ((-1.6, 3.2, -5.2), (0, -0.6, 1.5))], track="me", rel=1, soft=0.03, fov=58, ease=0.1, during=go)
    print("  ", getv(S + "State")[:120], "|", getv(WW + "SnowSpray.State")[:100])
    setv(S + "TestWeave", 0); setv(S + "Gear", 0); setv(S + "Straight", "false"); setv(S + "OffPisteSeconds", 20); me(False)


def s_skifront():
    # the same run from ahead of the skier, looking back up the mountain (ahead is downhill: the camera stays over the slope).
    # A pair of skis really picked up (2026-12-16: worn by a test switch, the skier's hands hung empty)
    S = WW + "SkiDriver."
    x, z = -1610.0, -1460.0
    setv(S + "Gear", 0)
    if not hold("Skis 105", x, z, 77): return
    print("  ", getv(S + "State")[:100]); me(True)
    setv(S + "Straight", "true"); time.sleep(0.5)
    setv(S + "TestWeavePeriod", 2.6)
    def go(): g("press?action=moveY&value=1&ms=1500"); setv(S + "TestWeave", 30)
    film("skifront", 9.5, 12, [((2.1, -0.35, 5.0), (0, -0.15, 0)), ((-2.0, -0.45, 4.6), (0, -0.15, 0)), ((1.9, -0.4, 4.4), (0, -0.15, 0))], track="me", rel=1, soft=0.03, fov=54, ease=0.1, during=go)
    print("  ", getv(S + "State")[:120], "|", getv(WW + "GearFit.State"))
    setv(S + "TestWeave", 0); setv(S + "Straight", "false"); me(False)


def s_train():
    # a train passing on the open line west of the plaza, the camera beside the track, the mountain behind it
    setv(WW + "TrainDriver.ForceOpen", "true"); time.sleep(1)
    at = (-938.0, -802.0); cam = [at[0] + 5.5, 0, at[1] + 6.5]; cam[1] = max(ground(cam[0], cam[2]), 12.8) + 1.5
    park(at[0] + 12, at[1] + 15)
    setv(WW + "TrainDriver.TestThrottle", 1); time.sleep(0.5); setv(WW + "TrainDriver.TestThrottle", 2)
    was, t0 = {}, time.time()
    while time.time() - t0 < 420:
        for k in (1, 2):
            q = find("Train %d Car 1" % k)
            if not q: continue
            d = math.hypot(q[0] - at[0], q[2] - at[1])
            if 22 < d < 52 and was.get(k, 0) - d > 0.8:
                film("train", 10.0, 8, [(cam, (0, 1.0, 2)), ((cam[0], cam[1] + 0.8, cam[2]), (0, 1.0, 2))], track="Train %d Car 1" % k, aim=1, soft=0.2, fov=58, before=0.2)
                return
            was[k] = d
        time.sleep(0.2)
        if int(time.time() - t0) % 20 == 0: setv(WW + "TrainDriver.TestThrottle", 1 + int(time.time() - t0) // 20 % 2); time.sleep(0.9)
    print("   no train came by", was)


def mine_line():
    """the mantrips' round as the island's build wrote it: (x, z, in the open, a stop) about every two metres"""
    out = []
    for row in open(os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.mineline")):
        w = row.split()
        if len(w) == 5 and w[0][0] not in "#L": out.append((float(w[0]), float(w[2]), w[3] == "0", w[4] != "0"))
    return out


def s_mantrip():
    # a rider in a mantrip's front row, seen from its nose: out of the tunnel's dark into a station's daylight
    setv(WW + "MineDriver.ForceOpen", "true"); time.sleep(2)
    print("  sit:", g("sit?path=WinterIsle/Mine%20Trips/Mantrip%201/Seat%203").strip()[:80]); time.sleep(2); g("render?awake=1"); me(True); time.sleep(0.8)
    line = mine_line(); n = len(line)
    def at(p): return min(range(n), key=lambda i: (line[i][0] - p[0]) ** 2 + (line[i][1] - p[2]) ** 2)
    last = find("Mantrip 1"); faced = False; t0 = time.time()
    while time.time() - t0 < 300:
        time.sleep(0.35); p = find("Mantrip 1"); i = at(p); still = math.hypot(p[0] - last[0], p[2] - last[2]) < 0.05; last = p
        if still and not faced:
            a, b = line[(i - 2) % n], line[(i + 2) % n]
            print("   facing", round(face(math.degrees(math.atan2(b[0] - a[0], b[1] - a[1]))))); faced = True; continue
        ahead = 0.0; j = i                      # metres to the next stop
        while ahead < 200:
            k = (j + 1) % n; ahead += math.hypot(line[k][0] - line[j][0], line[k][1] - line[j][1]); j = k
            if line[j][3]: break
        if faced and not still and line[j][2] and line[j][3] and 62 < ahead < 92: break
    film("mantrip", 12, 9, [((0.2, 1.5, 3.2), (-0.3, 0.95, 0.2)), ((0.35, 1.45, 2.9), (-0.32, 0.95, 0.2))], track="Mantrip 1", rel=1, soft=0.04, fov=58, before=0.05)
    me(False); g("sit?stand"); g("press?action=jump&ms=200")


def s_cavern():
    p = cav(-30, 1.5, -14); park(p[0], p[2], p[1] + 0.2, 100, wait=4)
    keys = []
    for t in (0, 0.33, 0.67, 1):
        a = math.pi + 0.15 + t * 0.6 * math.pi; r = 22.0 - 2 * math.sin(t * math.pi)
        keys.append((cav(r * math.cos(a), 4 + 3 * t, r * math.sin(a)), cav(0, 10 + 4 * t, 0)))
    film("cavern", 13, 7, keys, fov=74)


def s_plane():
    P = WW + "PlaneDriver."
    setv(P + "ForceOpen", "true"); time.sleep(1)
    s = find("Plane Stand 5"); park(s[0] + 3, s[2] + 1, s[1] + 1, 250, up=True); me(True)
    setv(P + "TestPitch", 0); setv(P + "TestYaw", 340); setv(P + "TestThrottle", 0); setv(P + "TestBoard", "true"); time.sleep(2)
    setv(P + "TestThrottle", 0.25)
    for _ in range(60):                               # out to the strip's middle line (through -530, -870, heading 70), then west along it
        time.sleep(0.25); m = re.search(r"position \((-?[0-9.]+), (-?[0-9.]+), (-?[0-9.]+)", g("player")); x, z = float(m.group(1)), float(m.group(3))
        if (x + 530) * 0.342 - (z + 870) * 0.94 < 9: break
    setv(P + "TestYaw", 250); time.sleep(3.0); print("  ", getv(P + "State")[:140])
    def fly(): setv(P + "TestThrottle", 1); time.sleep(3.0); setv(P + "TestPitch", 13)
    film("plane", 9.3, 12, [((6, 1.0, 9), (0, 0, 0)), ((9, 1.2, 1), (0, 0.2, 0)), ((6, 2.6, -11), (0, 0.6, 4))], track="me", rel=1, soft=0.04, fov=55, during=fly, ease=0.1, before=0.1)
    print("  ", getv(P + "State")[:140])
    setv(P + "TestThrottle", 0); setv(P + "TestYaw", "NaN"); setv(P + "TestPitch", "NaN"); g("press?action=jump&ms=200"); time.sleep(1); me(False)


def s_jetpack():
    J = WW + "JetpackDriver."
    setv(WW + "Unlocks.ForceAll", "true")
    park(-640, -860, yaw=250, up=True); me(True)
    setv(J + "Worn", "true"); time.sleep(1.0)
    def fly(): g("press?action=jump&ms=150"); setv(J + "TestFire", "true"); time.sleep(1.5); setv(J + "TestStick", 1)
    film("jetpack", 9.2, 9, [((2.2, 0.5, -3.1), (0, 0.25, 0.8)), ((1.7, 0.4, -3.2), (0, 0.3, 0.8)), ((-1.9, 1.2, -3.6), (0, 0.3, 1.6))], track="me", rel=1, frame="yaw", soft=0.04, fov=56, during=fly)
    setv(J + "TestStick", 0); setv(J + "TestFire", "false"); time.sleep(3); setv(J + "Worn", "false"); me(False)


def s_hookshot():
    # really held, and fired with the game's own use (2026-12-16: fired by a test switch, the beam came out of empty hands)
    K = WW + "HookshotDriver."
    setv(WW + "Unlocks.ForceAll", "true"); setv(WW + "PlaneDriver.ForceOpen", "true")
    x, z, aim = -545.0, -880.0, (-519.0, 16.5, -917.0)      # up over the hangar's eave onto its roof
    if not hold("Hookshot 1", x, z, 145): return
    print("  ", getv(K + "State")[:80]); me(True)
    for a, v in zip("XYZ", aim): setv(K + "Test" + a, v)
    film("hookshot", 9.2, 5, [((1.9, 0.75, -3.4), (0, 0.45, 5)), ((2.4, 1.6, -5.0), (0, 0.5, 4))], track="me", rel=1, frame="yaw", soft=0.04, fov=60,
         during=lambda: (time.sleep(1.2), g("press?action=use&ms=150")))
    print("  ", getv(K + "Last")[:140])
    for a in "XYZ": setv(K + "Test" + a, 0)
    me(False)


def s_hangar():
    setv(WW + "PlaneDriver.ForceOpen", "true")
    park(-560, -880)
    film("hangar", 9.6, 6, [((-540, 13.6, -884), (-520, 13.6, -922)), ((-527.5, 12.6, -896), (-515, 12.8, -922))], fov=56)


def s_summit():
    p = wh(0, 0, 84); park(p[0], p[2])
    film("summit", 16.2, 6, [(wh(-26, 7, 78), wh(0, 13, 25)), (wh(-12, 8, 66), wh(0, 13.5, 25)), (wh(0, 9, 56), wh(0, 14, 25))], fov=54)


def s_warehouse():
    p = wh(4, 1.7, 22); park(p[0], p[2], p[1])
    film("warehouse", 13, 7, [(wh(1, 2.8, 20), wh(-1, 4.5, -22)), (wh(0, 5.0, 14), wh(-1, 5.0, -22)), (wh(-1, 8.0, 9), wh(-2, 4.0, -22))], fov=66)


def s_hider():
    # prop hunt: a hider dressed as a box shuffles down an aisle
    P = WW + "PropHunt."
    p = wh(3, 1.7, 16); park(p[0], p[2], p[1], 180 + WH_YAW, up=True)
    setv(P + "TestHider", 0); time.sleep(3)
    print("  ", getv(P + "State")[:160])
    film("hider", 13, 6, [((1.3, 0.5, 3.6), (0, -0.4, 0)), ((1.8, 0.5, 3.0), (0, -0.4, 0))], track="me", rel=1, frame="yaw", soft=0.3, fov=52, during=lambda: (time.sleep(1.5), g("press?action=moveY&ms=2500")))
    setv(P + "TestReset", "true"); time.sleep(1)


def s_cabin():
    hearth = find("Room Light Cabin Hamlet 2 Hearth FF8A3C 5.0 1.6"); lamp = find("Room Light Cabin Hamlet 2 FFC98A 7.0 1.7")
    print("   hearth", hearth, "lamp", lamp)
    d = [hearth[0] - lamp[0], hearth[2] - lamp[2]]; n = math.hypot(*d) or 1.0; d = [d[0] / n, d[1] / n]
    park(lamp[0] - d[0] * 1.2, lamp[2] - d[1] * 1.2, lamp[1] - 0.4)
    s = [lamp[0] - d[0] * 1.0 + d[1] * 0.4, lamp[1] - 0.3, lamp[2] - d[1] * 1.0 - d[0] * 0.4]
    t = (hearth[0], hearth[1] + 0.2, hearth[2])
    film("cabin", 22, 6, [(s, t), ((s[0] + d[0] * 0.9, s[1] - 0.15, s[2] + d[1] * 0.9), t)], fov=68)


def s_home():
    # the same cabin from outside after dark, its windows and porch lit, the mountain behind
    park(-735, -665)
    film("home", 21.2, 6, [((-711, 15.0, -659), (-732, 11.2, -682)), ((-721, 12.8, -667), (-732, 11.0, -681.5))], fov=52)


def s_bells():
    park(-704, -696)
    film("bells", 21.2, 5, [((-707, 17.5, -698), (-690, 15.5, -672)), ((-700, 15.5, -699), (-690, 16.5, -672))], fov=52)


# ---- the closing fireworks (2026-12-16, the user: "End the video with a larger multiple simultaneously exploding red & green
# fireworks display with the title shown"): Winter Walk's own shells (Fireworks.cs, the ones every firework station's flare ends
# in), many at once, in volleys on the music's bars. A shell: (degrees right of the view, degrees up, metres off, kind, radius)
RED, GREEN, CREAM = "FF1C12", "12FF3A", "FFE2B0"
VIEW = (-668.0, 24.0, -750.0)            # where they are laid out from, and the way it looks
VIEW_YAW = 237.0
CLIMB = 1.9


def shells(at, volley, first_red=True):
    """one volley, all bursting 'at' seconds after the display begins (each within a tenth of a second)"""
    out = []
    for k, (right, up, far, kind, radius) in enumerate(volley):
        a = math.radians(VIEW_YAW + right)
        x, z = VIEW[0] + far * math.sin(a), VIEW[2] + far * math.cos(a); y = VIEW[1] + far * math.tan(math.radians(up))
        red = (k % 2 == 0) == first_red
        col, heart = (RED, GREEN) if red else (GREEN, RED)
        if kind in (1, 2, 5): heart = CREAM
        b = math.radians(40 * k + 13 * at)
        late = 0.05 * ((k * 7) % 3)
        out.append("%.2f,%.1f,%.1f,%.1f,%.1f,%.1f,%.1f,%.2f,%d,%.1f,%s,%s" % (at + late - CLIMB, x + 14 * math.sin(b), 14.0, z + 14 * math.cos(b), x, y, z, CLIMB, kind, radius, col, heart))
    return out


def display():
    s = []
    s += shells(3.0, [(-20, 22, 440, 0, 72), (14, 24, 460, 0, 76)])
    s += shells(4.25, [(-2, 27, 470, 3, 66)], False)
    s += shells(5.5, [(-30, 24, 450, 1, 80), (26, 22, 460, 1, 80), (-3, 18, 560, 0, 74)], False)
    s += shells(6.75, [(10, 27, 450, 4, 70), (-17, 20, 520, 4, 70)])
    s += shells(8.0, [(-35, 19, 430, 0, 76), (-17, 27, 460, 3, 72), (17, 27, 460, 3, 72), (34, 20, 440, 0, 76), (2, 18, 600, 0, 80)])
    s += shells(9.25, [(-9, 26, 480, 5, 74), (25, 24, 470, 4, 72)], False)
    s += shells(10.5, [(-36, 23, 440, 1, 84), (-22, 16, 520, 0, 78), (-11, 26, 450, 0, 80), (11, 27, 460, 0, 80), (23, 17, 540, 0, 78), (36, 24, 450, 1, 84), (0, 16, 640, 3, 80)])
    s += shells(11.75, [(-18, 21, 480, 4, 78), (18, 21, 480, 4, 78)], False)
    # (the last: two rows, red and green by turns along both)
    s += shells(13.0, [(-35, 16, 430, 0, 84), (-29, 26, 440, 1, 92), (-10, 27, 450, 1, 94), (-21, 17, 480, 0, 86), (-5, 16, 600, 0, 84), (5, 28, 470, 0, 92), (19, 27, 450, 1, 94), (11, 16, 600, 0, 84),
                       (23, 17, 480, 0, 86), (32, 26, 440, 1, 92), (0, 21, 700, 4, 96), (36, 16, 430, 0, 84), (-30, 20, 660, 4, 90), (28, 21, 660, 4, 90)])
    s += shells(14.3, [(-27, 22, 450, 4, 84), (0, 22, 520, 4, 88), (27, 22, 450, 4, 84)], False)
    return ";".join(s)


def s_finale():
    # a player under one of the plaza's lanterns, looking up at it all over The Tree and the mountain strung with lights
    calm = (("SnowFall.Ordinary", 0.07, 0.35), ("SnowFall.Blur", 0.5, 1.5), ("Fireworks.LightPower", 0.9, 0.4), ("Fireworks.SnowLight", 1.3, 0.15))      # (they burst half a kilometre off: more light, or the snow hardly takes it)
    for k, v, _ in calm: setv(WW + k, v)
    setv(WW + "WeatherDriver.ForceBlizzard", 0)
    park(-703.4, -770.6, yaw=int(VIEW_YAW), up=True); time.sleep(2); me(True)
    g("press?action=stickLookY&value=1&ms=500")
    # (one small volley out of sight first: the game's first shells of a walk cost it a frame of a second)
    setv(WW + "Fireworks.TestShow", "0.2,-560,14,-640,-560,60,-640,0.5,0,20,%s,%s;0.2,-550,14,-630,-550,60,-630,0.5,4,20,%s,%s" % (RED, GREEN, GREEN, RED)); time.sleep(5)
    def key(x, y, z, yaw, pitch, far=30.0):
        a = math.radians(yaw)
        return ((x, y, z), (x + far * math.sin(a), y + far * math.tan(math.radians(pitch)), z + far * math.cos(a)))
    film("finale", 21.4, 16.5, [key(-697.6, 11.7, -764.6, 229, 10), key(-694.5, 12.4, -761, 230, 12), key(-691, 13.4, -757.8, 232, 12.5), key(-688.5, 14.6, -756, 233, 13)], fov=60, ease=0.4,
         during=lambda: (setv(WW + "Fireworks.TestShow", display()), time.sleep(8), print("  ", getv(WW + "Fireworks.State")[:140])))
    for k, _, v in calm: setv(WW + k, v)
    me(False)


SHOTS = [n[2:] for n, f in list(globals().items()) if n.startswith("s_") and callable(f)]


# ------------------------------------------------------------------------------------------------ the cut

# The menu theme runs at 96 bpm; started MUSIC_START into the track, a bar line falls on every multiple of 2.5 s (cut.py).
MUSIC_START, LENGTH = 1.586, 80.0
NAME = "big-christmas-walk-trailer-3"
TITLE, TITLE_AT, TITLE_MIDDLE = "BIG CHRISTMAS WALK", 72.5, 0.66      # (its middle this far down the picture)
TITLE_FONT, TITLE_SIZE = r"C:\Windows\Fonts\georgiab.ttf", 118
EDIT = [   # (clip, its in-point in seconds, length in seconds): the cut, in order
    ("bridge", 2.5, 3.75), ("isle", 1.2, 5.0), ("prints", 2.2, 3.75), ("tree", 2.5, 2.5),      # 15 (the user, 2026-12-16: no shot of a player walking through a fir)
    ("maze", 1.5, 2.5), ("tower", 1.5, 2.5), ("ice", 1.5, 2.5), ("dinos", 2.5, 2.5), ("ride", 2.9, 3.75),            # 28.75
    ("gondola", 0.8, 2.5), ("skifront", 4.1, 3.75), ("train", 0.8, 3.75), ("mantrip", 3.7, 2.5), ("cavern", 1.5, 3.75),      # 45
    ("plane", 6.2, 3.75), ("jetpack", 1.5, 2.5), ("hookshot", 0.9, 1.875), ("summit", 3.0, 2.5), ("warehouse", 3.0, 2.5), ("hider", 1.2, 1.875),      # 60
    ("cabin", 2.0, 2.5), ("home", 3.0, 2.5), ("finale", 0.5, 15.0),      # (the finale's volleys burst on the bars: 67.5, 70, 72.5 ...)
]


def title(out):
    """the title as a picture to lay over the fireworks: white, a soft dark halo behind it so it reads whatever bursts there"""
    from PIL import Image, ImageDraw, ImageFilter, ImageFont
    font = ImageFont.truetype(TITLE_FONT, TITLE_SIZE)
    gap = TITLE_SIZE * 0.045                                   # (a little air between the letters)
    wide = sum(font.getlength(c) for c in TITLE) + gap * (len(TITLE) - 1)
    mask = Image.new("L", (W, H), 0); d = ImageDraw.Draw(mask)
    x, y = (W - wide) / 2, H * TITLE_MIDDLE
    for c in TITLE: d.text((x, y), c, font=font, fill=255, anchor="lm"); x += font.getlength(c) + gap
    def soft(r, k): return np.clip(np.asarray(mask.filter(ImageFilter.GaussianBlur(r)), np.float32) / 255 * k, 0, 1)
    dark = np.clip(soft(34, 1.5) * 0.62 + soft(9, 1.6) * 0.55, 0, 0.9)
    ink = np.asarray(mask, np.float32) / 255
    a = ink + dark * (1 - ink)
    rgb = np.zeros((H, W, 3), np.float32) + np.array([6, 8, 22], np.float32)
    rows = np.clip((np.arange(H) - (y - TITLE_SIZE * 0.4)) / (TITLE_SIZE * 0.8), 0, 1)[:, None, None]
    face = np.array([255, 255, 255], np.float32) * (1 - rows) + np.array([222, 232, 250], np.float32) * rows      # (snow: white above, a touch of blue below)
    k = (ink / np.maximum(a, 1e-4))[..., None]
    rgb = rgb * (1 - k) + face * k
    Image.fromarray(np.dstack([rgb, a * 255]).clip(0, 255).astype(np.uint8), "RGBA").save(out)


def assemble():
    total = sum(d for _, _, d in EDIT)
    if abs(total - LENGTH) > 0.01: raise SystemExit("the cut is %.3f s, not %.0f" % (total, LENGTH))
    inputs, parts, t = [], [], 0.0
    for k, (clip, i, d) in enumerate(EDIT):
        if abs(t / 0.625 - round(t / 0.625)) > 1e-6: print("  (off the beat: %s at %.3f s)" % (clip, t))
        a, n = int(round(i * FPS)), int(round((t + d) * FPS)) - int(round(t * FPS))      # (whole frames: the cuts stay within half a frame of the beat)
        inputs += ["-threads", "1", "-i", os.path.join(CLIPS, clip + ".mp4")]
        parts.append("[%d:v]trim=start_frame=%d:end_frame=%d,setpts=PTS-STARTPTS[v%d]" % (k, a, a + n, k))
        t += d
    n = len(EDIT)
    chain = ";".join(parts) + ";" + "".join("[v%d]" % k for k in range(n)) + "concat=n=%d:v=1:a=0," % n
    chain += "eq=contrast=1.05:saturation=1.10[cut];"
    plate = os.path.join(OUT, "title.png"); title(plate)
    chain += "[%d:v]format=rgba,fade=t=in:st=%.3f:d=0.9:alpha=1[title];[cut][title]overlay=0:0:eof_action=pass," % (n + 1, TITLE_AT)
    chain += "fade=t=in:st=0:d=0.8,fade=t=out:st=%.3f:d=1.4,format=yuv420p[v]" % (LENGTH - 1.4)
    chain += ";[%d:a]atrim=start=%.3f:duration=%.3f,asetpts=PTS-STARTPTS,afade=t=out:st=%.3f:d=2.5[a]" % (n, MUSIC_START, LENGTH, LENGTH - 2.5)
    base = [FFMPEG, "-hide_banner", "-loglevel", "error", "-y"]
    master = os.path.join(OUT, NAME + "-master.mp4")
    subprocess.run(base + inputs + ["-i", MUSIC, "-loop", "1", "-framerate", str(FPS), "-t", "%.3f" % LENGTH, "-i", plate, "-filter_complex", chain, "-map", "[v]", "-map", "[a]", "-c:v", "libx264", "-preset", "slow", "-crf", "15",
                                    "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", master], check=True)
    made, log = [master], os.path.join(OUT, "x264pass")
    for tail, mb in (("", 90), ("-web", 28)):      # (two passes to a size: one to keep, one to put on a page; at 28 MB the fast snow goes soft)
        out = os.path.join(OUT, NAME + tail + ".mp4"); made.append(out)
        two = base + ["-i", master, "-c:v", "libx264", "-preset", "slow", "-b:v", "%dk" % int(mb * 8000 / LENGTH - 200), "-passlogfile", log]
        subprocess.run(two + ["-pass", "1", "-an", "-f", "mp4", os.devnull], check=True)
        subprocess.run(two + ["-pass", "2", "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", out], check=True)
        for f in glob.glob(log + "*"): os.remove(f)
    for f in made: print(f, "%.1f MB" % (os.path.getsize(f) / 1e6))
    # every half second of it, numbered, to look over
    for f in glob.glob(os.path.join(OUT, "review_*.jpg")): os.remove(f)
    subprocess.run(base + ["-i", master, "-vf", "fps=2,scale=384:216,tile=5x10", os.path.join(OUT, "review_%d.jpg")], check=True)


def main():
    args = sys.argv[1:]
    if not args or args[0] == "list":
        for s in SHOTS: print(s, "(have)" if os.path.exists(os.path.join(CLIPS, s + ".mp4")) else "")
        return
    if args[0] == "assemble": assemble(); return
    if args[0] == "sheet":
        for n in args[1:]: sheet(n)
        return
    names = [a for a in args[1:] if not a.startswith("--")] or [s for s in SHOTS if not os.path.exists(os.path.join(CLIPS, s + ".mp4"))]
    os.makedirs(OUT, exist_ok=True)
    secrets()
    g("active?name=GameOverlay&on=0"); g("render?quality=4"); g("render?awake=1")
    setv("UnityEngine.Application.targetFrameRate", 60)
    try:
        if "--fresh" in args: fresh()
        setv(WW + "WeatherDriver.ForceBlizzard", 0)
        for n in names:
            print("==", n, flush=True); t0 = time.time()
            try: globals()["s_" + n]()
            except Exception as e: print("  FAILED:", type(e).__name__, e); g("grab?on=0"); g("follow?on=0"); me(False)
            print("  (%.0f s)" % (time.time() - t0), flush=True)
    finally:
        g("follow?on=0"); setv("UnityEngine.Application.targetFrameRate", 30); g("active?name=GameOverlay&on=1")
        if "--restore" in args:
            setv(WW + "SnowClimate.Rate", 1); setv(WW + "SnowClimate.TestReset", "true"); setv(WW + "WeatherDriver.ForceBlizzard", -1)


if __name__ == "__main__":
    main()
