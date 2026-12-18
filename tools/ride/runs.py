"""The three ski runs as WinterIslePuzzle lays them (RunSwing, RunOffset, RunCentre, RunHalf with Unity's PerlinNoise,
checked against the half-widths the builds log), and a .land height grid's heights (unity/Land/WinterIsle.land, or a trial's).
point(run, along, c) is c metres round the circle about the peak from the run's middle: that is NOT across the run (a run
swings up to 30 degrees off the line from the peak). square(run, along, x) is x metres to the rider's right, square to the
way the run goes there: use that for anything across a run.
  python tools/ride/runs.py [new.land [old.land]]    each run's tilt and bow across, rises and steep stretches along
"""
import os
import struct, math, sys
PEAK = (-1800.0, -1490.0); BEARING = 0.2323; SKIR = 975.4; K = SKIR / 1450.0
def smooth(t): t = min(1.0, max(0.0, t)); return t * t * (3 - 2 * t)
def swing(run, a): return 0.05 * math.sin(a / ((115.0 if run == 1 else 100.0 + run * 12.0) * K) + run * 2.1) * smooth((a - 300 * K) / (200 * K))
def offset(run, a):
    main = swing(1, a) * (1 - smooth((a - (SKIR - 230 * K)) / (130 * K)))
    if run == 1: return main
    join = smooth((1010 * K - a) / (380 * K)) if run == 0 else smooth((SKIR - 110 - a) / (420 * K))
    return (-0.3 if run == 0 else 0.36) * join + (main + (swing(run, a) - main) * join)
def point(run, a, c=0.0):
    ang = BEARING - (offset(run, a) + c / a)
    return (PEAK[0] + math.cos(ang) * a, PEAK[1] + math.sin(ang) * a)
def load(path):
    with open(path, 'rb') as f:
        x0, z0, cell = struct.unpack('<3f', f.read(12)); nx, nz = struct.unpack('<2i', f.read(8))
        n = (nx + 1) * (nz + 1); h = struct.unpack('<%df' % n, f.read(4 * n))
    return x0, z0, cell, nx, nz, h
def sampler(g):
    x0, z0, cell, nx, nz, h = g; row = nx + 1
    def H(x, z):
        fi, fj = (x - x0) / cell, (z - z0) / cell; i, j = int(math.floor(fi)), int(math.floor(fj)); u, v = fi - i, fj - j
        if i < 0 or j < 0 or i >= nx or j >= nz: return float('nan')
        a, b, c, d = h[j * row + i], h[j * row + i + 1], h[(j + 1) * row + i], h[(j + 1) * row + i + 1]
        return (a * (1 - u) + b * u) * (1 - v) + (c * (1 - u) + d * u) * v
    return H
P = [151,160,137,91,90,15,131,13,201,95,96,53,194,233,7,225,140,36,103,30,69,142,8,99,37,240,21,10,23,190,6,148,247,120,234,75,0,26,197,62,94,252,219,203,117,35,11,32,57,177,33,88,237,149,56,87,174,20,125,136,171,168,68,175,74,165,71,134,139,48,27,166,77,146,158,231,83,111,229,122,60,211,133,230,220,105,92,41,55,46,245,40,244,102,143,54,65,25,63,161,1,216,80,73,209,76,132,187,208,89,18,169,200,196,135,130,116,188,159,86,164,100,109,198,173,186,3,64,52,217,226,250,124,123,5,202,38,147,118,126,255,82,85,212,207,206,59,227,47,16,58,17,182,189,28,42,223,183,170,213,119,248,152,2,44,154,163,70,221,153,101,155,167,43,172,9,129,22,39,253,19,98,108,110,79,113,224,232,178,185,112,104,218,246,97,228,251,34,242,193,238,210,144,12,191,179,162,241,81,51,145,235,249,14,239,107,49,192,214,31,181,199,106,157,184,84,204,176,115,121,50,45,127,4,150,254,138,236,205,93,222,114,67,29,24,72,243,141,128,195,78,66,215,61,156,180]
P = P + P + P[:2]
def fade(t): return t * t * t * (t * (t * 6 - 15) + 10)
def grad2(h, x, y):
    h &= 15; u = x if h < 8 else y; v = y if h < 4 else (x if h in (12, 14) else 0.0)
    return (u if h & 1 == 0 else -u) + (v if h & 2 == 0 else -v)
