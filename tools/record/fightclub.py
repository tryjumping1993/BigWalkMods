"""Tests the Dino Fight Club (the FightClub pack, reworked 2026-12-10) from the running game (bwm.ps1 play), as the host alone.

  python tools/record/fightclub.py bet [lose]     stands the test player at the bet post of the minute's winner (or loser),
                                                  presses use on its button with the game's own input while bets are open,
                                                  moves the clock to the prize and reports what came of it (a tool should be
                                                  sent to the player's feet for a right bet, nothing for a wrong one)
  python tools/record/fightclub.py gourd          sets the player's streak to 2 and bets right once more: the third right bet
                                                  in a row wins the puzzle (the gourd's vice opens) the first time in a save
  python tools/record/fightclub.py film [name]    films one minute from 29 to 58.5 s at 24 fps of game time (the film clock),
                                                  to Z:\\Temp\\claude\\BigWalkMods\\fc\\<name>.mp4, with contact sheets of the fight

The club's frame: its root is the arena's middle, local +z looks at the hall's middle, +x runs from Red's end to Blue's
(FightClubPuzzle). The frame is read from the pack's root in the game (find?name=FightClub).
"""
import sys, os, re, time, math, glob, subprocess, urllib.request, urllib.parse

BASE = "http://127.0.0.1:17361/"
FF = r"Z:\Tools\ffmpeg\ffmpeg-9.0.1-essentials_build\bin\ffmpeg.exe"
SHOTS = os.path.join(os.path.dirname(__file__), "..", "..", "shots")
OUT = r"Z:\Temp\claude\BigWalkMods\fc"
FPS = 24


def g(cmd, timeout=60):
    with urllib.request.urlopen(BASE + cmd, timeout=timeout) as r:
        return r.read().decode("utf-8", "replace")


def getv(path): return g("get?path=" + urllib.parse.quote(path))
def setv(path, v): return g("set?path=" + urllib.parse.quote(path) + "&value=" + urllib.parse.quote(str(v)))
def num(path): return float(re.search(r"= *(-?[0-9.E+-]+)", getv(path)).group(1))


# the club's frame, from its two bet buttons (local -14.2, 1.06, 1.0 and +14.2, 1.06, 1.0)
def where(name):
    mm = re.search(re.escape(name) + r" \| (-?[0-9.]+), (-?[0-9.]+), (-?[0-9.]+)", g("find?name=" + urllib.parse.quote(name) + "&max=5"))
    return tuple(float(v) for v in mm.groups()) if mm else None
red, blue = where("Fight Bet Red"), where("Fight Bet Blue")
if red and blue:
    RX, RZ = (blue[0] - red[0]) / 28.4, (blue[2] - red[2]) / 28.4
    YAW = math.degrees(math.atan2(-RZ, RX))
    FX, FZ = math.sin(math.radians(YAW)), math.cos(math.radians(YAW))
    C = ((red[0] + blue[0]) / 2 - FX * 1.0, red[1] - 1.06, (red[2] + blue[2]) / 2 - FZ * 1.0)
else:
    C = (-1206.772, 30.0, -1328.606); YAW = 20.0      # (as the build of 2026-12-10 placed it)
    RX, RZ = math.cos(math.radians(YAW)), -math.sin(math.radians(YAW))
    FX, FZ = math.sin(math.radians(YAW)), math.cos(math.radians(YAW))
def W(x, y, z): return (C[0] + x * RX + z * FX, C[1] + y, C[2] + x * RZ + z * FZ)


def clock(): return num("Mirror.NetworkTime.time") + num("WinterWalk.FightClub.Shift") + num("WinterWalk.DinoDriver.ClockOffset")
def at_second(p):
    """moves the fight club's clock so that it is p seconds into the minute now"""
    now = clock() % 60.0
    setv("WinterWalk.FightClub.Shift", "%.3f" % (num("WinterWalk.FightClub.Shift") + ((p - now) % 60.0)))


def winner():
    s = getv("WinterWalk.FightClub.Upcoming")
    mm = re.search(r"minute -?\d+: form (\d) v (\d), (Red|Blue) wins", s)
    return (0 if mm.group(3) == "Red" else 1), s


def stand_at_post(side):
    """the test player before a bet post's button, looking a little down at it, on their feet"""
    x = (-14.2 if side == 0 else 14.2)
    w = W(x, 1.0, 2.55)
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%.1f" % (w[0], w[1], w[2], (YAW + 180.0) % 360.0))
    time.sleep(2.5)
    g("press?action=jump&ms=200"); time.sleep(1.5)
    look_down(14.0)


