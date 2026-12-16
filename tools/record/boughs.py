"""The firs' boughs from outside and from the player's eyes (winterwalk\\TreeSway.cs, BoughSim.cs): films of the test player
going through a fir, and stills of firs at rest with the bends off and on.

  python tools\\record\\boughs.py walk <name> [--tree x z] [--aside 1.2] [--yaw 0] [--sprint] [--seconds 5]
  python tools\\record\\boughs.py eye  <name> ...the same: what the player sees
  python tools\\record\\boughs.py rest <name> [--tree x z]      three sides, the bends off (top row) and on

The walk goes past the trunk 'aside' metres to its left side, towards 'yaw' (0 is +z). Films are grabbed inside the game at
30 fps of real time (the companion's grab, with a camera standing by the fir or held at the player's eye), so the game's window
need not be in front; each makes an MP4 and a contact sheet in Z:\\Temp\\claude\\BigWalkMods\\trees. Firs standing alone:
-735.4 -1219.5 (nearly level), -602.4 -994.6, -1086.7 -942.8 and -1137.1 -1334.5 (steep)."""
import argparse, math, os, struct, subprocess, sys, threading, time
import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from client import g, getv, setv

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
OUT = r"Z:\Temp\claude\BigWalkMods\trees"
FF = r"Z:\Tools\ffmpeg\ffmpeg-9.0.1-essentials_build\bin\ffmpeg.exe"
W, H = 960, 600

d = open(os.path.join(REPO, "unity", "Land", "WinterIsle.land"), "rb").read()
X0, Z0, CELL, NX, NZ = struct.unpack_from("<fffii", d, 0)
ROW = NX + 1
GRID = struct.unpack_from("<%df" % (ROW * (NZ + 1)), d, 20)


def ground(x, z):
    fi, fj = (x - X0) / CELL, (z - Z0) / CELL
    i, j = int(fi), int(fj); u, v = fi - i, fj - j
    return (GRID[j*ROW+i]*(1-u)+GRID[j*ROW+i+1]*u)*(1-v)+(GRID[(j+1)*ROW+i]*(1-u)+GRID[(j+1)*ROW+i+1]*u)*v


def put(x, z, yaw): g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (x, ground(x, z) + 1.0, z, yaw))


def stand():
    for _ in range(4):
        if "isSittingLocal=False" in g("player"): return
        g("press?action=jump&ms=200"); time.sleep(1.4)


def settled():
    for _ in range(40):
        if " 0 to do, 0 with" in getv("WinterWalk.TreeSway.Rest"): return
        time.sleep(0.4)


def grab(name, seconds):
    raw = os.path.join(OUT, name + ".raw")
    g("grab?on=1&file=%s&w=%d&h=%d&fps=30" % (raw, W, H)); time.sleep(seconds); g("grab?on=0")
    n = os.path.getsize(raw) // (W * H * 4)
    return np.memmap(raw, np.uint8, "r", shape=(n, H, W, 4))[:, ::-1, :, :3]      # (a render texture reads back bottom row first)


