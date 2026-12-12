# A steadier test skier for slalom.py and downhill.py: it aims against where it will cross the row (from its own
# velocity), as a player allows for drift, and looks at least 12 m ahead so that a near gate does not swing it about.
import time, math
class Pilot:
    def __init__(self, gain=1.0, ahead=12.0, horizon=1.2, most=4.5):
        self.gain, self.ahead, self.horizon, self.most, self.hist = gain, ahead, horizon, most, []
    def velocity(self, p):
        now = time.time(); self.hist.append((now, p[0], p[2]))
        while len(self.hist) > 2 and now - self.hist[0][0] > 0.3: self.hist.pop(0)
        t0, x0, z0 = self.hist[0]
        dt = now - t0
        return ((p[0] - x0) / dt, (p[2] - z0) / dt) if dt > 0.05 else (0.0, 0.0)
    def aim(self, p, tgt, a, u):
        v = self.velocity(p)
        along = (p[0] - tgt[0]) * u[0] + (p[2] - tgt[1]) * u[1]
        off = (p[0] - tgt[0]) * a[0] + (p[2] - tgt[1]) * a[1]
        vu, va = v[0] * u[0] + v[1] * u[1], v[0] * a[0] + v[1] * a[1]
        pred = off + va * min(-along / vu, self.horizon) if (vu > 1.0 and along < 0) else off
        shift = max(-self.most, min(self.most, -self.gain * pred))
        look = max(self.ahead, -along)
        return (tgt[0] + u[0] * (look + along) + a[0] * shift, tgt[1] + u[1] * (look + along) + a[1] * shift), along, off
