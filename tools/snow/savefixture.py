"""Reads a Winter Walk snow save (user_data/WinterWalk/snow-<save>.bwsnow, SnowTrails.Sync.cs) and, for the plan's recovery
tests, makes disposable broken copies of it. The game must be closed (it writes the file every half minute and on quitting).

  python tools/snow/savefixture.py show [file]
  python tools/snow/savefixture.py cut [file]          the newest cut off half way (a write interrupted): .prev should be read
  python tools/snow/savefixture.py moved [file] [n]    the first n blocks' ground fingerprints changed: those blocks dropped
  python tools/snow/savefixture.py other [file]        the file says it is another save's: it should not be read
  python tools/snow/savefixture.py restore [file]      puts back the copy each of the above keeps (<file>.orig)

The file defaults to the newest snow save in the game's user_data folder.
"""
import glob, os, shutil, struct, sys

FOLDER = os.path.join(os.environ["USERPROFILE"], "AppData", "LocalLow", "House House", "Big Walk", "user_data", "WinterWalk")


def newest():
    files = [f for f in glob.glob(os.path.join(FOLDER, "snow-*.bwsnow"))]
    return max(files, key=os.path.getmtime) if files else None


def read_string(d, o):
    n = shift = 0
    while True:
        b = d[o]; o += 1
        n |= (b & 0x7F) << shift; shift += 7
        if not b & 0x80: break
    return d[o:o + n].decode("utf-8"), o + n


def parse(d):
    assert d[:4] == b"BWSN", "not a snow save"
    o = 4
    version, = struct.unpack_from("<i", d, o); o += 4
    uid_at = o
    uid, o = read_string(d, o)
    clock, = struct.unpack_from("<d", d, o); o += 8
    layout, seconds, bands = struct.unpack_from("<idi", d, o); o += 16
    o += bands * 12
    count, = struct.unpack_from("<i", d, o); o += 4
    blocks = []
    for _ in range(count):
        bx, bz, pr, ln = struct.unpack_from("<iiIi", d, o)
        blocks.append((bx, bz, pr, ln, o)); o += 16 + ln
    crowns = []                                  # the firs' crowns' loads, after the blocks (saves since 2026-11-30)
    if d[o:o + 4] == b"CANO":
        n, = struct.unpack_from("<i", d, o + 4); o += 8
        crowns = [struct.unpack_from("<f", d, o + 12 * c)[0] for c in range(n)]; o += 12 * n
    drifts = []                                  # the drifts' states by band, after the crowns (saves since 2026-11-30, later)
    if d[o:o + 4] == b"DRFT":
        n, = struct.unpack_from("<i", d, o + 4); o += 8
        drifts = list(struct.unpack_from("<%df" % n, d, o)); o += 4 * n
    assert o == len(d), "read %d of %d bytes" % (o, len(d))
    return dict(version=version, uid=uid, uid_at=uid_at, clock=clock, layout=layout, seconds=seconds, bands=bands, blocks=blocks, crowns=crowns, drifts=drifts)


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else "show"
    path = sys.argv[2] if len(sys.argv) > 2 and not sys.argv[2].isdigit() else newest()
    if not path: sys.exit("no snow save in " + FOLDER)
    orig = path + ".orig"
    if cmd == "restore":
        shutil.copyfile(orig, path); os.remove(orig); print("restored", path); sys.exit()
    d = open(path, "rb").read()
    s = parse(d)
    print("%s: version %d, save %s, weather clock %.0f, %.1f min of weather, layout %d, %d bands, %d blocks, %d bytes"
          % (os.path.basename(path), s["version"], s["uid"], s["clock"], s["seconds"] / 60, s["layout"], s["bands"], len(s["blocks"]), len(d)))
    print("firs' crowns:", " ".join("%.2f" % c for c in s["crowns"]) if s["crowns"] else "none (a save from before them)")
    print("drifts:", ("%d bands, %.2f to %.2f" % (len(s["drifts"]), min(s["drifts"]), max(s["drifts"]))) if s["drifts"] else "none (a save from before them)")
    if cmd == "show": sys.exit()
    if not os.path.exists(orig): shutil.copyfile(path, orig)
    b = bytearray(d)
    if cmd == "cut":
        b = b[:len(b) // 2]
    elif cmd == "moved":
        n = int(sys.argv[-1]) if sys.argv[-1].isdigit() else 1
        for bx, bz, pr, ln, at in s["blocks"][:n]:
            struct.pack_into("<I", b, at + 8, pr ^ 0x5A5A5A5A)
            print("block %d, %d: fingerprint %08x -> %08x" % (bx, bz, pr, pr ^ 0x5A5A5A5A))
    elif cmd == "other":
        u = s["uid"]
        other = ("0" if u[0] != "0" else "1") + u[1:]      # the same length: the rest of the file stays where it is
        b[s["uid_at"] + 1:s["uid_at"] + 1 + len(u)] = other.encode()
        print("now says it is the save of", other)
    else:
        sys.exit("unknown command " + cmd)
    open(path, "wb").write(bytes(b))
    print("wrote", path, "(the original kept as", os.path.basename(orig) + ")")
