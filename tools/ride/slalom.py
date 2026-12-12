# Slalom for each gear and handling: through the start, then one lane a row (worst: the outside lanes, left and right in
# turn; random: three seeded deals), each row crossed within its lane's half-width, then the finish, the speed held between
# SLOW and FAST by poling and braking. Run with the game hosting (bwm.ps1 play): python slalom.py 7 9 random
import sys, time, re, math
from pilot import Pilot
from common import get, setv, pos, put, g

def lane(name):
    r = g("find?name=%s&max=40" % name.replace(' ', '%20'))
    for line in r.split(chr(10)):
        if line.startswith('Slalom/' + name):
            m = re.search(r'\| ([-\d.]+), ([-\d.]+), ([-\d.]+)', line)
            return (float(m.group(1)), float(m.group(3)))
    raise RuntimeError(name)
def find_row(r, side):
    res = g("find?name=Lane%%20%d.%s&max=5" % (r, side))
    for line in res.split(chr(10)):
        if line.startswith('Slalom/Lane %d.%s' % (r, side)):
            m = re.search(r'\| ([-\d.]+), ([-\d.]+), ([-\d.]+)', line)
            return (float(m.group(1)), float(m.group(3)))
start = lane("Start Lane"); finish = lane("Finish Lane")
rows = []
for r in range(1, 7):
    L, M, R = find_row(r, 'L'), find_row(r, 'M'), find_row(r, 'R')
    ax, az = R[0] - L[0], R[1] - L[1]; n = math.hypot(ax, az); ax, az = ax / n, az / n     # across the row, L to R
    rows.append((L, M, R, (ax, az), n / 2))
# down the course at the start: towards row 1's middle
dx, dz = rows[0][1][0] - start[0], rows[0][1][1] - start[1]; n = math.hypot(dx, dz); dx, dz = dx / n, dz / n
import random, os
PILOT = os.environ.get('PILOT', '1') == '1'
DEAL = sys.argv[3] if len(sys.argv) > 3 else "worst"
def make_plan(rng):
    lanes = [(0 if i % 2 == 0 else 2) for i in range(6)] if DEAL == "worst" else [rng.randrange(3) for _ in range(6)]
    return [("start", start, 4.5)] + [("row %d %s" % (i + 1, "LMR"[lanes[i]]), rows[i][lanes[i]], 0) for i in range(6)] + [("finish", finish, 4.5)]
plan = make_plan(random.Random(0))
# a lane's half-width: half the spacing less a little (lanes of 4-4.5 m at 4.75-5.5 m spacing)
HALF = [4.5] + [2.0] * 6 + [4.5]

def run(proto, gear, seed=0):
    global plan
    plan = make_plan(random.Random(seed))
    setv("SkiDriver.Gear", 0); setv("SkiDriver.Prototype", "true" if proto else "false"); setv("SkiDriver.TestPush", 0)
    s0 = (start[0] - dx * 30, start[1] - dz * 30)
    setv("SkiDriver.TestToX", start[0]); setv("SkiDriver.TestToZ", start[1])
    put(s0[0], s0[1]); time.sleep(1)
    setv("SkiDriver.Gear", gear)
    pilot = Pilot(); k = 0; results = []; t0 = time.time(); prev = None; speeds = []
    while k < len(plan) and time.time() - t0 < 90:
        name, tgt, _ = plan[k]
        p = pos(); sp = float(get("SkiDriver.Speed") or 0); speeds.append(sp)
        # the row's direction across, and the target's place along the course
        if 1 <= k <= 6:
            ax, az = rows[k - 1][3]
        else:
            ax, az = dz, -dx
        ux, uz = -az, ax                                    # down the course here (perpendicular to the row)
        if ux * dx + uz * dz < 0: ux, uz = -ux, -uz
        aim, along, _ = pilot.aim(p, tgt, (ax, az), (ux, uz)) if PILOT else (None, (p[0] - tgt[0]) * ux + (p[2] - tgt[1]) * uz, 0)
        if not PILOT: aim = (tgt[0] + ux * 6, tgt[1] + uz * 6) if along > -8 else tgt
        setv("SkiDriver.TestToX", aim[0]); setv("SkiDriver.TestToZ", aim[1])
        push = 1 if sp < SLOW else (-1 if sp > FAST else 0)
        setv("SkiDriver.TestPush", push)
        if along >= 0:
            # crossed the row's line: how far across from the target lane's middle
            off = (p[0] - tgt[0]) * ax + (p[2] - tgt[1]) * az
            results.append((name, round(off, 2), abs(off) <= HALF[k], round(sp, 1)))
            k += 1
        time.sleep(0.04)
    setv("SkiDriver.TestPush", 0); setv("SkiDriver.Gear", 0)
    ok = len(results) == len(plan) and all(r[2] for r in results)
    print("%-5s %-5s %s | %s | max speed %.1f" % ("proto" if proto else "old", "skis" if gear == 1 else "board", "ALL LANES" if ok else "MISSED",
          "  ".join("%s %+.1f%s" % (r[0], r[1], "" if r[2] else "!") for r in results), max(speeds) if speeds else 0), flush=True)
    return ok

SLOW, FAST = (float(sys.argv[1]), float(sys.argv[2])) if len(sys.argv) > 2 else (7.0, 9.0)
setv("Unlocks.ForceAll", "true")
allok = True
# ONLY=proto:1:11 (handling old|proto, gear 1 skis or 2 board, seed) runs one combination
only = os.environ.get('ONLY', '')
for seed in ([0] if DEAL == 'worst' else [11, 22, 33]):
    for proto in (False, True):
        for gear in (1, 2):
            if only and only != "%s:%d:%d" % ("proto" if proto else "old", gear, seed): continue
            allok &= run(proto, gear, seed)
for k in ("TestToX", "TestToZ"): setv("SkiDriver." + k, 0)
setv("SkiDriver.Prototype", "false")
print("all passed" if allok else "some missed")
