"""Films a dinosaur from the running game (host, solo), to see its animation (2026-12-10: QuadRig).

  python dinos.py <index> [frames] [side|front|back|orbit] [ride] [strip] [stick=0.8] [act=N] [turn=deg]

'strip' first sets it down on the airfield's strip (open, level ground: nothing between camera and dinosaur), facing
along it; 'act=N' makes it do that (DinoDriver.TestAct: 1 graze, 2 look, 3 lie, 4 stunned, 6 shake, 7 bellow).

A frame is one of the companion's screenshots, so the dinosaurs' clock (DinoDriver.TestClockRate) and the game's
(Time.timeScale) are slowed to 1 / (24 x seconds a frame): played at 24 fps the clip runs at real speed. The camera
follows the dinosaur at its side (or front, back, or circling round it). 'ride' sits the test player on it first and
walks it forward with the test stick, turning now and then. Clips: Z:\\Temp\\claude\\BigWalkMods\\videos\\dino_<name>.mp4,
with a contact sheet beside it.
"""
import math, os, re, sys, time
import rec
from rec import g, setv, getv

FPS = 24
spf = 0.45
SPECIES = {0: "Longneck", 1: "Plated", 2: "Longneck", 3: "Horned", 4: "Plated", 5: "Longneck", 6: "Horned", 7: "Plated"}


def where(k):
    m = re.search(r"\| (-?[\d.]+), (-?[\d.]+), (-?[\d.]+)", g("find?name=Dino%%20%d%%20%s" % (k, SPECIES[k])))
    return [float(m.group(1)), float(m.group(2)), float(m.group(3))] if m else None


def heading(k, ride):
    if ride:
        m = re.search(r"heading (-?[\d.]+)", getv("WinterWalk.DinoDriver.RideState"))
        if m: return float(m.group(1))
    for e in getv("DinoControl.Orders").replace("String = ", "").split(";")[1:]:
        f = e.split(",")
        if len(f) >= 9 and f[0] == str(k): return float(f[8])
    return 0.0


def pace(on):
    rate = 1.0 / (FPS * spf) if on else 1.0
    setv("WinterWalk.DinoDriver.TestClockRate", "%.4f" % rate)
    setv("UnityEngine.Time.timeScale", "%.4f" % rate)


def main():
    global spf
    k = int(sys.argv[1]); n = int(sys.argv[2]) if len(sys.argv) > 2 else 96
    view = sys.argv[3] if len(sys.argv) > 3 else "side"
    opts = sys.argv[4:]
    ride = "ride" in opts
    kv = dict(o.split("=", 1) for o in opts if "=" in o)
    stick = float(kv.get("stick", "0.8")); act = kv.get("act"); turn = kv.get("turn")
    name = "%d_%s%s%s" % (k, view, "_ride" if ride else "", ("_act" + act) if act else "")
    if "strip" in opts:
        setv("WinterWalk.DinoDriver.TestPlaceX", "-575"); setv("WinterWalk.DinoDriver.TestPlaceZ", "-887")
        setv("WinterWalk.DinoDriver.TestPlaceYaw", "70")
        rec.stand_at(-560, 9.0, -870, 0)
        setv("WinterWalk.DinoDriver.TestPlace", k); time.sleep(1.5)
    setv("WinterWalk.DinoDriver.TestActDino", k if act else -1)
    if act: setv("WinterWalk.DinoDriver.TestAct", act)
    p = where(k)
    if p is None:
        print("no dinosaur", k); return
    # the player near (the feet only reach the ground within 45 m of the camera, which is the screenshot's here)
    if "strip" not in opts: rec.stand_at(p[0] + 14, p[1] + 1.5, p[2] + 6, 0)
    g("active?name=GameOverlay&on=0")
    if ride:
        setv("WinterWalk.Unlocks.ForceAll", "true")
        setv("WinterWalk.DinoDriver.TestRide", k); time.sleep(2.5)
        setv("WinterWalk.DinoDriver.TestRideStick", "%.2f" % stick)
        if turn: setv("WinterWalk.DinoDriver.TestRideYaw", turn)
    s = rec.Scene("dino_" + name, FPS)
    pace(True)
    cam = None; aim = None
    t0 = time.time()
    try:
        for i in range(n):
            p = where(k) or p
            hd = math.radians(heading(k, ride))
            fx, fz = math.sin(hd), math.cos(hd)      # its forward; its right is (fz, -fx)

            size = 6.5 if SPECIES[k] == "Longneck" else 4.0
            target = [p[0], p[1] + size * 0.45, p[2]]
            if view == "orbit":
                a = i * 2.0 * math.pi / max(1, n)
                want = [p[0] + math.cos(a) * size * 2.4, p[1] + size * 0.6, p[2] + math.sin(a) * size * 2.4]
            else:
                r_, u_, f_ = {"side": (size * 2.4, size * 0.7, size * 0.3), "front": (size * 0.7, size * 0.4, size * 2.4), "back": (-size * 0.7, size * 0.55, -size * 2.4)}[view]
                want = [p[0] + fz * r_ + fx * f_, p[1] + u_, p[2] - fx * r_ + fz * f_]
            cam = want if cam is None else [cam[j] + (want[j] - cam[j]) * 0.25 for j in range(3)]
            aim = target if aim is None else [aim[j] + (target[j] - aim[j]) * 0.35 for j in range(3)]
            s.shot(cam, aim, fov=50)
            if i == 8:
                spf = (time.time() - t0) / 9.0
                pace(True)
    finally:
        pace(False)
        setv("WinterWalk.DinoDriver.TestActDino", -1)
        if ride:
            setv("WinterWalk.DinoDriver.TestRideStick", "0")
            setv("WinterWalk.DinoDriver.TestRideYaw", "NaN")
    sheet(s.name, s.n)
    s.encode()


def sheet(name, n):
    # eight frames in a row from the middle of the clip, every third: a stride or so, to read the gait from
    try:
        from PIL import Image
    except ImportError:
        return
    start = max(1, n // 2 - 12)
    files = [os.path.join(rec.SHOTS, "v_%s_%04d.png" % (name, i)) for i in range(start, start + 24, 3)]
    files = [f for f in files if os.path.exists(f)]
    if not files: return
    ims = [Image.open(f).convert("RGB").resize((640, 360)) for f in files]
    out = Image.new("RGB", (1280, 360 * ((len(ims) + 1) // 2)))
    for i, im in enumerate(ims): out.paste(im, ((i % 2) * 640, (i // 2) * 360))
    path = os.path.join(rec.OUT, name + "_sheet.jpg")
    out.save(path, quality=85)
    print("sheet:", path)


if __name__ == "__main__":
    main()
