"""Dressed stone for the Winter Isle's built stone (rail portals, hoods and snow galleries, mine sheds, plinths): a
tileable texture of ashlar courses that BWM/Snowy lays on a material's upright faces (triplanar, in world metres) when
the material asks for it (_StoneAmount over 0). It multiplies the vertex colour: 0.5 is "as painted", so mortar is
darker and each block a little lighter or darker than the next. Until 2026-11-29 those faces were a single flat
colour (a player's F8 mark at a rail snow gallery: plain lilac walls standing out of the snow).

Writes unity/Assets/Textures/Stone/StoneBlocks.png (2048 px over 4 m: 8 courses of 0.5 m). bwm.ps1 build runs it when
the picture is missing or older than this script.

  python stonetex.py [--preview <dir>]
"""
import argparse, os
import numpy as np
from PIL import Image

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(REPO, "unity", "Assets", "Textures", "Stone")
SIZE, METRES, COURSES = 2048, 4.0, 8
PX = SIZE / METRES


def periodic_noise(rng, size, scale_px, octaves=4):
    """smooth noise that tiles: random field filtered in frequency space"""
    out = np.zeros((size, size))
    amp = 1.0
    for o in range(octaves):
        f = np.fft.fftfreq(size)[:, None] ** 2 + np.fft.fftfreq(size)[None, :] ** 2
        sigma = 1.0 / max(scale_px / (2 ** o), 1.0)
        field = np.fft.ifft2(np.fft.fft2(rng.standard_normal((size, size))) * np.exp(-f / (2 * sigma ** 2))).real
        field /= field.std() + 1e-9
        out += field * amp
        amp *= 0.5
    return out / out.std()


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--preview")
    a = ap.parse_args()
    rng = np.random.default_rng(29112026)
    course = SIZE // COURSES
    tone = np.zeros((SIZE, SIZE))
    mortar = np.zeros((SIZE, SIZE))
    edge = np.zeros((SIZE, SIZE))
    ys = np.arange(SIZE)
    joint = 0.022 * PX          # mortar 2.2 cm wide
    for c in range(COURSES):
        y0, y1 = c * course, (c + 1) * course
        # block lengths 0.6 .. 1.3 m, summing to the texture's width, the course shifted so the joints wrap round
        lengths = []
        while sum(lengths) < METRES - 0.6:
            lengths.append(rng.uniform(0.6, 1.3))
        lengths.append(METRES - sum(lengths))
        if lengths[-1] < 0.45:
            lengths[-2] += lengths[-1]; lengths.pop()
        shift = rng.uniform(0, METRES)
        starts = np.cumsum([0.0] + lengths[:-1]) + shift
        for s, l in zip(starts, lengths):
            x0 = s * PX
            xs = (np.arange(SIZE) - x0) % SIZE          # distance into this block, wrapping
            inside = xs < l * PX
            cols = np.where(inside)[0]
            shade = rng.normal(0, 0.06)
            tone[y0:y1, cols] = shade
            # distance to the block's own edge (for the mortar and the dressed edge's shading)
            dx = np.minimum(xs[cols], l * PX - xs[cols])
            dy = np.minimum(ys[y0:y1] - y0, y1 - ys[y0:y1])
            d = np.minimum(dx[None, :], dy[:, None])
            mortar[y0:y1, cols] = np.clip(1.0 - (d - joint * 0.5) / 2.0, 0, 1)
            edge[y0:y1, cols] = np.clip(1.0 - d / (0.06 * PX), 0, 1)
    mottle = periodic_noise(rng, SIZE, 0.25 * PX) * 0.022 + periodic_noise(rng, SIZE, 0.03 * PX, 2) * 0.02
    value = 0.5 + tone + mottle - edge * 0.05
    value = value * (1 - mortar) + 0.3 * mortar
    img = np.clip(value * 255, 0, 255).astype(np.uint8)
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(img, "L").convert("RGB").save(os.path.join(OUT, "StoneBlocks.png"), optimize=True)
    # a small copy for the puzzles' packs (each pack carries its own copy of every texture it uses: at 2048 px the start
    # corner's plinth added 3.4 MB to each of 28 packs)
    Image.fromarray(img, "L").convert("RGB").resize((512, 512), Image.LANCZOS).save(os.path.join(OUT, "StoneBlocksSmall.png"), optimize=True)
    print("StoneBlocks.png: %d px over %.0f m, mean %.3f (and StoneBlocksSmall.png, 512 px)" % (SIZE, METRES, value.mean()))
    if a.preview:
        os.makedirs(a.preview, exist_ok=True)
        base = np.array([0.52, 0.5, 0.48])
        prev = np.clip(base[None, None, :] * (img[:, :, None] / 255.0) * 2 * 255, 0, 255).astype(np.uint8)
        Image.fromarray(prev[:1024, :1024]).save(os.path.join(a.preview, "stone-preview.png"))


if __name__ == "__main__":
    main()
