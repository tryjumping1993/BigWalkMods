"""Stills of the mine's rooms from inside, for the seams where a wall meets a tunnel (from the running game, bwm.ps1 play):
the halt chamber's two tunnel openings and the adit's doorway from both sides, the hall's two openings. The player is
set down near each first (the mine's lamps and room lights follow the player's camera). Into shots/rooms-*.png.

  python tools/record/roomstills.py
"""
import os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rec import g

# (name, where the player stands, camera, target): places from the release-S lap (lapS.csv)
SHOTS = [
    ("halt-in", (-1490, 76.0, -1174.5), (-1492, 75.6, -1167.5), (-1476, 74.6, -1170.0)),
    ("halt-out", (-1490, 76.0, -1174.5), (-1486, 75.6, -1172.5), (-1505, 76.6, -1170.0)),
    ("adit-room", (-1490, 76.0, -1174.5), (-1484, 75.4, -1175.0), (-1484, 75.0, -1163.0)),
    ("adit-inside", (-1490, 76.0, -1174.5), (-1484, 75.4, -1160.5), (-1484, 75.0, -1172.0)),
    ("hall-in", (-1192, 33.0, -1306), (-1197, 32.6, -1299.0), (-1168, 32.2, -1317.0)),
    ("hall-out", (-1192, 33.0, -1306), (-1197, 32.6, -1299.0), (-1222, 32.2, -1298.0)),
]

g("render?awake=1")
g("active?name=GameOverlay&on=0")
stood = None
for name, stand, cam, tgt in SHOTS:
    if stand != stood:
        g("teleport?x=%.1f&y=%.1f&z=%.1f" % stand)
        time.sleep(4.0)
        stood = stand
    print(g("shot?file=rooms-%s&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f" % ((name,) + cam + tgt)).strip())
    time.sleep(2.0)
