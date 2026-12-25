"""Summit Shot's call (PuzzleScripts/CallShot.cs), alone, with the game in a walk on the test save.
A ball is picked up and let go in the pen, then set over a basket while the test player stands in the gallery: only the
lit basket counts, nothing counts with nobody in the gallery, four called hits win."""
import re, sys, time
from client import g, getv, setv, standing
W = lambda x, y, z: (-1790.764 + x, 600.75 + y, -1458.152 + z)      # the house's own coordinates to the world's
B = [(-3.0, 2.8, 1.6), (2.6, 3.6, 2.2), (-0.6, 4.6, 1.2), (3.2, 5.8, 1.8)]      # x, z, the rim's height

def go(x, y, z, yaw=0):
    a = W(x, y, z); g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (*a, yaw)); time.sleep(1.2); standing()
def lit():
    t = g("parts?puzzle=SummitShot"); return sorted(set(re.findall(r"(Basket Lamp \d|Spotter Lamp)", " ".join(l for l in t.splitlines() if re.search(r"lit|\bon\b", l, re.I)))))
def balls():
    """Every loose thing lying in the pen, by its place in the house's coordinates."""
    out = []
    for l in g("find?name=VanillaItem&max=60&near=1&x=%.1f&y=%.1f&z=%.1f" % W(0, 0.3, -2)).splitlines() + g("find?name=VanillaItem&max=400").splitlines():
        m = re.match(r"VanillaItem \| (-?[\d.]+), (-?[\d.]+), (-?[\d.]+)", l)
        if m:
            p = tuple(map(float, m.groups())); h = (p[0] + 1790.764, p[1] - 600.75, p[2] + 1458.152)
            if -5 < h[0] < 5 and -0.3 < h[1] < 2 and -4 < h[2] < 0.1 and p not in out: out.append(p)
    return out
def pick():
    """Takes a ball from the tray and lets it go a little further back in the pen; where it lies then."""
    before = balls(); p = min(before, key=lambda q: abs(q[2] + 1458.8))
    for n, v in zip("XYZ", p): setv("WinterWalk.WornGear.TestHold" + n, v)
    setv("WinterWalk.WornGear.TestHold", "true"); time.sleep(1); setv("WinterWalk.WornGear.TestDrop", "true"); time.sleep(1.2)
    return [q for q in balls() if min(sum((a - b) ** 2 for a, b in zip(q, o)) for o in before) > 0.01]
def into(k, at):
    x, z, h = B[k - 1]; t = W(x, h + 0.5, z)
    return g("move?name=VanillaItem&nx=%.2f&ny=%.2f&nz=%.2f&x=%.2f&y=%.2f&z=%.2f" % (*at, *t))

if __name__ == "__main__":
    print(g("parts?puzzle=SummitShot")[:1800])
    go(0, 1.2, -3); print("in the pen, stopped:", lit())
    print(g("puzzle?name=SummitShot&do=start")); time.sleep(1.5); print("started, nobody in the gallery:", lit())
    go(1, 1.4, 7.2, 180); time.sleep(1); print("in the gallery:", lit())
    go(0, 1.2, -3); time.sleep(3); print("out again 3 s:", lit())
    def called(): return next((int(l[-1]) for l in lit() if l.startswith("Basket")), 0)
    def state(): return g("puzzle?name=SummitShot").splitlines()[0]
    thrown = []
    go(0, 1.2, -1.6, 0)
    for _ in range(5):
        new = pick(); thrown += [q for q in new if q not in thrown]
    print("let go in the pen:", len(thrown), "balls; in the tray:", len(balls()) - len(thrown))
    tray = [q for q in balls() if min(sum((a - b) ** 2 for a, b in zip(q, o)) for o in thrown) > 0.01]
    go(1, 1.4, 7.2, 180); time.sleep(.8); c = called(); print("called:", c)
    into(c, tray[0]); time.sleep(1.5); print("  a ball never thrown, into it: now called", called())
    into(c % 4 + 1, thrown.pop()); time.sleep(1.5); print("  a thrown ball into another basket: now called", called())
    while thrown and called():
        c = called(); into(c, thrown.pop()); time.sleep(1.6); print("  a thrown ball into %d: lit now %s" % (c, lit()))
    print(g("puzzle?name=SummitShot&do=status")[:80], "|", lit())
