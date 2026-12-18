# Slalom or Downhill as the puzzle really plays: the start, then the gate whose lamp is lit in each row, then the finish
import sys, time, re, math, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__))); sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
from common import get, setv, pos, put, g, ground
from pilot import Pilot
PZ = sys.argv[1]; gear = int(sys.argv[2]); SLOW, FAST = (7, 9) if PZ == 'Slalom' else (8, 11)
if len(sys.argv) > 4: SLOW, FAST = float(sys.argv[3]), float(sys.argv[4])
def named(q):
    out = {}
    for l in g('find?name=%s&max=120' % q.replace(' ', '%20')).split(chr(10)):
        if l.startswith(PZ + '/') and l.count('/') == 1:
            m = re.search(r'^[^/]+/(.+?) \| ([-\d.]+), ([-\d.]+), ([-\d.]+)', l)
            if m: out[m.group(1)] = (float(m.group(2)), float(m.group(4)))
    return out
def parts(extra=''): return g('parts?puzzle=%s%s' % (PZ, extra))
def lit(): return [l.split('| ')[1].strip() for l in parts().split(chr(10)) if l.startswith('lit')]
def bars(): return [l.strip() for l in parts().split(chr(10)) if l.startswith('bar') and 'Rows Bar' in l]
lanes = {k: v for k, v in named('Lane').items() if k.startswith('Lane ')}
start = named('Start Lane')['Start Lane']; finish = named('Finish Lane')['Finish Lane']
rows = sorted({int(re.match(r'Lane (\d+)', k).group(1)) for k in lanes})
g('render?awake=1'); g('time?hour=13'); setv('DinoDriver.Peaceful', 'true'); setv('DinoDriver.MonsterOff', 'true'); setv('DinoDriver.MothOff', 'true'); setv('Unlocks.ForceAll', 'true'); setv('SkiDriver.Prototype', 'true'); setv('SkiDriver.Gear', 0)
# every start switch has to have woken before the puzzle will start
for name, p in list(named('Start Switch').items()) + [('the corner', None)]:
    if p is None: g('teleport?puzzle=' + PZ)
    else: put(p[0] + 1.5, p[1] + 1.5)
    time.sleep(2.5)
g('puzzle?name=%s&do=stop' % PZ); time.sleep(1)
if PZ == 'Downhill': print(parts('&need=1').strip().split(chr(10))[-1])
print(g('puzzle?name=%s&do=start' % PZ).strip(), '| rows', rows)
def mid(r): l = [v for k, v in lanes.items() if k.startswith('Lane %d' % r)]; return (sum(a[0] for a in l) / len(l), sum(a[1] for a in l) / len(l))
def across(r):
    l = sorted((v for k, v in lanes.items() if k.startswith('Lane %d' % r)), key=lambda v: v[0] * 7 + v[1]); ax, az = l[-1][0] - l[0][0], l[-1][1] - l[0][1]; n = math.hypot(ax, az); return ax / n, az / n
m1 = mid(rows[0])
if PZ == 'Downhill':
    # the start gate stands on the pad beside the run: walk through it, then onto the run above row 1
    # set down on the pad (a player has to jump onto it: its edge is an upright 15 cm) and walked through the gate with the game's own input
    pad = named('Start Pad')['Start Pad']; wx, wz = start[0] - pad[0], start[1] - pad[1]; yaw = math.atan2(wx, wz) - math.atan2(-2, 3)
    def world(x, z): return (pad[0] + x * math.cos(yaw) + z * math.sin(yaw), pad[1] - x * math.sin(yaw) + z * math.cos(yaw))
    s1 = world(-2, 0.2); e1 = world(-2, 3)
    g('teleport?x=%f&y=%f&z=%f&yaw=%f' % (s1[0], 328.6, s1[1], math.degrees(math.atan2(e1[0] - s1[0], e1[1] - s1[1])))); time.sleep(3)
    for _ in range(4):
        g('press?action=jump&ms=200'); time.sleep(2.2)
        if 'isSittingLocal=True' not in g('player'): break
    p0 = pos(); g('press?action=moveY&ms=2600', 30); time.sleep(1.0); p = pos()
    print('walked %.1f m through the start gate | lit: %s' % (math.hypot(p[0] - p0[0], p[2] - p0[2]), [x for x in lit() if 'Live' not in x]))
    a = across(rows[0]); d = (-a[1], a[0]); m2 = mid(rows[1])
    if d[0] * (m2[0] - m1[0]) + d[1] * (m2[1] - m1[1]) < 0: d = (-d[0], -d[1])
    s0 = (m1[0] - d[0] * 30, m1[1] - d[1] * 30); plan = []
else:
    d = (m1[0] - start[0], m1[1] - start[1]); n = math.hypot(*d); d = (d[0] / n, d[1] / n)
    s0 = (start[0] - d[0] * 16, start[1] - d[1] * 16); plan = [('start', start, None)]      # (30 m up is a gondola pylon's arm)
