# Big Air with each gear and each handling: the speed at the lip and whether the lane's window counted
import sys, time, re, math, os
from common import get, setv, pos, put, stand, g, ground

from pathlib import Path
LOG = str(Path(__file__).resolve().parents[2] / 'profile' / 'BepInEx' / 'LogOutput.log')
def at(name):
    r = g("find?name=%s&max=40" % name.replace(' ', '%20'))
    for line in r.split(chr(10)):
        if line.startswith('BigAir/'):
            m = re.search(r'\| ([-\d.]+), ([-\d.]+), ([-\d.]+)', line)
            if m: return tuple(float(x) for x in m.groups())
    raise RuntimeError('no BigAir object ' + name)
gates = [at("Gate Red"), at("Gate Green"), at("Gate Gold")]
rx, rz = gates[2][0] - gates[0][0], gates[2][2] - gates[0][2]; L = math.hypot(rx, rz); rx, rz = rx / L, rz / L
dx, dz = -rz, rx                       # down the run: right = (down.y, -down.x)
# make sure "down" points from the hut towards the gates
hut = at("Hut Switch")
if (gates[1][0] - hut[0]) * dx + (gates[1][2] - hut[2]) * dz < 0: dx, dz = -dx, -dz
XC = [8.13, 8.0, 7.75]                 # each window's centre past its lip (the build's report)
names = ["Red", "Green", "Gold"]
print("down the run (%.3f, %.3f); hut %.0f m above the gates along it" % (dx, dz, (gates[1][0]-hut[0])*dx + (gates[1][2]-hut[2])*dz))

def logsize(): return os.path.getsize(LOG)
def newlog(since):
    with open(LOG, 'rb') as f:
        f.seek(since); return f.read().decode('utf-8', 'replace')

def reset_puzzle():
    g("puzzle?name=BigAir&do=stop"); time.sleep(1.0); r = g("puzzle?name=BigAir&do=start"); time.sleep(1.0); return r

# wake the puzzle's switch once (a puzzle starts only when all its start switches have woken)
put(hut[0] + 2, hut[2] + 2); time.sleep(3)
print(reset_puzzle()[:80])

rows = []
for proto in (False, True):
    for gear in (1, 2):
        for i in range(3):
            gx, gy_, gz = gates[i]
            lip = (gx - dx * XC[i], gz - dz * XC[i])
            start = (lip[0] - dx * 62, lip[1] - dz * 62)
            setv("SkiDriver.Gear", 0); setv("SkiDriver.Prototype", "true" if proto else "false"); setv("SkiDriver.TestPush", 0)
            setv("SkiDriver.TestToX", gx + dx * 40); setv("SkiDriver.TestToZ", gz + dz * 40)
            put(start[0], start[1]); reset_puzzle()
            since = logsize()
            setv("SkiDriver.Gear", gear); setv("SkiDriver.TestPush", 1)
            t0 = time.time(); lipspeed = None; peak = 0; flew = 0; prev = None
            while time.time() - t0 < 22:
                p = pos(); sp = float(get("SkiDriver.Speed") or 0); peak = max(peak, sp)
                along = (p[0] - lip[0]) * dx + (p[2] - lip[1]) * dz
                # look 12 m ahead on the lane's centre line, as a rider would (a fixed far point let the fall line drift them 2 m)
                if along < -2: setv("SkiDriver.TestToX", lip[0] + dx * (along + 12)); setv("SkiDriver.TestToZ", lip[1] + dz * (along + 12))
                st = get("SkiDriver.State")
                if 'in the air' in st: flew += 1
                if lipspeed is None and along > -0.6: lipspeed = sp; lipside = (p[0]-lip[0])*rx + (p[2]-lip[1])*rz
                if along > 25: break
                time.sleep(0.04)
            time.sleep(1.5)
            text = newlog(since)
            marks = re.findall(r'\[Tally\] Window Tally: target (\d) marked', text)
            want = str(i + 1)
            row = ("%-5s %-5s %-5s lip %5s m/s (%.1f m off the lane), peak %4.1f, air samples %2d, windows %s %s" %
                   ("proto" if proto else "old", "skis" if gear == 1 else "board", names[i], "%.1f" % lipspeed if lipspeed is not None else "-", lipside if lipspeed is not None else 0, peak, flew,
                    ",".join(marks) or "none", "OK" if want in marks else "MISSED"))
            rows.append(row); print(row, flush=True)
            setv("SkiDriver.TestPush", 0); setv("SkiDriver.Gear", 0); time.sleep(1)
for k in ("TestToX", "TestToZ"): setv("SkiDriver." + k, 0)
setv("SkiDriver.Prototype", "false")
g("puzzle?name=BigAir&do=stop")
print("\n".join(rows))