def sheet(ims, cols, name, k):
    w, h = int(W * k), int(H * k); rows = (len(ims) + cols - 1) // cols
    out = Image.new("RGB", (cols * (w + 4), rows * (h + 4)), (255, 255, 255))
    for i, im in enumerate(ims): out.paste(im.resize((w, h), Image.LANCZOS), ((i % cols) * (w + 4), (i // cols) * (h + 4)))
    path = os.path.join(OUT, name + ".png"); out.save(path); print("wrote", path)


def look(c, t, fov=55): g("follow?on=1&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=%d" % (tuple(c) + tuple(t) + (fov,)))


def through(a, eye):
    x, z = a.tree; r = math.radians(a.yaw); dx, dz = math.sin(r), math.cos(r); sx, sz = dz, -dx
    setv("WinterWalk.TreeSway.EyeClip", 0.5 if eye else 0)      # (from outside, the fronds by the player's eye stay whole)
    setv("WinterWalk.SnowCoat.TestSelf", "false" if eye else "true"); setv("UnityEngine.Application.targetFrameRate", 60)
    back = 5 if a.sprint else 3.3
    start = (x - dx * back + sx * a.aside, z - dz * back + sz * a.aside)
    put(*start, a.yaw); time.sleep(3.5); settled(); stand(); put(*start, a.yaw); time.sleep(0.8); stand(); time.sleep(0.5); g("time?hour=12.5")
    if eye: g("follow?on=1&eye=1")
    else:
        cx, cz = x + sx * (a.aside + 5.2) + dx * 0.6, z + sz * (a.aside + 5.2) + dz * 0.6
        look((cx, ground(cx, cz) + 1.5, cz), (x + sx * a.aside * 0.6, ground(x, z) + 1.35, z + sz * a.aside * 0.6), 58)
    go = threading.Timer(0.4, g, ("press?action=%smoveY&ms=%d" % ("sprint," if a.sprint else "", int(a.seconds * 1000 - 900)),)); go.start()
    f = grab(a.name, a.seconds); go.join()
    mp4 = os.path.join(OUT, a.name + ".mp4")
    enc = subprocess.Popen([FF, "-y", "-v", "error", "-f", "rawvideo", "-pix_fmt", "rgb24", "-s", "%dx%d" % (W, H), "-r", "30", "-i", "-", "-c:v", "libx264", "-crf", "20", "-pix_fmt", "yuv420p", mp4], stdin=subprocess.PIPE)
    for one in f: enc.stdin.write(np.ascontiguousarray(one).tobytes())
    enc.stdin.close(); enc.wait(); print("wrote", mp4)
    sheet([Image.fromarray(np.array(one)) for one in f[::max(1, len(f) // 30)]][:30], 6, a.name, 0.42)
    print(getv("WinterWalk.TreeSway.State"))


def rest(a):
    x, z = a.tree; y = ground(x, z)
    up = max([k * math.pi / 8 for k in range(16)], key=lambda t: ground(x + 3 * math.cos(t), z + 3 * math.sin(t)))
    ux, uz = math.cos(up), math.sin(up); sx, sz = -uz, ux; ims = []
    setv("WinterWalk.TreeSway.EyeClip", 0); put(x - sx * 9, z - sz * 9, 0); time.sleep(4); settled()
    for off in ("true", "false"):
        setv("WinterWalk.TreeSway.Off", off); time.sleep(0.5)
        for (cx, cz, tx, tz) in ((sx * 6.5, sz * 6.5, ux, uz), (ux * 5 + sx * 4, uz * 5 + sz * 4, ux, uz), (ux * 6 - sx * 1.5, uz * 6 - sz * 1.5, ux, uz)):
            g("time?hour=12.5"); look((x + cx, ground(x + cx, z + cz) + 1.6, z + cz), (x + tx, y + 1.5, z + tz))
            time.sleep(0.2); ims.append(Image.fromarray(np.array(grab(a.name, 0.4)[-1])))
    sheet(ims, 3, a.name, 0.75); print(getv("WinterWalk.TreeSway.Rest"))


p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
p.add_argument("what", choices=("walk", "eye", "rest")); p.add_argument("name")
p.add_argument("--tree", nargs=2, type=float, default=(-735.4, -1219.5)); p.add_argument("--aside", type=float, default=1.2)
p.add_argument("--yaw", type=float, default=0); p.add_argument("--sprint", action="store_true"); p.add_argument("--seconds", type=float, default=5)
a = p.parse_args()
os.makedirs(OUT, exist_ok=True)
g("render?quality=4"); g("render?awake=1"); g("active?name=GameOverlay&on=0")
try: rest(a) if a.what == "rest" else through(a, a.what == "eye")
finally:
    g("follow?on=0"); setv("WinterWalk.TreeSway.Off", "false"); setv("WinterWalk.TreeSway.EyeClip", 0.5); setv("WinterWalk.SnowCoat.TestSelf", "false")
    setv("UnityEngine.Application.targetFrameRate", 30); g("active?name=GameOverlay&on=1")
    raw = os.path.join(OUT, a.name + ".raw")
    if os.path.exists(raw):
        try: os.remove(raw); os.remove(raw + ".times")
        except OSError: pass
