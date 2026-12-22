"""Lays the effect pictures of two runs of tools\\review\\effectshots.ps1 side by side, one sheet a scene.

    python tools\\review\\effectsheet.py before after [scene ...] [--width 1280] [--crop x0,y0,x1,y1]

Reads shots\\effects\\<a>\\<scene>.png and shots\\effects\\<b>\\<scene>.png and writes
shots\\effects\\<a>-vs-<b>\\<scene>.jpg: the first run on the left, the second on the right, each labelled.
--crop takes the same part of both pictures (fractions of the width and height, 0 to 1) before scaling, to look
closely at one place. With no scene named, every scene both runs have.
"""
import sys
from pathlib import Path
from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]


def main(argv):
    width, crop, names = 1280, None, []
    it = iter(argv)
    for a in it:
        if a == '--width': width = int(next(it))
        elif a == '--crop': crop = [float(v) for v in next(it).split(',')]
        else: names.append(a)
    if len(names) < 2:
        print(__doc__); return 2
    first, second, scenes = names[0], names[1], names[2:]
    da, db = ROOT / 'shots' / 'effects' / first, ROOT / 'shots' / 'effects' / second
    out = ROOT / 'shots' / 'effects' / f'{first}-vs-{second}'
    out.mkdir(parents=True, exist_ok=True)
    if not scenes:
        scenes = sorted(p.stem for p in da.glob('*.png') if (db / p.name).exists())
    for scene in scenes:
        pa, pb = da / f'{scene}.png', db / f'{scene}.png'
        if not pa.exists() or not pb.exists():
            print('missing', scene); continue
        tiles = []
        for label, path in ((first, pa), (second, pb)):
            im = Image.open(path).convert('RGB')
            if crop:
                w, h = im.size
                im = im.crop((int(crop[0] * w), int(crop[1] * h), int(crop[2] * w), int(crop[3] * h)))
            im = im.resize((width, max(1, round(im.height * width / im.width))), Image.LANCZOS)
            d = ImageDraw.Draw(im)
            d.rectangle((0, 0, 14 + 9 * len(label), 26), fill=(0, 0, 0))
            d.text((8, 6), label, fill=(255, 255, 255))
            tiles.append(im)
        sheet = Image.new('RGB', (width * 2 + 6, max(t.height for t in tiles)), (30, 30, 30))
        sheet.paste(tiles[0], (0, 0)); sheet.paste(tiles[1], (width + 6, 0))
        name = scene + ('-crop' if crop else '') + '.jpg'
        sheet.save(out / name, quality=88)
        print(out / name)
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
