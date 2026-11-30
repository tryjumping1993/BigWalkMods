"""The snow plan's measuring route (docs/winter-isle-snow-plan.md, stage 1): the same five places and one ski run, so
every stage is judged against the last. From the running game (bwm.ps1 play): uncapped, quality Very High, 13 h.

  python tools/perf/snowbase.py <label> [--places shore,grove,piste,summit,roofed] [--no-blizzard] [--no-ski] [--seconds 30]

At each place, in clear weather and then a forced blizzard (WeatherDriver.ForceBlizzard 1): the companion's perf over
the given seconds (mean fps, 1% low, worst frame) and an eye-level still (shots/snow-<label>-<place>-<clear|storm>.png).
The ski run: skis on (SkiDriver.Gear), straight down the fall line from the stand at the lift's top, perf while moving.
Winter Walk's own milliseconds by driver are read from the heartbeat after. Results are appended to
logs/perf-measure.log and printed as a table.
"""
import os, re, struct, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "record"))
from rec import g, setv, getv

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LAND = os.path.join(REPO, "unity", "Land", "WinterIsle.land")
d = open(LAND, "rb").read()
X0, Z0, CELL, NX, NZ = struct.unpack_from("<fffii", d, 0)
ROW = NX + 1
H = struct.unpack_from("<%df" % (ROW * (NZ + 1)), d, 20)


def ground(x, z):
    fi, fj = (x - X0) / CELL, (z - Z0) / CELL
    i, j = int(fi), int(fj); u, v = fi - i, fj - j
    return (H[j*ROW+i]*(1-u)+H[j*ROW+i+1]*u)*(1-v)+(H[(j+1)*ROW+i]*(1-u)+H[(j+1)*ROW+i+1]*u)*v


# name: (where the player stands, the yaw they face, where the still looks)
PLACES = {
    "shore": ((-478.0, -765.0), 90, (-440.0, -760.0)),          # the landing's beach, looking out over the sea
    "grove": ((-900.0, -1560.0), 0, (-900.0, -1530.0)),         # the lowland wood south of the lake
    "piste": ((-1474.0, -1438.0), 70, (-1440.0, -1420.0)),      # the stand at the lift's top, looking down the face
    "summit": ((-1795.0, -1478.0), 200, (-1810.0, -1500.0)),    # the plateau, looking at the pavilion and the pizzeria
    "roofed": ((-852.0, -606.0), 0, (-852.0, -594.0)),          # the Glass Booth's door
}


def arg(name, default=None):
    return sys.argv[sys.argv.index(name) + 1] if name in sys.argv else default


def perf(seconds):
    r = g("perf?s=%d" % seconds, t=seconds * 3 + 30)
    m = re.search(r"fps ([\d.]+) \(1% low ([\d.]+), worst ([\d.]+) ms\)", r)
    return (float(m.group(1)), float(m.group(2)), float(m.group(3))) if m else (0.0, 0.0, 0.0), r.strip().splitlines()[0][:160]


def stand(x, z, yaw):
    y = ground(x, z) + 1.6
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (x, y, z, yaw)); time.sleep(4)
    g("press?action=jump&ms=200"); time.sleep(2)
    return y


def main():
    label = sys.argv[1]
    places = arg("--places", ",".join(PLACES)).split(",")
    seconds = int(arg("--seconds", "30"))
    g("render?quality=4"); g("render?awake=1"); g("active?name=GameOverlay&on=0")
    setv("UnityEngine.Application.targetFrameRate", -1)
    rows = []
    try:
        for name in places:
            (x, z), yaw, (lx, lz) = PLACES[name]
            y = stand(x, z, yaw)
            for weather in (["clear"] if "--no-blizzard" in sys.argv else ["clear", "storm"]):
                setv("WinterWalk.WeatherDriver.ForceBlizzard", 1 if weather == "storm" else -1)
                g("time?hour=13"); time.sleep(8 if weather == "storm" else 3)
                (fps, low, worst), raw = perf(seconds)
                g("time?hour=13")
                g("shot?file=snow-%s-%s-%s&cx=%.1f&cy=%.1f&cz=%.1f&tx=%.1f&ty=%.1f&tz=%.1f" % (label, name, weather, x, y + 0.2, z, lx, ground(lx, lz) + 1.0, lz))
                rows.append((name, weather, fps, low, worst))
                print("%-7s %-5s %6.1f fps, 1%% low %6.1f, worst %5.1f ms   (%s)" % (name, weather, fps, low, worst, raw))
        setv("WinterWalk.WeatherDriver.ForceBlizzard", -1)
        if "--no-ski" not in sys.argv:
            (x, z), yaw, _ = PLACES["piste"]
            stand(x, z, yaw)
            setv("WinterWalk.SkiDriver.OffPisteSeconds", 600); setv("WinterWalk.SkiDriver.Gear", 1); setv("WinterWalk.SkiDriver.Straight", "true")
            g("press?action=moveY&value=1&ms=4000"); time.sleep(4.5)
            g("time?hour=13")
            (fps, low, worst), raw = perf(min(seconds, 20))
            speed = getv("WinterWalk.SkiDriver.Speed")
            rows.append(("ski run", "clear", fps, low, worst))
            print("ski run       %6.1f fps, 1%% low %6.1f, worst %5.1f ms   (%s; %s, %s)" % (fps, low, worst, raw, speed, getv("WinterWalk.SkiDriver.State")[:60]))
            setv("WinterWalk.SkiDriver.Gear", 0); setv("WinterWalk.SkiDriver.Straight", "false"); setv("WinterWalk.SkiDriver.OffPisteSeconds", 20)
    finally:
        setv("WinterWalk.WeatherDriver.ForceBlizzard", -1)
        setv("UnityEngine.Application.targetFrameRate", 30)
    with open(os.path.join(REPO, "logs", "perf-measure.log"), "a", encoding="utf-8") as f:
        f.write("\n%s snow route '%s' (uncapped, Very High, 13 h, %d s each)\n" % (time.strftime("%Y-%m-%d %H:%M"), label, seconds))
        for r in rows: f.write("  %-8s %-5s %6.1f fps, 1%% low %6.1f, worst %5.1f ms\n" % r)


main()
