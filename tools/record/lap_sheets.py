"""Contact sheets of a lap recorded by ride_full.py, for looking over the whole ride.

  python lap_sheets.py <name> [every=15]

Writes Z:/Temp/claude/BigWalkMods/videos/sheets/<name>-all-NN.jpg (every 15th frame of the lap) and
<name>-mouths-NN.jpg: every second frame from 16 before to 8 after each change between daylight and tunnel, which is
where things from the surface get into the bore (a post, a tussock and a stake each showed in only three frames of
2,900, and were missed at every 15th). Each tile carries its frame number; <name>.csv gives that frame's place.
"""
import csv, glob, os, shutil, subprocess, sys
from PIL import Image, ImageDraw

OUT = r"Z:\Temp\claude\BigWalkMods\videos"
FFMPEG = r"Z:\Tools\ffmpeg\ffmpeg-9.0.1-essentials_build\bin\ffmpeg.exe"
name = sys.argv[1]
every = int(sys.argv[2]) if len(sys.argv) > 2 else 15
tmp = os.path.join(OUT, name + "-frames")
sheets = os.path.join(OUT, "sheets")
os.makedirs(sheets, exist_ok=True)
shutil.rmtree(tmp, ignore_errors=True)
os.makedirs(tmp)
n = 0
for part in sorted(glob.glob(os.path.join(OUT, name + "-[0-9][0-9].mp4"))):
    subprocess.run([FFMPEG, "-hide_banner", "-loglevel", "error", "-i", part, "-vf", "scale=384:216", "-q:v", "4", "-start_number", str(n + 1), os.path.join(tmp, "%05d.jpg")], check=True)
    n = len(os.listdir(tmp))
frames = sorted(os.listdir(tmp))
print(len(frames), "frames")


def bright(f):
    im = Image.open(os.path.join(tmp, f)).convert("L").crop((0, 0, 384, 70))      # the top third: sky, or the tunnel's roof
    h = im.histogram()
    return sum(i * c for i, c in enumerate(h)) / float(sum(h))


day = [bright(f) > 90 for f in frames]
changes = [i for i in range(1, len(day)) if day[i] != day[i - 1]]
keep = []
for c in changes:                                  # (changes a few frames apart are one mouth)
    if not keep or c - keep[-1] > 10:
        keep.append(c)
print(len(keep), "changes between daylight and tunnel")


def sheet(picks, path, cols=6, rows=5):
    made = 0
    for s in range(0, len(picks), cols * rows):
        page = Image.new("RGB", (cols * 384, rows * 216))
        draw = ImageDraw.Draw(page)
        for k, i in enumerate(picks[s:s + cols * rows]):
            x, y = (k % cols) * 384, (k // cols) * 216
            page.paste(Image.open(os.path.join(tmp, frames[i])), (x, y))
            draw.rectangle((x, y, x + 44, y + 13), fill=(0, 0, 0))
            draw.text((x + 3, y + 1), str(i + 1), fill=(255, 255, 120))
        made += 1
        page.save(path % made, quality=82)
    return made


a = sheet(list(range(0, len(frames), every)), os.path.join(sheets, name + "-all-%02d.jpg"))
near = []
for c in keep:
    near += [i for i in range(c - 16, c + 9, 2) if 0 <= i < len(frames)]
m = sheet(sorted(set(near)), os.path.join(sheets, name + "-mouths-%02d.jpg"))
print(a, "sheets of the whole lap,", m, "of the mouths, in", sheets)
shutil.rmtree(tmp, ignore_errors=True)
