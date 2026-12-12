"""Shared helpers for the course tests: the companion (tools/record/client.py), the player, the ground."""
import re, sys, time
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from record.client import g      # noqa: E402

def get(path): return g("get?path=WinterWalk." + path).split(' = ', 1)[-1].strip()
def setv(path, value): return g("set?path=WinterWalk.%s&value=%s" % (path, value)).strip()

def pos():
    m = re.search(r'position \(([-\d.]+), ([-\d.]+), ([-\d.]+)\)', g("player"))
    return tuple(float(x) for x in m.groups())

def ground(x, z):
    m = re.search(r'ground: (-?\d+(?:\.\d+)?)', g("ground?x=%.2f&z=%.2f" % (x, z)))
    if not m: raise RuntimeError("no ground at %.1f, %.1f" % (x, z))
    return float(m.group(1))

def stand():
    """A teleported player is seated (the game's isSittingLocal): a jump stands them up."""
    for _ in range(4):
        g("press?action=jump&ms=200"); time.sleep(2.2)
        if 'isSittingLocal=True' not in g("player"): return True
    return False

def put(x, z, up=1.5):
    g("teleport?x=%.2f&y=%.2f&z=%.2f" % (x, ground(x, z) + up, z)); time.sleep(3.5); stand()

def objects(prefix, puzzle):
    """Every object of the puzzle whose name starts so, as (x, y, z): the companion's find takes the whole world."""
    out = []
    for line in g("find?name=%s&max=60" % prefix.replace(' ', '%20')).split(chr(10)):
        if line.startswith(puzzle + '/' + prefix):
            m = re.search(r'\| ([-\d.]+), ([-\d.]+), ([-\d.]+)', line)
            if m: out.append(tuple(float(v) for v in m.groups()))
    return out

def gear_off():
    for k, v in (("SkiDriver.TestPush", 0), ("SkiDriver.TestToX", 0), ("SkiDriver.TestToZ", 0), ("SkiDriver.Gear", 0)): setv(k, v)
