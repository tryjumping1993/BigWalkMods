"""Draws the snow's climate map (WinterIsle.snowclimate, written by the island's build beside the Winter Walk plugin) as
one sheet of six panels: height, slope, the firs' shelter, exposure (ridges red, hollows blue), lee (+, red) and windward
(-, blue) slopes, and the flags (piste white, built yellow, cuts red, paths grey, waterline cyan). Also checks the
file's header and size. Usage:

  python tools/snow/climatemap.py [file] [out.png]
"""
import os, struct, sys
import numpy as np
from PIL import Image, ImageDraw

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
path = sys.argv[1] if len(sys.argv) > 1 else os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.snowclimate")
out = sys.argv[2] if len(sys.argv) > 2 else os.path.join(REPO, "shots", "snow-climate.png")
d = open(path, "rb").read()
assert d[:4] == b"BWSC", "not a snow climate file"
o = 4
version, = struct.unpack_from("<i", d, o); o += 4
x0, z0, cell, cw, cd = struct.unpack_from("<fffii", d, o); o += 20
block, bw, bd = struct.unpack_from("<iii", d, o); o += 12
maxe, bands = struct.unpack_from("<fi", d, o); o += 8
edges = struct.unpack_from("<%df" % (bands + 1), d, o); o += 4 * (bands + 1)
windx, windz = struct.unpack_from("<ff", d, o); o += 8
n = cw * cd
def take(dtype, count):
    global o
    a = np.frombuffer(d, dtype=dtype, count=count, offset=o); o += a.nbytes; return a.reshape(cd, cw) if count == n else a
elev = take("<u2", n) / 10.0
slope = take("u1", n) / 2.0
aspect = take("u1", n)
canopy = take("u1", n)
expo = take("i1", n)
lee = take("i1", n)
flags = take("u1", n)
prints = take("<u4", bw * bd)
assert o == len(d), "file size: read %d of %d bytes" % (o, len(d))
land = (flags & 1) != 0
print("version %d: %d x %d points of %.0f m from %.0f, %.0f; %d blocks of %d m; highest %.1f m, bands %s; wind %.2f, %.2f"
      % (version, cw, cd, cell, x0, z0, bw * bd, block * cell, maxe, " ".join("%.0f" % e for e in edges), windx, windz))
print("land %d points; under firs (shelter > 128) %d; on pistes %d; built %d; cuts %d; paths %d; waterline %d; slope mean %.1f deg"
      % (land.sum(), (canopy > 128).sum(), ((flags & 16) != 0).sum(), ((flags & 4) != 0).sum(), ((flags & 8) != 0).sum(), ((flags & 32) != 0).sum(), ((flags & 2) != 0).sum(), slope[land].mean()))


def panel(rgb, title):
    im = Image.fromarray(np.flipud(rgb.astype(np.uint8)))      # north (+z) up
    ImageDraw.Draw(im).text((6, 6), title, fill=(0, 0, 0))
    return im


sea = np.array([40, 70, 110])
def ramp(v, lo, hi, a, b):
    t = np.clip((v - lo) / (hi - lo), 0, 1)[..., None]
    rgb = np.array(a) * (1 - t) + np.array(b) * t
    rgb[~land] = sea
    return rgb
def signed(v, scale):
    t = np.clip(v / scale, -1, 1)[..., None]
    rgb = np.where(t > 0, np.array([255, 255, 255]) * (1 - t) + np.array([220, 40, 30]) * t, np.array([255, 255, 255]) * (1 + t) - np.array([200, 160, 0]) * t)
    rgb[~land] = sea
    return rgb
fl = np.zeros((cd, cw, 3)) + 235
fl[(flags & 2) != 0] = [90, 220, 230]
fl[(flags & 32) != 0] = [150, 150, 150]
fl[(flags & 16) != 0] = [255, 255, 255]
fl[(flags & 4) != 0] = [240, 200, 40]
fl[(flags & 8) != 0] = [220, 30, 30]
fl[~land] = sea
panels = [panel(ramp(elev, 0, maxe, [230, 230, 220], [90, 60, 40]), "height"), panel(ramp(slope, 0, 60, [240, 240, 240], [60, 60, 60]), "slope 0-60"),
          panel(ramp(canopy, 0, 255, [240, 240, 240], [20, 90, 40]), "fir shelter"), panel(signed(expo.astype(float), 40), "exposure +-40 m"),
          panel(signed(lee.astype(float), 127), "lee + / windward -"), panel(fl, "flags")]
w, h = panels[0].size
sheet = Image.new("RGB", (w * 3, h * 2), "white")
for i, p in enumerate(panels): sheet.paste(p, ((i % 3) * w, (i // 3) * h))
sheet.save(out)
print("drawn:", out)
