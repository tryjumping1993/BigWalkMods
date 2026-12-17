"""Builds the puzzle gallery artifact in shots/gallery-site (the folder that is published): index.html and
img/<Name>-<view>.jpg, from gallery/raw/*.png (capture.py's pictures; tools/record/cavern.py stills for the Crystal
Cavern) and docs/puzzle-variety/howto.json (each puzzle's name, players and how-to lines). A puzzle whose raw
pictures are gone keeps the pictures the site already has, so one puzzle can be shot again on its own."""
import json, os, re, subprocess, sys

HERE = os.path.dirname(os.path.abspath(__file__))
RAW = os.path.join(HERE, "raw")
REPO = os.path.dirname(os.path.dirname(HERE))
SITE = os.path.join(REPO, "shots", "gallery-site")
IMG = os.path.join(SITE, "img")
FFMPEG = r"Z:\Tools\ffmpeg\ffmpeg-9.0.1-essentials_build\bin\ffmpeg.exe"
VIEWS = [("aerial", "From above"), ("start-out", "Start corner"), ("start-in", "Start corner, other side"), ("s", "From the south"), ("e", "From the east"), ("n", "From the north"), ("w", "From the west"), ("running", "Running")]
# the Crystal Cavern is under the ground: its pictures are of other things
# (indoors, or with the puzzle half played: shot by hand, 2026-12-17)
OWN_LABELS = {"SleighRun": {"n": "The workshop's shelves", "w": "The sleigh's bay", "running": "Running: the list, and three right"}, "Snowman": {"running": "A finished snowman"}, "SnowballRange": {"running": "Running: from a stand"},
    "BlizzardWalk": {"running": "Running: the order on the trays"}, "SummitShot": {"n": "The gallery's door"}, "CrystalCavern": {"aerial": "The chamber", "start-out": "The start corner and the lances", "start-in": "The altar's row", "s": "From the south wall", "e": "From the far wall", "n": "From the north wall", "w": "Coming out of the passage", "running": "Running: the row on the altar"}}

os.makedirs(IMG, exist_ok=True)
howto = json.load(open(os.path.join(REPO, "docs", "puzzle-variety", "howto.json"), encoding="utf-8"))
before = {}
old = os.path.join(SITE, "index.html")
if os.path.exists(old):
    m = re.search(r'\[\{"id": .*?\}\]', open(old, encoding="utf-8").read(), re.S)
    if m:
        try:
            before = {p["id"]: p for p in json.loads(m.group(0))}
        except ValueError:
            pass
puzzles = []
for name in sorted(k for k in howto if not k.startswith("_")):
    views = []
    for key, label in VIEWS:
        src = os.path.join(RAW, "%s-%s.png" % (name, key))
        dst = os.path.join(IMG, "%s-%s.jpg" % (name, key))
        if os.path.exists(src):
            if "--no-images" not in sys.argv:
                subprocess.run([FFMPEG, "-hide_banner", "-loglevel", "error", "-y", "-i", src, "-vf", "scale=1280:720", "-q:v", "4", dst], check=True)
        elif not os.path.exists(dst):
            continue
        views.append(key)
    if not views:
        print("no pictures for", name)
        continue
    first = os.path.join(RAW, "%s-%s.png" % (name, views[0]))
    if os.path.exists(first) and "--no-images" not in sys.argv:
        subprocess.run([FFMPEG, "-hide_banner", "-loglevel", "error", "-y", "-i", first, "-vf", "scale=400:225", "-q:v", "6", os.path.join(IMG, "%s-thumb.jpg" % name)], check=True)
    where = before.get(name, {}).get("where", "")
    log = os.path.join(RAW, name + ".log")
    if os.path.exists(log):
        line = open(log, encoding="utf-8-sig").readline()
        if " at (" in line:
            xyz = line.split(" at (")[1].split(")")[0].split(",")
            where = "%s, %s" % (xyz[0].strip().split(".")[0], xyz[2].strip().split(".")[0])
    h = howto[name]
    entry = {"id": name, "title": h["title"], "players": h["players"], "lines": h["lines"], "views": views, "where": where}
    if name in OWN_LABELS:
        entry["labels"] = OWN_LABELS[name]
    puzzles.append(entry)

page = open(os.path.join(HERE, "template.html"), encoding="utf-8").read()
page = page.replace("/*DATA*/[]", json.dumps(puzzles, ensure_ascii=False)).replace("/*VIEWS*/{}", json.dumps(dict(VIEWS)))
open(os.path.join(SITE, "index.html"), "w", encoding="utf-8").write(page)
total = sum(os.path.getsize(os.path.join(IMG, f)) for f in os.listdir(IMG))
print("%d puzzles, %d pictures, %.1f MB in %s" % (len(puzzles), len(os.listdir(IMG)), total / 1e6, SITE))
