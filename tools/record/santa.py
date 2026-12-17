"""Santa's sleigh held still in its flight and photographed (a walk hosted, the game's companion up).
  python santa.py <name> [seconds into the flight] [hour]   -> shots/<name>-*.png and Z:/Temp/claude/BigWalkMods/sleigh/<name>.jpg"""
import sys, time, re, math
from client import g, setv, getv
from PIL import Image
def place():
    m = re.search(r"at (-?\d+), (-?\d+), (-?\d+)", getv("WinterWalk.SantaSleigh.State")); return [float(x) for x in m.groups()]
def shoot(file, eye, at, fov=45): g("shot?file=%s&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=%d" % (file, *eye, *at, fov))
def sheet(names, out, cols=2, w=960, h=540):
    o = Image.new("RGB", (w * cols, h * ((len(names) + cols - 1) // cols)))
    for i, n in enumerate(names): o.paste(Image.open("Z:/Programming/BigWalkMods/shots/%s.png" % n).convert("RGB").resize((w, h)), (i % cols * w, i // cols * h))
    o.save(out, quality=88)
if __name__ == "__main__":
    name = sys.argv[1]; at = float(sys.argv[2]) if len(sys.argv) > 2 else 40; hour = sys.argv[3] if len(sys.argv) > 3 else "23"
    if "flying" not in getv("WinterWalk.SantaSleigh.State"): setv("WinterWalk.SantaSleigh.TestFly", "true"); time.sleep(2.5)
    setv("WinterWalk.SantaSleigh.TestAt", at - .5); time.sleep(1); a = place(); setv("WinterWalk.SantaSleigh.TestAt", at + .5); time.sleep(1); b = place(); setv("WinterWalk.SantaSleigh.TestAt", at); time.sleep(1.5); c = place()
    d = [b[i] - a[i] for i in range(3)]; n = math.sqrt(sum(v * v for v in d)); f = [v / n for v in d]; h = math.hypot(f[0], f[2]); r = [f[2] / h, 0, -f[0] / h]; u = [f[1] * r[2] - f[2] * r[1], f[2] * r[0] - f[0] * r[2], f[0] * r[1] - f[1] * r[0]]
    W = lambda x, y, z: tuple(c[i] + r[i] * x + u[i] * y + f[i] * z for i in range(3))
    views = {"side": (W(13, 2.5, 6), W(0, 1, 6), 60), "front": (W(4.5, 2.6, 21), W(0, 1, 9), 50), "sleigh": (W(3.8, 2.2, 3.6), W(0, 1.1, .2), 45), "man": (W(1.1, 2.0, 1.5), W(0, 1.6, -.1), 45), "deer": (W(2.2, 1.9, 16.4), W(0, 1.2, 14), 45), "below": (W(16, -26, 22), W(0, 0, 6), 45)}
    for k, (e, t, fov) in views.items(): g("time?hour=" + hour); shoot("%s-%s" % (name, k), e, t, fov)
    sheet(["%s-%s" % (name, k) for k in views], "Z:/Temp/claude/BigWalkMods/sleigh/%s.jpg" % name)
    print(getv("WinterWalk.SantaSleigh.State"))
