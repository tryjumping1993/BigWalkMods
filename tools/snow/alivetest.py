"""The snow on things through a thaw and a storm, and players going through it (2026-11-30), tried from the running game
(bwm.ps1 play): drifts sinking and growing, grass and stones buried and coming back, props, rocks and firs losing their
snow and getting it back; a walk through drifts; a player brushing past firs. Shots from fixed cameras into
shots/alive-*.png. The test save's snowpack is changed: 'reset' puts the authored winter back.

  python tools/snow/alivetest.py [cycle] [wade] [cut] [brush] [roofs] [film] [reset] [--at x z] [--from degrees] [--rate 40]
"""
import math, os, re, struct, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "record"))
from rec import g, setv, getv, Scene

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
d = open(os.path.join(REPO, "unity", "Land", "WinterIsle.land"), "rb").read()
X0, Z0, CELL, NX, NZ = struct.unpack_from("<fffii", d, 0)
ROW = NX + 1
H = struct.unpack_from("<%df" % (ROW * (NZ + 1)), d, 20)
C = "WinterWalk.SnowClimate."


def ground(x, z):
    fi, fj = (x - X0) / CELL, (z - Z0) / CELL
    i, j = int(fi), int(fj); u, v = fi - i, fj - j
    return (H[j*ROW+i]*(1-u)+H[j*ROW+i+1]*u)*(1-v)+(H[(j+1)*ROW+i]*(1-u)+H[(j+1)*ROW+i+1]*u)*v


def arg(name, n=1, default=None):
    if name not in sys.argv: return default
    i = sys.argv.index(name); v = sys.argv[i + 1:i + 1 + n]
    return v[0] if n == 1 else v


def stand(x, z, yaw=0):
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (x, ground(x, z) + 1.6, z, yaw)); time.sleep(4)
    for _ in range(3):
        g("press?action=jump&ms=200"); time.sleep(2)
        if "isSittingLocal=True" not in g("player"): break


def state():
    setv("WinterWalk.SnowTrails.ProbeX", fx); setv("WinterWalk.SnowTrails.ProbeZ", fz)
    p = getv("WinterWalk.SnowTrails.ProbeHere")
    m = re.search(r"drift ([\d.]+); crown band \d+: load ([\d.]+)", p); c = re.search(r"cover (\d+) mm \(base (\d+), fresh (\d+)\)", p)
    return "drift %s, surface %s, cover %s mm (fresh %s)" % (m.group(1) if m else "?", m.group(2) if m else "?", c.group(1) if c else "?", c.group(3) if c else "?")


parts = [a for a in sys.argv[1:] if a in ("cycle", "wade", "cut", "brush", "roofs", "film", "reset")] or ["cycle"]
at = arg("--at", 2)
fx, fz = (float(at[0]), float(at[1])) if at else (-700.0, -1058.0)
side = math.radians(float(arg("--from", default="90")))      # where the camera stands, round the field (degrees: 0 south, 90 west)
cx, cz = fx - 11.0 * math.sin(side), fz - 11.0 * math.cos(side)
rate = float(arg("--rate", default="40"))
g("render?quality=4"); g("render?awake=1"); g("active?name=GameOverlay&on=0")
setv("WinterWalk.WeatherDriver.ForceBlizzard", 0); setv(C + "ForceSun", 0)

if "cycle" in parts:
    stand(cx - 4.0 * math.sin(side), cz - 4.0 * math.cos(side))
    cam = "cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=55" % (cx, ground(cx, cz) + 1.4, cz, fx, ground(fx, fz) + 0.1, fz)
    setv(C + "TestReset", "true"); time.sleep(4); g("time?hour=13"); time.sleep(3)
    g("shot?file=alive-0-authored&" + cam); print("authored:", state())
    setv(C + "ForceSun", 1); setv(C + "Rate", rate)
    for k in range(1, 7):
        time.sleep(6); g("time?hour=13"); time.sleep(0.3)
        g("shot?file=alive-%d-thaw&%s" % (k, cam)); print("thaw %d:" % k, state())
    setv(C + "ForceSun", 0); setv("WinterWalk.WeatherDriver.ForceBlizzard", 1); setv(C + "Rate", rate / 2)
    for k in range(1, 6):
        time.sleep(6); g("time?hour=13"); time.sleep(0.3)
        g("shot?file=alive-%d-storm&%s" % (k, cam)); print("storm %d:" % k, state())
    setv("WinterWalk.WeatherDriver.ForceBlizzard", 0); setv(C + "Rate", 1)
    time.sleep(8); g("time?hour=13"); time.sleep(1)
    g("shot?file=alive-9-after&" + cam); print("after:", state())

