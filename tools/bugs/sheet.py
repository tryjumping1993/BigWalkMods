"""A contact sheet of ledger pictures, for looking over many at once: shots/bugs/sheet-<tag>.jpg.

  python sheet.py [--tag day] [--cols 3] [keys...]
"""
import argparse, json, os
from PIL import Image, ImageDraw

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
ap = argparse.ArgumentParser()
ap.add_argument("keys", nargs="*")
ap.add_argument("--tag", default="day")
ap.add_argument("--cols", type=int, default=3)
ap.add_argument("--width", type=int, default=640)
a = ap.parse_args()
ledger = json.load(open(os.path.join(REPO, "docs", "visual-bugs", "ledger.json"), encoding="utf-8"))
items = [(k, e[a.tag]) for k, e in sorted(ledger["marks"].items(), key=lambda kv: kv[1].get("mark", 0))
         if a.tag in e and (not a.keys or any(p in k for p in a.keys))]
w = a.width; h = w * 9 // 16
rows = (len(items) + a.cols - 1) // a.cols
sheet = Image.new("RGB", (a.cols * w, rows * (h + 22)), (20, 20, 24))
d = ImageDraw.Draw(sheet)
for i, (k, p) in enumerate(items):
    im = Image.open(os.path.join(REPO, p)).convert("RGB").resize((w, h))
    x, y = (i % a.cols) * w, (i // a.cols) * (h + 22)
    sheet.paste(im, (x, y + 22))
    d.text((x + 6, y + 4), k.split("-")[-1] + "  " + ledger["marks"][k].get("category", ""), fill=(240, 240, 240))
out = os.path.join(REPO, "shots", "bugs", "sheet-%s.jpg" % a.tag)
sheet.save(out, quality=85)
print(out)
