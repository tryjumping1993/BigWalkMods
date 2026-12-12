# Downhill's course for each gear and handling, as slalom.py: through each row's chosen lane (worst: the outside lanes,
# left and right in turn; random: seeded deals), each row crossed within the lane's half-width, then the finish arch.
# The test skier is alone, so the puzzle itself lights nothing (it counts pairs): this checks the course and the handling.
import sys, time, re, math, random, os
from pilot import Pilot
from common import get, setv, pos, put, g
def at(prefix):
    out = []
    for line in g("find?name=%s&max=40" % prefix.replace(' ', '%20')).split(chr(10)):
        if line.startswith('Downhill/' + prefix):
            m = re.search(r'\| ([-\d.]+), ([-\d.]+), ([-\d.]+)', line)
            out.append((float(m.group(1)), float(m.group(3))))
    return out
start = at("Start Lane")[0]; finish = at("Finish Lane")[0]
rows = []; prevmid = start
for r in range(1, 7):
    lanes = at("Lane %d " % r)
    if len(lanes) != 3: break
    mx, mz = sum(l[0] for l in lanes) / 3, sum(l[1] for l in lanes) / 3
    dx, dz = mx - prevmid[0], mz - prevmid[1]; n = math.hypot(dx, dz); dx, dz = dx / n, dz / n
    ax, az = dz, -dx                                         # across, to the skier's right looking down
    lanes.sort(key=lambda l: (l[0] - mx) * ax + (l[1] - mz) * az)
    L, M, R = lanes
    bx, bz = R[0] - L[0], R[1] - L[1]; n = math.hypot(bx, bz)
    rows.append((L, M, R, (bx / n, bz / n), n / 2))
    prevmid = (mx, mz)
PILOT = os.environ.get('PILOT', '1') == '1'
DEAL = sys.argv[3] if len(sys.argv) > 3 else "worst"
HALF = float(sys.argv[4]) if len(sys.argv) > 4 else 2.0
def make_plan(rng):
    lanes = [(0 if i % 2 == 0 else 2) for i in range(len(rows))] if DEAL == "worst" else [1] * len(rows) if DEAL == "middle" else [rng.randrange(3) for _ in rows]
    return [("row %d %s" % (i + 1, "LMR"[lanes[i]]), rows[i][lanes[i]], i) for i in range(len(rows))] + [("finish", finish, -1)]
def run(proto, gear, seed=0):
    plan = make_plan(random.Random(seed))
    setv("SkiDriver.Gear", 0); setv("SkiDriver.Prototype", "true" if proto else "false"); setv("SkiDriver.TestPush", 0)
    # set down on the run 25 m above row 1, on the line from the start pad
    # 30 m up the run from row 1's middle, square to the row (the start pad is off the run: a skier walks onto it)
    m1 = rows[0][1]; ax0, az0 = rows[0][3]; dx, dz = -az0, ax0
    if dx * (rows[1][1][0] - m1[0]) + dz * (rows[1][1][1] - m1[1]) < 0: dx, dz = -dx, -dz
    s0 = (m1[0] - dx * 30, m1[1] - dz * 30)
    setv("SkiDriver.TestToX", m1[0]); setv("SkiDriver.TestToZ", m1[1])
    put(s0[0], s0[1]); time.sleep(1)
    setv("SkiDriver.Gear", gear)
    pilot = Pilot(); k = 0; results = []; t0 = time.time(); speeds = []; last = (dx, dz)
    while k < len(plan) and time.time() - t0 < 120:
        name, tgt, ri = plan[k]
        p = pos(); sp = float(get("SkiDriver.Speed") or 0); speeds.append(sp)
        if ri >= 0:
            ax, az = rows[ri][3]
        else:
            ax, az = last[1], -last[0]
        ux, uz = -az, ax
        if ux * last[0] + uz * last[1] < 0: ux, uz = -ux, -uz
        aim, along, _ = pilot.aim(p, tgt, (ax, az), (ux, uz)) if PILOT else (None, (p[0] - tgt[0]) * ux + (p[2] - tgt[1]) * uz, 0)
        if not PILOT: aim = (tgt[0] + ux * 6, tgt[1] + uz * 6) if along > -10 else tgt
        setv("SkiDriver.TestToX", aim[0]); setv("SkiDriver.TestToZ", aim[1])
        setv("SkiDriver.TestPush", 1 if sp < SLOW else (-1 if sp > FAST else 0))
        if along >= 0:
            off = (p[0] - tgt[0]) * ax + (p[2] - tgt[1]) * az
            lim = HALF if ri >= 0 else 4.0
            results.append((name, round(off, 2), abs(off) <= lim, round(sp, 1)))
            last = (ux, uz); k += 1
        time.sleep(0.04)
    setv("SkiDriver.TestPush", 0); setv("SkiDriver.Gear", 0)
    ok = len(results) == len(plan) and all(r[2] for r in results)
    print("%-5s %-5s %s | %s | max speed %.1f | %.0f s" % ("proto" if proto else "old", "skis" if gear == 1 else "board", "ALL LANES" if ok else "MISSED",
          "  ".join("%s %+.1f%s" % (r[0], r[1], "" if r[2] else "!") for r in results), max(speeds) if speeds else 0, time.time() - t0), flush=True)
    return ok
SLOW, FAST = (float(sys.argv[1]), float(sys.argv[2])) if len(sys.argv) > 2 else (8.0, 11.0)
setv("Unlocks.ForceAll", "true")
print("rows:", len(rows), " ".join("%.1f m" % (r[4] * 2) for r in rows), flush=True)
for seed in ([0] if DEAL in ('worst', 'middle') else [11, 22]):
    for proto in (False, True):
        for gear in (1, 2):
            run(proto, gear, seed)
