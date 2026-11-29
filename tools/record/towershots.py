"""Stills of the towers and their radios from the running game (bwm.ps1 play), into shots/towers-*.png and a sheet in
Z:/Temp/claude/BigWalkMods/towers-sheet.jpg: each tower from 30 m off at eye height and its radio from 4 m.

  python tools/record/towershots.py
"""
import math, os, sys, time
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rec import g, find

TOWERS = [("Tree", "Fixed Radio Tower Tree"), ("Airport", "Fixed Radio Tower Airport"), ("Mine", "Fixed Radio Tower Mine"),
          ("Train", "Fixed Radio Tower Train"), ("Summit", "Fixed Radio Tower Summit")]

g("time?hour=13"); g("render?awake=1"); g("active?name=GameOverlay&on=0")
names = []
for label, mark in TOWERS:
    try:
        path, p = find(mark.split("/")[-1])
    except SystemExit:
        print("no", mark); continue
    g("teleport?x=%.1f&y=%.1f&z=%.1f" % (p[0], p[1] + 1.5, p[2] + 3)); time.sleep(4)
    g("time?hour=13")
    # the radio, from 4 m in front of the mark (its +z is unknown here: shoot from two sides and keep both)
    for k, (dx, dz) in enumerate([(0, 4), (0, -4)]):
        n = "towers-%s-radio%d" % (label.lower(), k)
        print(g("shot?file=%s&cx=%.1f&cy=%.1f&cz=%.1f&tx=%.1f&ty=%.1f&tz=%.1f" % (n, p[0] + dx, p[1] + 1.4, p[2] + dz, p[0], p[1] + 0.6, p[2])).strip()); names.append(n); time.sleep(2)
    n = "towers-%s-far" % label.lower()
    print(g("shot?file=%s&cx=%.1f&cy=%.1f&cz=%.1f&tx=%.1f&ty=%.1f&tz=%.1f" % (n, p[0] + 22, p[1] + 3, p[2] + 22, p[0] - 4, p[1] + 7, p[2] - 4)).strip()); names.append(n); time.sleep(2)

from PIL import Image
ims = [Image.open(os.path.join(r"Z:\Programming\BigWalkMods\shots", n + ".png")).convert("RGB").resize((480, 270)) for n in names]
cols = 3
sheet = Image.new("RGB", (480 * cols, 270 * ((len(ims) + cols - 1) // cols)))
for i, im in enumerate(ims): sheet.paste(im, ((i % cols) * 480, (i // cols) * 270))
sheet.save(r"Z:\Temp\claude\BigWalkMods\towers-sheet.jpg", quality=86)
print("sheet:", len(ims), "views")
