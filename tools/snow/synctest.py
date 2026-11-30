"""How much snow a host sends a friend while players walk (winterwalk/SnowTrails.Sync.cs), tried alone from the running game
(bwm.ps1 play, hosting): the host streams its blocks to a copy of itself through Mirror's local connection (TestPeer), the
copy stays (TestPeerStay), the test player walks a loop over open snow, and the blocks sent are counted against the blocks
the walk changed; then the copy is compared with the host's own blocks.

  python tools/snow/synctest.py [--settle 3] [--seconds 60]
(--settle 0 is the old way: every change sent again at once.)
"""
import re, sys, time, os
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "record"))
from rec import g, setv, getv

def arg(name, default):
    return sys.argv[sys.argv.index(name) + 1] if name in sys.argv else default

S = "WinterWalk.SnowTrails."
settle = float(arg("--settle", "3")); seconds = float(arg("--seconds", "60"))
def num(path):
    m = re.search(r"= (-?\d+)", getv(path)); return int(m.group(1)) if m else -1
g("render?awake=1")
x0, z0 = -746.0, -900.0
g("teleport?x=%.1f&y=40&z=%.1f&yaw=0" % (x0, z0)); time.sleep(1)
m = re.search(r"ground: (-?\d+(?:\.\d+)?)", g("ground?x=%.1f&z=%.1f" % (x0, z0)))
g("teleport?x=%.1f&y=%.2f&z=%.1f&yaw=0" % (x0, float(m.group(1)) + 1.5, z0)); time.sleep(3)
for _ in range(3):
    g("press?action=jump&ms=200"); time.sleep(2)
    if "isSittingLocal=True" not in g("player"): break
setv(S + "SettleSeconds", settle); setv(S + "TestPeerStay", "true"); setv(S + "RoundTrip", "")
setv(S + "TestPeer", "true")
last, still = -1, 0      # caught up: what was sent stops growing
for _ in range(90):
    time.sleep(1)
    n = num(S + "BlocksSent")
    still = still + 1 if n == last else 0; last = n
    if still >= 3 and "caught up" in getv(S + "SyncState"): break
print("caught up: %d blocks sent to the copy" % last)
sent0 = num(S + "BlocksSent"); setv(S + "RoundTrip", "")
# a loop over the flat, out and back on a parallel line (each leg a fresh walk)
legs = [(x0 + 18, z0), (x0 + 18, z0 + 6), (x0, z0 + 6), (x0, z0 + 12), (x0 + 18, z0 + 12), (x0 + 18, z0)]
t0 = time.time(); k = 0
while time.time() - t0 < seconds:
    x, z = legs[k % len(legs)]; k += 1
    g("walk?x=%.1f&z=%.1f&speed=1.6" % (x, z), t=40)
print("walked %d legs in %.0f s; %d stamps' block changes, %d blocks changed" % (k, time.time() - t0, num(S + "ChangedCalls"), num(S + "ChangedDistinct")))
for _ in range(60):
    time.sleep(1)
    if "test copy" in getv(S + "RoundTrip") and "settling" not in getv(S + "SyncState"): break
sent = num(S + "BlocksSent") - sent0
print("settle %.1f s: %d blocks sent for %d changed (%.2f each); %d settled; %s" % (settle, sent, num(S + "ChangedDistinct"), sent / max(1, num(S + "ChangedDistinct")), num(S + "Settled"), getv(S + "RoundTrip")))
print(getv(S + "SyncState"))
setv(S + "TestPeerStay", "false")
