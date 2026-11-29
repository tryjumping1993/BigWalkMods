"""The seam sweep: shoots every tunnel mouth of the Winter Isle from the running game, two views each (straight at
the mouth from 12 m out at eye height, and three-quarters from 9 m out, 6 m aside and 4 m up), and lays them out as
contact sheets in shots/bugs/sweep-<rail|mine>-<n>.jpg. The mouths are read from the line files the island's build
wrote beside Winter Walk (WinterIsle.railline, WinterIsle.mineline): every change between open track and tunnel.

  python sweep.py [rail] [mine] [--hour 13] [--per-sheet 8]
"""
import argparse, glob, math, os, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "record"))
from rec import g
from PIL import Image, ImageDraw

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
PLUGIN = os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk")
ap = argparse.ArgumentParser()
ap.add_argument("kinds", nargs="*", default=["rail", "mine"])
ap.add_argument("--hour", type=float, default=13.0)
ap.add_argument("--per-sheet", type=int, default=8)
a = ap.parse_args()


def mouths_of(lines, closed):
    """(mouth point, the way out of the tunnel) for each change between open (kind != 1) and tunnel (kind 1)"""
    out = []
    for pts in lines:
        n = len(pts)
        for i in range(n if closed else n - 1):
            p, q = pts[i], pts[(i + 1) % n]
            if (p[3] == 1) == (q[3] == 1) or 2 in (p[3], q[3]):
                continue
            inside, outside = (q, p) if q[3] == 1 else (p, q)
            d = (outside[0] - inside[0], outside[2] - inside[2]); l = math.hypot(*d) or 1.0
            out.append((inside, (d[0] / l, d[1] / l)))
    return out


def rail():
    lines, cur, closed = [], None, True
    for row in open(os.path.join(PLUGIN, "WinterIsle.railline")):
        f = row.split()
        if not f: continue
        if f[0] == "LINE":
            cur = []; lines.append((cur, f[2] == "closed"))
        elif f[0] == "P" and cur is not None:
            cur.append((float(f[1]), float(f[2]), float(f[3]), int(f[-1])))      # (a double line's points carry the second track's x y z too)
    res = []
    for pts, closed in lines:
        # (the file repeats a point now and then: drop repeats)
        clean = [p for k, p in enumerate(pts) if k == 0 or p[:3] != pts[k - 1][:3]]
        res += mouths_of([clean], closed)
    return res


def mine():
    pts = []
    for row in open(os.path.join(PLUGIN, "WinterIsle.mineline")):
        f = row.split()
        if len(f) >= 4 and f[0] not in ("L", "#") and not row.startswith("#"):
            pts.append((float(f[0]), float(f[1]), float(f[2]), int(f[3])))
    return mouths_of([pts], True)


def shoot(kind, mouths):
    files = []
    for k, (m, out) in enumerate(mouths):
        x, y, z = m[0], m[1], m[2]
        side = (out[1], -out[0])
        g("teleport?x=%.2f&y=%.2f&z=%.2f" % (x + out[0] * 14, y + 1.0, z + out[1] * 14)); time.sleep(3.0)
        g("time?hour=%.1f" % a.hour); time.sleep(0.5)
        views = [((x + out[0] * 12, y + 1.6, z + out[1] * 12), (x, y + 2.0, z)),
                 ((x + out[0] * 9 + side[0] * 6, y + 4.0, z + out[1] * 9 + side[1] * 6), (x, y + 1.5, z))]
        pair = []
        for v, (cam, tgt) in enumerate(views):
            name = "sweep_%s_%02d_%d" % (kind, k, v)
            g("shot?file=%s&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=60" % ((name,) + cam + tgt))
            pair.append(os.path.join(REPO, "shots", name + ".png"))
        files.append(((x, z), pair))
        print("%s %d of %d at %.0f, %.0f" % (kind, k + 1, len(mouths), x, z), flush=True)
    # contact sheets: a row a mouth, its two views side by side
    w, h = 640, 360
    for s in range(0, len(files), a.per_sheet):
        chunk = files[s:s + a.per_sheet]
        sheet = Image.new("RGB", (2 * w, len(chunk) * (h + 20)), (18, 18, 22))
        d = ImageDraw.Draw(sheet)
        for r, ((x, z), pair) in enumerate(chunk):
            d.text((6, r * (h + 20) + 4), "%s mouth %d at %.0f, %.0f" % (kind, s + r, x, z), fill=(235, 235, 235))
            for c, f in enumerate(pair):
                if os.path.exists(f):
                    sheet.paste(Image.open(f).convert("RGB").resize((w, h)), (c * w, r * (h + 20) + 20))
                    os.remove(f)
        out = os.path.join(REPO, "shots", "bugs", "sweep-%s-%d.jpg" % (kind, s // a.per_sheet + 1))
        os.makedirs(os.path.dirname(out), exist_ok=True)
        sheet.save(out, quality=82)
        print(out, flush=True)


g("render?awake=1")
g("active?name=GameOverlay&on=0")
try:
    if "rail" in a.kinds: shoot("rail", rail())
    if "mine" in a.kinds: shoot("mine", mine())
finally:
    g("active?name=GameOverlay&on=1")