def look_down(want):
    """turns the camera to 'want' degrees below level, by its real pitch (the look stick turns about 41 degrees a second)"""
    for k in range(6):
        mm = re.search(r"\(([-0-9.]+),", getv("UnityEngine.Camera.main.transform.eulerAngles"))
        pitch = float(mm.group(1)); pitch = pitch - 360.0 if pitch > 180.0 else pitch
        d = want - pitch
        if abs(d) < 2.0: return pitch
        g("press?action=stickLookY&value=%d&ms=%d" % (-1 if d > 0 else 1, int(min(2000, abs(d) / 41.0 * 1000))))
        time.sleep(0.6)
    return pitch


def bet(side):
    stand_at_post(side)
    print("  reach:", g("use").strip()[:160])
    g("press?action=use&ms=120"); time.sleep(1.0)
    st = getv("WinterWalk.FightClub.State")
    print("  state:", st)
    return ("you backed " + ["Red", "Blue"][side]) in st


def until_prize():
    at_second(53.0)
    time.sleep(3.5)
    print("  last:", getv("WinterWalk.FightClub.Last"))
    print("  prizes:", getv("WinterWalk.FightClub.Prizes"))
    print("  state:", getv("WinterWalk.FightClub.State"))


def film(name, cam=(0.0, 4.2, 9.6), tgt=(0.0, 1.7, -1.0), fov=60):
    for f in glob.glob(os.path.join(SHOTS, "v_%s_*.png" % name)): os.remove(f)
    a, b = W(*cam), W(*tgt)
    q = "shot?file=v_%s_%%04d&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=%g" % (name, a[0], a[1], a[2], b[0], b[1], b[2], fov)
    t0 = time.time()
    for k in range(3): g(q % 0, 120)
    spf = (time.time() - t0) / 3 * 1.05
    rate = min(1.0, 1.0 / (FPS * spf))
    n = 0
    try:
        setv("WinterWalk.DinoDriver.TestClockRate", "%.4f" % rate)
        setv("UnityEngine.Time.timeScale", "%.4f" % rate)
        at_second(29.0)
        while True:
            g(q % n, 120); n += 1
            if n % 24 == 0:
                p = clock() % 60.0
                if p >= 58.5 or p < 28.0: break
    finally:
        setv("WinterWalk.DinoDriver.TestClockRate", "1")
        setv("UnityEngine.Time.timeScale", "1")
    os.makedirs(OUT, exist_ok=True)
    pattern = os.path.join(SHOTS, "v_%s_%%04d.png" % name)
    subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-framerate", str(FPS), "-i", pattern, "-vf", "scale=1280:-2",
                    "-c:v", "libx264", "-crf", "20", "-pix_fmt", "yuv420p", os.path.join(OUT, name + ".mp4")], check=True)
    sheets(name, n)
    for f in glob.glob(os.path.join(SHOTS, "v_%s_*.png" % name)): os.remove(f)
    print("wrote", os.path.join(OUT, name + ".mp4"), n, "frames")


def sheets(name, n, step=6, per=32, first=FPS * 2):
    """contact sheets, a frame every quarter second from 31 s (8 across, 4 down: 8 s a sheet)"""
    from PIL import Image
    frames = list(range(first, n, step))
    for s0 in range(0, len(frames), per):
        tiles = [Image.open(os.path.join(SHOTS, "v_%s_%04d.png" % (name, k))).resize((480, 288)) for k in frames[s0:s0 + per]]
        sheet = Image.new("RGB", (480 * 8, 288 * ((len(tiles) + 7) // 8)))
        for i, im in enumerate(tiles): sheet.paste(im, ((i % 8) * 480, (i // 8) * 288))
        sheet.save(os.path.join(OUT, "%s-sheet-%d.jpg" % (name, s0 // per + 1)), quality=82)


if __name__ == "__main__":
    what = sys.argv[1] if len(sys.argv) > 1 else "bet"
    if what == "film":
        film(sys.argv[2] if len(sys.argv) > 2 else "fightclub")
    elif what in ("bet", "gourd"):
        at_second(4.0); time.sleep(3.0)      # (Upcoming is written every 60 frames)
        w, up = winner()
        print(up)
        side = w if not (len(sys.argv) > 2 and sys.argv[2] == "lose") else 1 - w
        if what == "gourd": setv("WinterWalk.FightClub.TestStreak", 2); time.sleep(1.0)
        print("betting on", ["Red", "Blue"][side], "(the winner)" if side == w else "(the loser)")
        print("  bet placed" if bet(side) else "  THE BET DID NOT TAKE")
        until_prize()
        if what == "gourd": print("  the puzzle:", g("puzzle?name=FightClub").strip()[:200])