if "wade" in parts:
    # across the drift field and back, seen from the side (the camera where the cycle's stands)
    setv(C + "TestReset", "true"); time.sleep(4); g("time?hour=13")
    ax, az = math.cos(side), -math.sin(side)      # across the camera's view
    stand(fx - 12 * ax, fz - 12 * az, 0)
    cam = "cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=55" % (cx, ground(cx, cz) + 1.6, cz, fx, ground(fx, fz) + 0.1, fz)
    g("shot?file=alive-wade-0&" + cam)
    g("walk?x=%.1f&z=%.1f&speed=1.6" % (fx + 12 * ax, fz + 12 * az), t=40)
    ox, oz = math.sin(side) * 2.5, math.cos(side) * 2.5
    g("walk?x=%.1f&z=%.1f&speed=1.6" % (fx + 12 * ax + ox, fz + 12 * az + oz), t=20)
    g("walk?x=%.1f&z=%.1f&speed=1.6" % (fx - 12 * ax + ox, fz - 12 * az + oz), t=40)
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=0" % (cx - 4 * math.sin(side), ground(cx, cz) + 1.6, cz - 4 * math.cos(side))); time.sleep(3)
    g("time?hour=13"); time.sleep(1)
    g("shot?file=alive-wade-1&" + cam)
    print("wading:", getv("WinterWalk.SnowEffects.State")[:200])

