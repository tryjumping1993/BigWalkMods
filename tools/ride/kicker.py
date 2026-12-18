# Ride a terrain park kicker: from 'above' metres up its line, free down the fall line over its lip. Reports the speed at
# the lip, the time in the air, how high over the snow, where the rider came down and what speed was left.
import sys, time, math, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from common import get, setv, pos, g, put, gear_off
from runs import point, half, K, load, sampler, LAND
KICKERS = {'lower': (962 * K, -0.25, 1.0, 6.0)}
which, gear, above = sys.argv[1], int(sys.argv[2]), float(sys.argv[3])
along, offset, lip, length = KICKERS[which]; c = offset * half(2, along); H = sampler(load(LAND))
foot = point(2, along, c); lipAt = point(2, along + length, c); start = point(2, along - above, c); beyond = point(2, along + length + 45, c)
for k in ('DinoDriver.Peaceful', 'DinoDriver.MonsterOff', 'DinoDriver.MothOff'): setv(k, 'true')
g('render?awake=1'); gear_off(); put(start[0], start[1]); setv('SkiDriver.Gear', gear); time.sleep(0.8)
d = (lipAt[0] - foot[0], lipAt[1] - foot[1]); L = math.hypot(*d); d = (d[0] / L, d[1] / L)
# the line to ride: down the run at the kicker's place across it, then straight along the kicker's own axis from 16 m above it
path = [point(2, along - above + k * 4.0, c) for k in range(int(max(0, above - 20) / 4) + 1)] + [(foot[0] - d[0] * 16, foot[1] - d[1] * 16), foot, lipAt, (lipAt[0] + d[0] * 60, lipAt[1] + d[1] * 60)]
LOOK = 9.0
def aim(p):
    best = None; run = 0; seg = []
    for k in range(len(path) - 1):
        ax, az = path[k]; bx, bz = path[k + 1]; lx, lz = bx - ax, bz - az; ln = math.hypot(lx, lz) or 1e-6
        t = max(0, min(1, ((p[0] - ax) * lx + (p[2] - az) * lz) / ln / ln)); dd = math.hypot(p[0] - ax - lx * t, p[2] - az - lz * t)
        if best is None or dd < best[0] - 1e-6: best = (dd, run + t * ln)
        seg.append((run, ln, ax, az, lx, lz)); run += ln
    want = best[1] + LOOK
    for r0, ln, ax, az, lx, lz in seg:
        if want <= r0 + ln: f = (want - r0) / ln; return ax + lx * f, az + lz * f
    return path[-1]
setv('SkiDriver.TestPush', 1)
t0 = time.time(); rows = []; pushed = True
while time.time() - t0 < 30:
    p = pos(); to = aim(p); setv('SkiDriver.TestToX', to[0]); setv('SkiDriver.TestToZ', to[1]); al = (p[0] - foot[0]) * d[0] + (p[2] - foot[1]) * d[1]; ac = (p[0] - foot[0]) * d[1] - (p[2] - foot[1]) * d[0]
    sp = float(get('SkiDriver.Speed') or 0); st = get('SkiDriver.State')
    if pushed and sp > 4.5: setv('SkiDriver.TestPush', 0); pushed = False
    rows.append((time.time() - t0, al, ac, p[1] - H(p[0], p[2]) - 0.75, sp, st))
    if al > length + 60 or (len(rows) > 20 and al > -above + 3 and all(r[4] < 0.3 for r in rows[-8:])): break
gear_off()
air = [r for r in rows if 'air' in r[5] and r[1] > length - 1.5]; before = [r for r in rows if r[1] <= length and r[1] > -2]; onramp = [r for r in rows if 0 <= r[1] <= length]
name = 'skis' if gear == 1 else 'a board'
if not air: print('%s kicker on %s from %g m above: NO FLIGHT; ended at %.1f m along its line, %+.1f across (%s)' % (which, name, above, rows[-1][1], rows[-1][2], rows[-1][5]))
else:
    after = [r for r in rows if r[0] > air[-1][0]]
    print('%s kicker on %s from %g m above: %.1f m/s at the lip (crossed %+.1f m off its middle), %.1f s in the air, %.1f m over the snow at most, down %.0f m past the lip at %.1f m/s, %s' % (
        which, name, above, (before[-1][4] if before else 0), (onramp[-1][2] if onramp else float('nan')), air[-1][0] - air[0][0], max(r[3] for r in air), (after[0][1] if after else air[-1][1]) - length, (after[0][4] if after else 0),
        ('rode on: %.1f m/s %.0f m past the lip' % (after[-1][4], after[-1][1] - length)) if after else 'nothing after'))
if os.environ.get('TRACE'):
    for r in rows[::3]: print('   %5.1f s  along %6.1f  across %+5.1f  over the snow %4.1f  %4.1f m/s  %s' % r)
