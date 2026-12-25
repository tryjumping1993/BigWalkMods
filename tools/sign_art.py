# Paints the words of the island's signboards: unity/Assets/Textures/Signs/<key>.png, one a sign.
#
# Why pictures: the SDK's Sign shows no text in the game (see tools/howto_art.py), so a board that must say something
# carries a painted picture instead (IsleKit.PaintedWords hangs it on a board's face with BWM/Picture: the picture's
# alpha is its gloss). The boards are 1.8 x 0.7 m (2.4 x 0.7 for the wide ones); a picture is stretched to its board.
#
#   python tools/sign_art.py      writes every sign (run it by hand after changing SIGNS; the pictures are committed)
import os

from PIL import Image, ImageDraw, ImageFont

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(REPO, "unity", "Assets", "Textures", "Signs")
RED = (150, 30, 26)
GREEN = (22, 58, 40)
CREAM = (244, 238, 220)
GOLD = (246, 196, 84)
BLUE = (28, 52, 130)
GLOSS = 26

# key: (width px, height px, ground colour, the words)
# A sign names the thing and no more (the user, 2026-12-07: no prompts or helper text, "this isn't in the style of
# the game"): until then each had a small line above telling players what to do ("PICK ONE UP - AIM AND PRESS USE").
SIGNS = {
    "ToPizzeria": (1024, 400, RED, "CAST IRON PIZZA"),
    "ToCarreta": (1024, 400, RED, "LA CARRETA"),
    "ToSummit": (1024, 400, RED, "THE SUMMIT"),        # (when both restaurants stand)      # (the public build's restaurant: SummitTerrace.cs)
    "ToPlaza": (1024, 400, RED, "THE PLAZA"),
    "ToWinterIsle": (1024, 400, RED, "THE WINTER ISLE"),
    "SkiStand": (1024, 300, RED, "SKIS AND SNOWBOARDS"),
    "DiscGolf": (1024, 480, GREEN, "SUMMIT DISC GOLF"),
    # the mine hall's fight club (FightClubPuzzle; the Dinosaurs pack's until 2026-12-10)
    "FightClub": (1400, 400, RED, "DINO FIGHT CLUB"),
    "BetRed": (1024, 330, RED, "RED HORN"),
    "BetBlue": (1024, 330, BLUE, "BLUE PLATES"),
    "FightPrizes": (1024, 330, RED, "PRIZES"),
    "Crossbows": (1024, 300, GREEN, "LIGHT GUNS"),
    # the summit's warehouse (PropHuntPuzzle, 2026-12-09)
    "PropHunt": (1400, 400, RED, "PROP HUNT"),
    "Seeker": (1024, 330, BLUE, "SEEKER"),      # (the board's file keeps its name: the rack was crossbows until 2026-12-08)
    # the round's switches beside the booth (2026-12-12)
    "HuntSeekTime": (1024, 330, BLUE, "SEEK TIME"),
    "HuntMisses": (1024, 330, BLUE, "MISSES"),
    "HuntPing": (1024, 330, BLUE, "PING"),
    # Summit Shot's two places (2026-12-24: players could not tell what the second one was for)
    "Spotter": (1024, 330, BLUE, "SPOTTER"),
    "Thrower": (1024, 330, RED, "THROWER"),
}
BOLD = ["segoeuib.ttf", "arialbd.ttf", "verdanab.ttf"]


def font(size):
    for name in BOLD:
        path = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "Fonts", name)
        if os.path.exists(path):
            return ImageFont.truetype(path, size)
    return ImageFont.load_default()


def fitted(draw, text, size, width):
    while size > 12:
        f = font(size)
        if draw.textlength(text, font=f) <= width:
            return f
        size -= 2
    return font(size)


def main():
    os.makedirs(OUT, exist_ok=True)
    for key, (w, h, ground, words) in SIGNS.items():
        img = Image.new("RGBA", (w, h), ground + (GLOSS,))
        d = ImageDraw.Draw(img)
        d.rectangle([14, 14, w - 15, h - 15], outline=GOLD + (GLOSS,), width=6)
        f = fitted(d, words, int(h * 0.44), w - 130)
        d.text((w / 2, h * 0.5), words, font=f, fill=CREAM + (GLOSS,), anchor="mm")
        img.save(os.path.join(OUT, key + ".png"))
        print("wrote", key)


if __name__ == "__main__":
    main()