if "cut" in parts:
    # one big round drift nobody has walked through, crossed through the middle of its body across the wind; shot from
    # eye height along the way through it, and from above, before and after
    rows = [l.split("\t") for l in open(os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.drifts")) if not l.startswith("#")]
    best = None
    for r in sorted(rows, key=lambda r: math.hypot(float(r[0]) - fx, float(r[1]) - fz)):
        x, z, length, width, tall, ridge = (float(v) for v in r[:6])
        if ridge or tall < 0.5 or width < 1.2 or math.hypot(x - fx, z - fz) > 60: continue
        setv("WinterWalk.SnowTrails.ProbeX", x); setv("WinterWalk.SnowTrails.ProbeZ", z)
        if "no track" not in getv("WinterWalk.SnowTrails.ProbeHere"): continue
        best = (x, z, length, width, tall, float(r[6]), float(r[7])); break
    x, z, length, width, tall, wx, wz = best
    x, z = x + wx * length * 0.2, z + wz * length * 0.2      # (its body lies downwind of its listed middle, the blunt end's top)
    print("drift by %.1f, %.1f: %.1f m long, %.1f m wide, %.2f m tall" % (x, z, length, width, tall))
    setv(C + "TestReset", "true"); time.sleep(4); g("time?hour=13")
    ax, az = -wz, wx      # across the wind
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=0" % (x - 5 * ax, ground(x - 5 * ax, z - 5 * az) + 1.6, z - 5 * az)); time.sleep(4)
    def gy(px, pz):
        m = re.search(r"ground: (-?\d+(?:\.\d+)?)", g("ground?x=%.2f&z=%.2f" % (px, pz))); return float(m.group(1))
    base = gy(x, z)
    views = {"along": "cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=50" % (x + ax * 3.6 + wx * 0.5, gy(x + ax * 3.6, z + az * 3.6) + 1.1, z + az * 3.6 + wz * 0.5, x, base + 0.15, z),
             "above": "cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=50" % (x + wx * 3.0, base + 3.5, z + wz * 3.0, x, base, z)}
    for _ in range(3):
        g("press?action=jump&ms=200"); time.sleep(2)
        if "isSittingLocal=True" not in g("player"): break
    g("time?hour=13"); time.sleep(1)
    for n, v in views.items(): g("shot?file=alive-cut-%s-0&%s" % (n, v))
    g("walk?x=%.2f&z=%.2f&speed=1.4" % (x + 6 * ax, z + 6 * az), t=30)
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=0" % (x + 9 * ax + wx * 4, gy(x + 9 * ax + wx * 4, z + 9 * az + wz * 4) + 1.6, z + 9 * az + wz * 4)); time.sleep(3)
    g("time?hour=13"); time.sleep(1)
    for n, v in views.items(): g("shot?file=alive-cut-%s-1&%s" % (n, v))


def gnd(x, z):
    m = re.search(r"ground: (-?\d+(?:\.\d+)?)", g("ground?x=%.2f&z=%.2f" % (x, z))); return float(m.group(1)) if m else ground(x, z)


if "roofs" in parts:
    # a cabin of the hamlet through a thaw and a storm: its roof and the posts round it lose their snow and get it back
    m = re.search(r"\| (-?[\d.]+), (-?[\d.]+), (-?[\d.]+)", g("find?name=Cabin%20Hamlet%202&max=1"))
    hx, hy, hz = (float(v) for v in m.groups())
    camx, camz = hx - 9.0, hz - 9.0
    stand(camx - 3, camz - 3)
    cam = "cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=55" % (camx, gnd(camx, camz) + 2.0, camz, hx, gnd(hx, hz) + 2.0, hz)
    setv(C + "TestReset", "true"); time.sleep(4); g("time?hour=13"); time.sleep(3)
    g("shot?file=alive-roof-0&" + cam)
    setv(C + "ForceSun", 1); setv(C + "Rate", rate)
    for k in (1, 2, 3):
        time.sleep(7); g("time?hour=13"); time.sleep(0.3); g("shot?file=alive-roof-%d&%s" % (k, cam))
    setv(C + "ForceSun", 0); setv("WinterWalk.WeatherDriver.ForceBlizzard", 1); setv(C + "Rate", rate / 2)
    for k in (4, 5):
        time.sleep(9); g("time?hour=13"); time.sleep(0.3); g("shot?file=alive-roof-%d&%s" % (k, cam))
    setv("WinterWalk.WeatherDriver.ForceBlizzard", 0); setv(C + "Rate", 1)

if "brush" in parts:
    # the test player walks into a fir's low boughs; shot from beside the fir before and after
    stand(fx - 3, fz - 3)
    setv(C + "TestReset", "true"); time.sleep(4); g("time?hour=13")
    me = re.search(r"position \((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)", g("player"))
    px, pz = float(me.group(1)), float(me.group(3))
    best = None
    for line in open(os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.dressing")):
        if not line.startswith("fir:"): continue
        f = line.split("\t"); mdl = int(f[0][4:])
        if 30 <= mdl < 38: continue
        tall = (4.5 + mdl // 2 if mdl < 20 else 7 + (mdl - 20) // 2 * 2.5 if mdl < 30 else 9 + (mdl - 38) // 2 * 2.5) * float(f[7])
        x, z = float(f[1]), float(f[3]); d = math.hypot(x - px, z - pz)
        if tall >= 7 and d < 40 and (best is None or d < best[0]): best = (d, x, z, tall)
    _, tx, tz, tall = best
    print("fir at %.1f, %.1f, %.1f m tall" % (tx, tz, tall))
    stand(tx - 6, tz)
    cam = "cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=55" % (tx - 3.5, gnd(tx - 3.5, tz - 4) + 1.4, tz - 4, tx, gnd(tx, tz) + 1.6, tz)
    g("time?hour=13"); time.sleep(1); g("shot?file=alive-brush-0&" + cam)
    g("walk?x=%.2f&z=%.2f&speed=1.4" % (tx - 0.7, tz), t=20)
    time.sleep(2.5); g("shot?file=alive-brush-1&" + cam)
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=0" % (tx - 8, gnd(tx - 8, tz) + 1.6, tz)); time.sleep(3)
    g("time?hour=13"); time.sleep(1); g("shot?file=alive-brush-2&" + cam)
    print(getv("WinterWalk.TreeSnow.State")[:220]); print(getv("WinterWalk.TreeSnow.Last"))

def player_at():
    m = re.search(r"position \((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)", g("player"))
    return tuple(float(v) for v in m.groups())


def fir_list():
    out = []
    for line in open(os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.dressing")):
        if not line.startswith("fir:"): continue
        f = line.split("\t"); mdl = int(f[0][4:])
        if 30 <= mdl < 38: continue
        tall = (4.5 + mdl // 2 if mdl < 20 else 7 + (mdl - 20) // 2 * 2.5 if mdl < 30 else 9 + (mdl - 38) // 2 * 2.5) * float(f[7])
        share = 0.3 if mdl < 20 else 0.19 if mdl < 30 else 0.22
        out.append((float(f[1]), float(f[3]), tall, max(0.8, tall * share)))
    return out


if "film" in parts:
    # videos/snow_alive.mp4: a drift field through a thaw and a storm (the weather at many times its pace), the test player
    # wading through a drift with the camera following, and walking into a fir's low boughs and out again, in slow
    # motion. The dinosaurs are put away meanwhile (they wander into the frame).
    import threading
    film = Scene("snow_alive", 12)
    g("active?name=Dinosaurs&on=0")
    try:
        def frames(n, look, fov=58, pause=0.0):
            for _ in range(n):
                film.shot(look[0], look[1], fov)
                if pause: time.sleep(pause)
        def walking(to, look, fov=58, speed=1.5):
            w = threading.Thread(target=lambda: g("walk?x=%.2f&z=%.2f&speed=%.2f" % (to[0], to[1], speed), t=60))
            w.start()
            while w.is_alive(): film.shot(look[0], look[1], fov)
        # 1. the field
        wide = ((cx, gnd(cx, cz) + 1.25, cz), (fx, gnd(fx, fz) + 0.15, fz))
        stand(cx - 4.0 * math.sin(side), cz - 4.0 * math.cos(side))
        setv(C + "TestReset", "true"); time.sleep(4); g("time?hour=12"); time.sleep(2)
        frames(16, wide)
        setv(C + "ForceSun", 1); setv(C + "Rate", 45)
        frames(66, wide)
        setv(C + "ForceSun", 0); setv(C + "Rate", 20); setv("WinterWalk.WeatherDriver.ForceBlizzard", 1)
        frames(56, wide)
        setv("WinterWalk.WeatherDriver.ForceBlizzard", 0); setv(C + "Rate", 1)
        frames(10, wide, 58, 0.3)
        # 2. a big round drift nobody has walked through, waded through its middle, the camera behind the wader
        rows = [l.split("\t") for l in open(os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.drifts")) if not l.startswith("#")]
        pick = None
        for r in sorted(rows, key=lambda r: math.hypot(float(r[0]) - fx, float(r[1]) - fz)):
            x, z, length, width, tall, ridge = (float(v) for v in r[:6])
            if ridge or tall < 0.5 or width < 1.1 or math.hypot(x - fx, z - fz) > 60: continue
            setv("WinterWalk.SnowTrails.ProbeX", x); setv("WinterWalk.SnowTrails.ProbeZ", z)
            if "no track" not in getv("WinterWalk.SnowTrails.ProbeHere"): continue
            pick = (x, z, tall, float(r[6]), float(r[7])); break
        dx, dz, dtall, wx, wz = pick
        print("wading through the drift at %.1f, %.1f (%.2f m tall)" % (dx, dz, dtall))
        ax, az = -wz, wx      # across the wind: through its middle
        start, end = (dx - 4.5 * ax, dz - 4.5 * az), (dx + 4.5 * ax, dz + 4.5 * az)
        stand(*start)
        g("time?hour=12")
        def chase():
            px, py, pz = player_at()
            return ((px - ax * 2.4 + wx * 1.3, py + 0.9, pz - az * 2.4 + wz * 1.3), (px + ax * 1.0, py - 0.55, pz + az * 1.0))
        for _ in range(6): film.shot(*chase(), 64)
        setv("UnityEngine.Time.timeScale", 0.4)
        try:
            w = threading.Thread(target=lambda: g("walk?x=%.2f&z=%.2f&speed=1.2" % end, t=60))
            w.start()
            while w.is_alive(): film.shot(*chase(), 64)
            for _ in range(6): film.shot(*chase(), 64)
        finally:
            setv("UnityEngine.Time.timeScale", 1)
        # looking back at the cut through it
        back = ((end[0] + ax * 1.5 + wx * 1.2, gnd(end[0], end[1]) + 1.7, end[1] + az * 1.5 + wz * 1.2), (dx, gnd(dx, dz) + 0.2, dz))
        frames(14, back, 55)
        # 3. a fir of 7 to 11 m near the field that can be walked into from one side with a clear view of that side from
        # 6.5 m, 45 degrees off the way in
        firs = fir_list()
        target = None
        def clear_of(px, pz, x, z, pad):
            for (ox, oz, ot, oc) in firs:
                if (ox, oz) == (x, z) or ot < 2: continue
                if math.hypot(ox - px, oz - pz) < oc + pad: return False
            return True
        def sight(camx, camz, x, z):
            for (ox, oz, ot, oc) in firs:
                if (ox, oz) == (x, z) or ot < 2: continue
                t = max(0.0, min(1.0, ((ox - camx) * (x - camx) + (oz - camz) * (z - camz)) / ((x - camx) ** 2 + (z - camz) ** 2)))
                if t < 0.9 and math.hypot(ox - (camx + (x - camx) * t), oz - (camz + (z - camz) * t)) < oc * 0.8: return False
            return True
        for (x, z, tall, crown) in sorted(firs, key=lambda f: math.hypot(f[0] - fx, f[1] - fz)):
            if not 7 <= tall <= 11 or math.hypot(x - fx, z - fz) > 150: continue
            for k in range(8):
                ang = k * math.pi / 4
                ux, uz = math.cos(ang), math.sin(ang)      # the way in comes from here
                for turn in (math.pi / 4, -math.pi / 4):
                    vx, vz = math.cos(ang + turn), math.sin(ang + turn)
                    camx, camz = x + vx * 6.5, z + vz * 6.5
                    if not (clear_of(camx, camz, x, z, 0.8) and clear_of(x + ux * 4.0, z + uz * 4.0, x, z, 0.6) and clear_of(x + ux * 2.0, z + uz * 2.0, x, z, 0.4)): continue
                    if not sight(camx, camz, x, z): continue
                    if abs(gnd(camx, camz) - gnd(x, z)) > 1.5 or abs(gnd(x + ux * 4, z + uz * 4) - gnd(x, z)) > 1.2: continue
                    target = (x, z, tall, ux, uz, camx, camz); break
                if target: break
            if target: break
        tx, tz, tall, ux, uz, camx, camz = target
        print("brushing the fir at %.1f, %.1f (%.1f m)" % (tx, tz, tall))
        gy = gnd(tx, tz)
        look = ((camx, gnd(camx, camz) + 2.2, camz), (tx + ux * 0.4, gy + 1.7, tz + uz * 0.4))
        stand(tx + ux * 4.0, tz + uz * 4.0)
        g("time?hour=12"); frames(8, look, 60)
        setv("UnityEngine.Time.timeScale", 0.35)
        try:
            walking((tx + ux * 0.6, tz + uz * 0.6), look, 60, 1.3)
            frames(30, look, 60)
            walking((tx + ux * 4.0, tz + uz * 4.0), look, 60, 1.3)
        finally:
            setv("UnityEngine.Time.timeScale", 1)
        frames(14, look, 60)
        film.encode()
    finally:
        g("active?name=Dinosaurs&on=1")
    print(getv("WinterWalk.TreeSnow.State")[:220]); print(getv("WinterWalk.SnowEffects.State")[:160])

if "reset" in parts or "cycle" in parts or "film" in parts:
    setv(C + "TestReset", "true"); setv(C + "Rate", 1)
setv(C + "ForceSun", -1); setv("WinterWalk.WeatherDriver.ForceBlizzard", -1)