def perlin(x, y):
    x = abs(x); y = abs(y)
    X = int(math.floor(x)) & 255; Y = int(math.floor(y)) & 255; x -= math.floor(x); y -= math.floor(y); u = fade(x); v = fade(y)
    A = P[X] + Y; B = P[X + 1] + Y
    def lerp(t, a, b): return a + t * (b - a)
    AA, AB, BA, BB = P[A], P[A + 1], P[B], P[B + 1]
    n = lerp(v, lerp(u, grad2(P[AA], x, y), grad2(P[BA], x - 1, y)), lerp(u, grad2(P[AB], x, y - 1), grad2(P[BB], x - 1, y - 1)))
    return min(1.0, max(0.0, (n + 0.69) / (0.793 + 0.69)))
def half(run, a): return (20.0 if run == 1 else 14.0) * (0.35 + 1.2 * perlin(a * 0.0065 + run * 3.1, 0.5)) + 8.0 * smooth((a - (SKIR - 330 * K)) / (170 * K))
def inv(x, z, run):
    a = math.hypot(x - PEAK[0], z - PEAK[1]); ang = math.atan2(z - PEAK[1], x - PEAK[0]); return a, (BEARING - offset(run, a) - ang) * a
LAND = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), 'unity', 'Land', 'WinterIsle.land')
def square(run, a, x):
    """a point x metres to the rider's right of the run's middle at 'a', square to the way the run goes there"""
    c = point(run, a); p0 = point(run, a - 3); p1 = point(run, a + 3); dx, dz = p1[0] - p0[0], p1[1] - p0[1]; n = math.hypot(dx, dz)
    return c[0] + dz / n * x, c[1] - dx / n * x


if __name__ == '__main__':
    A = sampler(load(sys.argv[1] if len(sys.argv) > 1 else LAND)); B = sampler(load(sys.argv[2])) if len(sys.argv) > 2 else None
    for run in (0, 1, 2):
        for H, tag in ((A, 'new'),) + (((B, 'old'),) if B else ()):
            tilt = []; bow = []
            for a in range(340, 832, 4):
                r = min(half(run, a), 14.0); hs = [H(*square(run, a, x)) for x in (-r, -r / 2, 0, r / 2, r)]
                if any(h != h for h in hs): continue
                tilt.append((abs(hs[4] - hs[0]) / (2 * r), a)); bow.append((max(abs(hs[k] - (hs[0] + (hs[4] - hs[0]) * k / 4)) for k in range(5)), a))
            t, b = max(tilt), max(bow)
            print('run %d %s: steepest across %.0f deg at %d (mean %.1f); the most bow %.1f m at %d' % (run, tag, math.degrees(math.atan(t[0])), t[1], math.degrees(math.atan(sum(x[0] for x in tilt) / len(tilt))), b[0], b[1]))
        for x in (-10, -5, 0, 5, 10):
            a = 332.0; out = []; s45 = 0
            while a < 832:
                y0 = A(*square(run, a, x)); y1 = A(*square(run, a + 1, x))
                if (y0 - y1) > math.tan(math.radians(45)): s45 += 1
                if y1 > y0 + 0.02:
                    s0 = a
                    while a < 832 and A(*square(run, a + 1, x)) > A(*square(run, a, x)) - 0.02: a += 1
                    rr = max(A(*square(run, t, x)) for t in range(int(s0), int(a) + 1)) - y0
                    if rr > 0.3: out.append('%d: %.1f m' % (s0, rr))
                a += 1
            print('   line %+3d: %s; %d m steeper than 45' % (x, ('rises at ' + ', '.join(out)) if out else 'no rise over 0.3 m', s45))
