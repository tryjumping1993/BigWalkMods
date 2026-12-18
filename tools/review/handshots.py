"""Every island puzzle's buildings by day (aerial and four sides) and at midnight (two sides), into contact sheets.
Usage: handshots.py [names...]  (default: every puzzle the companion lists, less scenery packs)"""
import json, math, os, re, shutil, sys, time, urllib.request
from PIL import Image, ImageDraw
REPO = r"Z:\Programming\BigWalkMods"; SHOTS = os.path.join(REPO, "shots"); OUT = r"Z:\Temp\claude\BigWalkMods\hand"
SKIP = {"WinterIsle", "TheTree", "CastIronPizza", "LaCarreta", "Dinosaurs", "IslandGear", "SummitDiscGolf", "Airfield", "CrystalCavern", "FightClub", "PropHunt"}
def g(q, t=90):
    try: return urllib.request.urlopen("http://127.0.0.1:17361/" + q, timeout=t).read().decode()
    except Exception as e: return "ERR " + str(e)
def ground(x, z, fb):
    m = re.search(r"ground: (-?[0-9.]+)", g("ground?x=%.2f&z=%.2f&all=1" % (x, z)))
    return float(m.group(1)) if m else fb
def shot(name, view, cam, tgt, fov):
    r = g("shot?file=hs-%s-%s&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=%d" % (name, view, cam[0], cam[1], cam[2], tgt[0], tgt[1], tgt[2], fov))
    src = os.path.join(SHOTS, "hs-%s-%s.png" % (name, view)); dst = os.path.join(OUT, "%s-%s.png" % (name, view))
    if r.startswith("saved") and os.path.exists(src): shutil.move(src, dst); return dst
    print("  %s-%s: %s" % (name, view, r.strip()[:100])); return None
foot = json.load(open(os.path.join(REPO, "tools", "sites", "footprints.json")))
roots = {m.group(1): [float(m.group(i)) for i in (2, 3, 4)] for m in re.finditer(r"puzzle: (\S+) at (-?[0-9.]+), (-?[0-9.]+), (-?[0-9.]+)", g("status"))}
names = sys.argv[1:] or sorted(n for n in roots if n not in SKIP)
g("render?awake=1"); g("active?name=GameOverlay&on=0")
try:
    for name in names:
        x, y, z = roots[name]
        f = foot.get(name, {}).get("footprint", [30.0, 30.0]); R = max(f) / 2
        g("teleport?puzzle=" + name); time.sleep(4)
        gy = ground(x, z, y); mid = [x, gy + 2.0, z]; files = []
        for hour, views in ((13, ("aerial", "s", "e", "n", "w")), (0, ("s", "n"))):
            for key in views:
                g("time?hour=%d" % hour); time.sleep(0.4)
                if key == "aerial": cam = [x + R * 0.35, gy + R * 1.3 + 8, z - R * 0.95]; tgt = [x, gy, z]
                else:
                    dx, dz = {"s": (0, -1), "e": (1, 0), "n": (0, 1), "w": (-1, 0)}[key]
                    cx, cz = x + dx * (R * 0.85 + 5), z + dz * (R * 0.85 + 5)
                    cam = [cx, max(ground(cx, cz, gy), gy) + 2.6 + R * 0.12, cz]; tgt = mid
                files.append(shot(name, "%s%s" % ("d" if hour else "n", key), cam, tgt, 62))
        tiles = [Image.open(p).resize((640, 360)) for p in files if p]
        sheet = Image.new("RGB", (640 * 4, 360 * 2), (20, 20, 20))
        for i, t in enumerate(tiles): sheet.paste(t, ((i % 4) * 640, (i // 4) * 360))
        ImageDraw.Draw(sheet).text((8, 8), name, fill=(255, 255, 0))
        sheet.save(os.path.join(OUT, "sheet-%s.jpg" % name), quality=85)
        print(name, len(tiles), flush=True)
finally:
    g("active?name=GameOverlay&on=1"); g("time?hour=13")
