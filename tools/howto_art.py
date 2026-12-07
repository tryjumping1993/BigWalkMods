# Paints the how-to-play board of each puzzle: unity/Assets/Textures/HowTo/<Name>.png, one a puzzle, from
# docs/puzzle-variety/howto.json (title, how many players, up to five short lines).
#
# Why pictures: the SDK's Sign shows no text in the game (its TextMeshPro has no material there), so until 2026-11-24
# no puzzle on the island said anything about itself, and players found them hard to make out. IsleKit.StartCorner
# hangs the picture on a board over each puzzle's start switch (BWM/Picture: the picture's alpha is its gloss).
#
#   python tools/howto_art.py             writes every board
#   python tools/howto_art.py --preview   also writes a contact sheet to Z:/Temp/claude/BigWalkMods/howto-preview.jpg
import json
import os
import sys

from PIL import Image, ImageDraw, ImageFont

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SOURCE = os.path.join(REPO, "docs", "puzzle-variety", "howto.json")
OUT = os.path.join(REPO, "unity", "Assets", "Textures", "HowTo")
W, H = 1024, 682                      # the board is 1.8 x 1.2 m
MARGIN = 58
GREEN = (22, 58, 40)                  # a painted board, dark so the letters carry in snow glare
CREAM = (244, 238, 220)
GOLD = (246, 196, 84)
RED = (176, 34, 30)
GLOSS = 26                            # alpha: BWM/Picture reads it as gloss (matt paint)


def font(names, size):
    for name in names:
        path = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "Fonts", name)
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default()


BOLD = ["segoeuib.ttf", "arialbd.ttf", "verdanab.ttf"]
SEMI = ["seguisb.ttf", "segoeuib.ttf", "arialbd.ttf"]


def fitted(draw, text, names, size, width):
    # the largest size up to 'size' at which the text fits the width
    while size > 18:
        f = font(names, size)
        if draw.textlength(text, font=f) <= width:
            return f
        size -= 2
    return font(names, size)


def board(entry):
    img = Image.new("RGB", (W, H), GREEN)
    d = ImageDraw.Draw(img)
    # a candy-cane border: red, then a cream line
    d.rectangle([0, 0, W - 1, H - 1], outline=RED, width=16)
    d.rectangle([20, 20, W - 21, H - 21], outline=CREAM, width=4)
    inner = W - 2 * MARGIN

    # A name plate: the puzzle's name and how many it is for. Until 2026-12-07 the board also carried the entry's
    # "lines" (what to do, step by step); the user: no prompts or helper text, "this isn't in the style of the game".
    # The lines stay in howto.json as the record of each puzzle's rules.
    title = fitted(d, entry["title"], BOLD, 150, inner)
    d.text((W / 2, H * 0.40), entry["title"], font=title, fill=GOLD, anchor="mm")
    d.line([W * 0.3, H * 0.60, W * 0.7, H * 0.60], fill=GOLD, width=5)
    players = "players: " + entry["players"]
    pf = fitted(d, players, SEMI, 64, inner * 0.7)
    d.text((W / 2, H * 0.73), players, font=pf, fill=CREAM, anchor="mm")
    size = title.size
    img.putalpha(GLOSS)
    return img, size


def main():
    with open(SOURCE, encoding="utf-8") as fh:
        data = json.load(fh)
    os.makedirs(OUT, exist_ok=True)
    made = []
    for name, entry in data.items():
        if name.startswith("_"):
            continue
        img, size = board(entry)
        img.save(os.path.join(OUT, name + ".png"))
        made.append((name, img, size))
    print("howto_art: %d boards in %s" % (len(made), OUT))
    if "--preview" in sys.argv:
        cols = 5
        rows = (len(made) + cols - 1) // cols
        sheet = Image.new("RGB", (cols * 416, rows * 280), (40, 40, 44))
        for i, (name, img, size) in enumerate(made):
            sheet.paste(img.convert("RGB").resize((408, 272)), ((i % cols) * 416 + 4, (i // cols) * 280 + 4))
        path = r"Z:\Temp\claude\BigWalkMods\howto-preview.jpg"
        os.makedirs(os.path.dirname(path), exist_ok=True)
        sheet.save(path, quality=85)
        print("  preview:", path)


if __name__ == "__main__":
    main()
