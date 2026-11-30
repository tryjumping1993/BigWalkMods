"""Finds where a cavern can be hollowed out of the mountain's back: an entrance on walkable ground on the far side of
the summit from the plaza, and a chamber some way in with enough rock over it, clear of the railway, the mine and the
puzzles. Reads unity/Land/WinterIsle.land (the island's 3 m height grid), .railnet, the mine line and the sites.

  python tools/sites/cavernsite.py [--top 12] [--land file.land] [--summit x,z] [--anywhere] [--no-mine]
                                   [--target x,z,r ...]
--anywhere drops "behind the summit from the plaza"; every entrance must face west (the cavern's mouth is at its
chamber's -x side: CrystalCavernPuzzle.MouthX); --target keeps only chambers whose way down to the mine
(CrystalCavernPuzzle.MineTarget: 50 m east and 58 m south of the chamber's middle) lies within r of x, z (release S,
2026-11-29: the half-size island's mine runs only under the north and east lowland).
"""
import glob, json, math, os, struct, sys

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
def arg(name, default=None):
    return sys.argv[sys.argv.index(name) + 1] if name in sys.argv else default


SUMMIT = tuple(float(v) for v in arg("--summit", "-1800,-1490").split(","))
PLAZA = (-705.0, -795.0)


def load_land():
    data = open(arg("--land", os.path.join(REPO, "unity", "Land", "WinterIsle.land")), "rb").read()
    x0, z0, cell, nx, nz = struct.unpack_from("<fffii", data, 0)
    row = nx + 1
    count = row * (nz + 1)
    heights = struct.unpack_from("<%df" % count, data, 20)
    return x0, z0, cell, nx, nz, row, heights


X0, Z0, CELL, NX, NZ, ROW, H = load_land()


def height(x, z):
    fi, fj = (x - X0) / CELL, (z - Z0) / CELL
    i, j = int(math.floor(fi)), int(math.floor(fj))
    if i < 0 or j < 0 or i >= NX or j >= NZ:
        return float("nan")
    u, v = fi - i, fj - j
    a, b, c, d = H[j * ROW + i], H[j * ROW + i + 1], H[(j + 1) * ROW + i], H[(j + 1) * ROW + i + 1]
    if any(math.isnan(q) for q in (a, b, c, d)):
        return float("nan")
    return (a * (1 - u) + b * u) * (1 - v) + (c * (1 - u) + d * u) * v


def points(path, prefix, cols):
    out = []
    if not os.path.exists(path):
        return out
    for line in open(path):
        p = line.split()
        if prefix is None:
            if len(p) >= 4 and p[0][0] in "-0123456789":
                out.append(tuple(float(v) for v in p[:3]))
        elif p and p[0] == prefix and len(p) > cols:
            out.append(tuple(float(v) for v in p[1:4]))
    return out


rail = points(os.path.join(REPO, "unity", "Land", "WinterIsle.railnet"), "P", 3)
mine = [] if "--no-mine" in sys.argv else points(os.path.join(REPO, "profile", "BepInEx", "plugins", "WinterWalk", "WinterIsle.mineline"), None, 3)
TARGETS = [tuple(float(v) for v in sys.argv[k + 1].split(",")) for k in range(len(sys.argv) - 1) if sys.argv[k] == "--target"]
sites = []
for f in glob.glob(os.path.join(REPO, "unity", "Assets", "Puzzles", "*", "site.json")):
    s = json.load(open(f))
    sites.append((s["x"], s["z"], os.path.basename(os.path.dirname(f))))


def nearest(pts, x, y, z, flat=False):
    best = 1e9
    for p in pts:
        d = math.hypot(p[0] - x, p[2] - z) if flat else math.sqrt((p[0] - x) ** 2 + (p[1] - y) ** 2 + (p[2] - z) ** 2)
        if d < best:
            best = d
    return best


def main():
    top = int(sys.argv[sys.argv.index("--top") + 1]) if "--top" in sys.argv else 12
    back = (SUMMIT[0] - PLAZA[0], SUMMIT[1] - PLAZA[1])
    bl = math.hypot(*back); back = (back[0] / bl, back[1] / bl)          # from the plaza through the summit: "behind" is further along this
    RADIUS, TALL, COVER, IN = 42.0, 34.0, 14.0, 95.0
    found = []
    for j in range(4, NZ - 4, 3):
        for i in range(4, NX - 4, 3):
            x, z = X0 + i * CELL, Z0 + j * CELL
            g = H[j * ROW + i]
            if math.isnan(g) or g < 25 or g > 260:
                continue
            behind = (x - SUMMIT[0]) * back[0] + (z - SUMMIT[1]) * back[1]
            if behind < 120 and "--anywhere" not in sys.argv:              # well behind the summit, seen from the plaza
                continue
            # the entrance stands on ground a walker can use
            gx = (height(x + 6, z) - height(x - 6, z)) / 12.0; gz = (height(x, z + 6) - height(x, z - 6)) / 12.0
            if math.isnan(gx) or math.isnan(gz):
                continue
            slope = math.hypot(gx, gz)
            if slope < 0.12 or slope > 0.75:
                continue
            ux, uz = gx / slope, gz / slope                               # uphill: the way in
            if ux < math.cos(math.radians(35)):                           # (the mouth is on the chamber's west side)
                continue
            ux, uz = 1.0, 0.0
            cx, cz = x + ux * IN, z + uz * IN
            floor = g - 3.0
            least = 1e9
            ok = True
            for a in range(0, 360, 30):
                for r in (0.0, RADIUS * 0.6, RADIUS + 6):
                    q = height(cx + math.cos(math.radians(a)) * r, cz + math.sin(math.radians(a)) * r)
                    if math.isnan(q):
                        ok = False; break
                    least = min(least, q - (floor + TALL))
                if not ok:
                    break
            if not ok or least < COVER:
                continue
            # the passage in stays under ground after its first metres
            thin = min(height(x + ux * t, z + uz * t) - (floor + 4.5) for t in (14, 24, 36, 50, 70))
            if thin < 2.5:
                continue
            if TARGETS and not any(math.hypot(cx + 50 - t[0], cz - 58 - t[1]) <= t[2] for t in TARGETS):
                continue
            r_d = nearest(rail, cx, floor + TALL / 2, cz); m_d = nearest(mine, cx, floor, cz); r_e = nearest(rail, x, g, z, True)
            if r_d < RADIUS + 30 or m_d < RADIUS + 25:
                continue
            s_d = min((math.hypot(s[0] - x, s[1] - z), s[2]) for s in sites)
            if s_d[0] < 110:
                continue
            found.append((least, x, g, z, cx, cz, floor, slope, r_d, m_d, r_e, s_d, behind))
    found.sort(key=lambda f: -min(f[0], 60) - f[12] * 0.02 + abs(f[7] - 0.35) * 40)
    print("%d places; best first (cover is the least rock over the chamber's roof)" % len(found))
    seen = []
    for f in found:
        if any(math.hypot(f[1] - s[0], f[3] - s[1]) < 90 for s in seen):
            continue
        seen.append((f[1], f[3]))
        print("entrance %.0f, %.0f, %.0f (slope %.0f deg, %.0f m behind the summit)  chamber %.0f, %.0f floor %.0f  cover %.0f m  rail %.0f m (entrance %.0f)  mine %.0f m  nearest site %s %.0f m"
              % (f[1], f[2], f[3], math.degrees(math.atan(f[7])), f[12], f[4], f[5], f[6], f[0], f[8], f[10], f[9], f[11][1], f[11][0]))
        if len(seen) >= top:
            break


if __name__ == "__main__":
    main()
