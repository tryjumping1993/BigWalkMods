"""Reshoots ledger marks (docs/visual-bugs/ledger.json) from the camera place and facing their logs recorded, in the
running game, so a fix can be judged against the very view a player marked.

The player is teleported to the mark's place first (the sky, the dressing's cells, the lamps and the glow all follow
the player's own camera), then the shot is taken from the mark's camera with the companion's 'shot'. --probe also turns
the player's own view to the mark's facing and runs Winter Walk's mark (DiagDriver.TestMark), so the log says what
lies under the crosshair there; that block is stored in the entry as 'probe_reshoot' (the test mark itself is listed
under 'ignore' so marks.py does not take it for a player's).

  python reshoot.py [keys...] [--tag day|after|<word>] [--hour 13] [--logged-hour] [--probe] [--open]
     keys: ledger keys or parts of them ("221546-m7"); none = every entry (--open: only those not fixed)
     the picture goes to shots/bugs/<key>-<tag>.jpg and is recorded in the entry under that tag
"""
import argparse, glob, json, math, os, re, sys, time
sys.path.insert(0, os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "record"))
from rec import g, setv, look_to
import marks as M

ap = argparse.ArgumentParser()
ap.add_argument("keys", nargs="*")
ap.add_argument("--tag", default="day")
ap.add_argument("--hour", type=float, default=13.0)
ap.add_argument("--logged-hour", action="store_true", help="shoot at the hour the mark was made")
ap.add_argument("--probe", action="store_true")
ap.add_argument("--open", action="store_true")
ap.add_argument("--fov", type=int, default=62)
a = ap.parse_args()

ledger = M.load()
keys = sorted(ledger["marks"])
if a.keys:
    keys = [k for k in keys if any(p in k for p in a.keys)]
if a.open:
    keys = [k for k in keys if ledger["marks"][k].get("status", "open") != "fixed"]
if not keys:
    raise SystemExit("no marks match")
ROOT = M.REPO
g("render?awake=1")


def latest_log():
    logs = sorted(glob.glob(os.path.join(M.LOGS, "session-*.log")), key=os.path.getmtime)
    return logs[-1] if logs else None


for key in keys:
    e = ledger["marks"][key]
    cx, cy, cz = e["camera"]
    yaw, pitch = math.radians(e["yaw"]), math.radians(e["pitch"])
    d = (math.sin(yaw) * math.cos(pitch), math.sin(pitch), math.cos(yaw) * math.cos(pitch))
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%.0f" % (cx, cy - 0.6, cz, e["yaw"]))
    time.sleep(4.0)
    hour = e.get("hour", a.hour) if a.logged_hour else a.hour
    g("time?hour=%.2f" % hour)
    time.sleep(1.5)
    name = "bugs_%s_%s" % (key, a.tag)
    r = g("shot?file=%s&cx=%.2f&cy=%.2f&cz=%.2f&tx=%.2f&ty=%.2f&tz=%.2f&fov=%d" % (name, cx, cy, cz, cx + d[0] * 20, cy + d[1] * 20, cz + d[2] * 20, a.fov))
    png = os.path.join(ROOT, "shots", name + ".png")
    if os.path.exists(png):
        from PIL import Image
        os.makedirs(M.SHOTS, exist_ok=True)
        out = os.path.join(M.SHOTS, "%s-%s.jpg" % (key, a.tag))
        im = Image.open(png).convert("RGB"); im.thumbnail((1600, 900)); im.save(out, quality=88)
        os.remove(png)
        e[a.tag] = os.path.relpath(out, ROOT).replace("\\", "/")
        print("%s: %s at %.1f h" % (key, e[a.tag], hour), flush=True)
    else:
        print("%s: no picture (%s)" % (key, r.strip()[:120]), flush=True)
    if a.probe:
        look_to(-e["pitch"])
        log = latest_log()
        setv("WinterWalk.DiagDriver.TestMark", "true")
        time.sleep(6.0)
        if log:
            text = open(log, encoding="utf-8", errors="replace").read().splitlines()
            starts = [i for i, l in enumerate(text) if re.search(r"\[mark \d+\] under the crosshair:", l)]
            if starts:
                i = starts[-1]
                n = int(re.search(r"\[mark (\d+)\]", text[i]).group(1))
                block = []
                for l in text[i + 1:i + 60]:
                    if not l.startswith("  "): break
                    block.append(l.rstrip())
                e["probe_reshoot"] = "\n".join(block)
                ledger.setdefault("ignore", [])
                tk = "%s-m%d" % (os.path.splitext(os.path.basename(log))[0], n)
                if tk not in ledger["ignore"]: ledger["ignore"].append(tk)
                print("  probe: " + (block[1].strip() if len(block) > 1 else "(nothing)"), flush=True)
    M.save(ledger)
    time.sleep(2.0)