put(s0[0], s0[1]); setv('SkiDriver.TestToX', (plan[0][1] if plan else m1)[0]); setv('SkiDriver.TestToZ', (plan[0][1] if plan else m1)[1]); time.sleep(.5)
setv('SkiDriver.Gear', gear)
MOUTH = (5 if PZ == 'Slalom' else 7) + 3.0; lined = False; mouths = []; waited = time.time()
FORCE = os.environ.get('FORCE', '').split(',') if os.environ.get('FORCE') else None
traced = 0; path = None; gone = False; worst = 0; LOOK = float(os.environ.get('LOOK', '14'))
pilot = Pilot(); results = []; t0 = time.time(); last = d; r_i = 0; speeds = []; air = 0; target = plan[0] if plan else None; failed = None
def next_row():
    if r_i >= len(rows): return ('finish', finish, None)
    r = rows[r_i]; wanted = [x for x in lit() if x.startswith('Lamp %d' % r)]
    if FORCE: wanted = ['Lamp ' + k[5:] for k in lanes if k.startswith('Lane %d ' % r) and k.endswith(FORCE[r_i])]      # (a chosen lane, whatever is lit: to study one leg)
    if not wanted: return None
    tag = wanted[0][5:]; return ('row %d %s' % (r, tag.split(' ', 1)[-1]), lanes['Lane ' + tag], r)
while time.time() - t0 < 200:
    if target is None:
        target = next_row()
        if target is None:
            if time.time() - waited > 4: failed = 'no lamp lit in row %d' % rows[r_i]; break
            p = pos(); sp = float(get('SkiDriver.Speed') or 0); setv('SkiDriver.TestPush', 1 if sp < SLOW else (-1 if sp > FAST else 0)); continue
    name, tgt, r = target
    p = pos(); sp = float(get('SkiDriver.Speed') or 0); speeds.append(sp)
    if os.environ.get('TRACE') and time.time() - traced > 0.7: traced = time.time(); print('   %5.1f s  %.1f, %.1f, %.1f  %4.1f m/s  to %s  %s | %s' % (time.time() - t0, p[0], p[1], p[2], sp, name, get('SkiDriver.State'), get('SkiDriver.Speeds')), flush=True)
    if 'in the air' in get('SkiDriver.State'): air += 1
    if r is not None: a = across(r)
    else: a = (last[1], -last[0])
    u = (-a[1], a[0])
    if u[0] * last[0] + u[1] * last[1] < 0: u = (-u[0], -u[1])
    # as a player does: on a line from where the lamp came on to the gate's mouth, then straight down the lane
    if path is None or path[2] != tgt:
        mouth = (tgt[0] - u[0] * MOUTH, tgt[1] - u[1] * MOUTH) if r is not None else tgt
        path = [(p[0], p[2]), mouth, tgt, (tgt[0] + u[0] * 12, tgt[1] + u[1] * 12)]; gone = False
    # (pure pursuit: the nearest point of the line, and LOOK metres on along it)
    best = None; run = 0
    for k in range(3):
        ax_, az_ = path[k]; bx_, bz_ = path[k + 1]; lx, lz = bx_ - ax_, bz_ - az_; ln = math.hypot(lx, lz) or 1e-6
        t = max(0, min(1, ((p[0] - ax_) * lx + (p[2] - az_) * lz) / ln / ln)); dd = math.hypot(p[0] - ax_ - lx * t, p[2] - az_ - lz * t)
        if best is None or dd < best[0] - 1e-6: best = (dd, run + t * ln)
        run += ln
    want = best[1] + LOOK; aim = path[3]; run = 0
    for k in range(3):
        ax_, az_ = path[k]; bx_, bz_ = path[k + 1]; ln = math.hypot(bx_ - ax_, bz_ - az_) or 1e-6
        if want <= run + ln: f = (want - run) / ln; aim = (ax_ + (bx_ - ax_) * f, az_ + (bz_ - az_) * f); break
        run += ln
    along = (p[0] - tgt[0]) * u[0] + (p[2] - tgt[1]) * u[1]; off = (p[0] - tgt[0]) * a[0] + (p[2] - tgt[1]) * a[1]
    if r is not None and not gone and along >= -MOUTH: gone = True; mouths.append('%+.1f' % ((p[0] - path[1][0]) * a[0] + (p[2] - path[1][1]) * a[1]))
    worst = max(worst, best[0])
    setv('SkiDriver.TestToX', aim[0]); setv('SkiDriver.TestToZ', aim[1]); setv('SkiDriver.TestPush', 1 if sp < SLOW else (-1 if sp > FAST else 0))
    if along >= 0:
        results.append('%s %+.1f m at %.1f m/s' % (name, off, sp)); last = u
        if name == 'finish': break
        if r is not None: r_i += 1
        target = None; waited = time.time(); lined = False
    time.sleep(0.03)
setv('SkiDriver.TestPush', -1); time.sleep(2.5); end = get('SkiDriver.State'); setv('SkiDriver.TestPush', 0); setv('SkiDriver.Gear', 0)
for k in ('TestToX', 'TestToZ'): setv('SkiDriver.' + k, 0)
time.sleep(1)
print('%s on %s: %s | %s' % (PZ, 'skis' if gear == 1 else 'a board', 'FAILED: ' + failed if failed else 'through', '; '.join(results)))
print('  across at each gate mouth:', ' '.join(mouths), '| furthest off its line %.1f m' % worst)
print('  %.0f s, top speed %.1f m/s, %d samples in the air, after braking: %s' % (time.time() - t0, max(speeds or [0]), air, end))
print('  ', parts().split(chr(10))[0], '|', bars())
