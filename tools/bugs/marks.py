"""Collects F8 marks from Winter Walk's debug logs into the visual-bug ledger (docs/visual-bugs/ledger.json).

A mark is a moment a player pressed F8: the log has the camera's place and facing, the game's hour, a snapshot of the
player, (since 2026-11-29) what lay under the crosshair, and a screenshot beside the log. Each mark becomes one entry,
keyed "<session>-m<n>"; the screenshot is copied, small, to shots/bugs/<key>.jpg. Entries already in the ledger keep
what was written into them by hand (category, cause, fix, status, notes); only the facts read from the log are renewed.

  python marks.py                      every session in this PC's log folder
  python marks.py <log or folder> ...  others' logs (a player's Send-Logs zip, unpacked)
  python marks.py --list               print the ledger
"""
import glob, json, os, re, sys

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LEDGER = os.path.join(REPO, "docs", "visual-bugs", "ledger.json")
SHOTS = os.path.join(REPO, "shots", "bugs")
LOGS = os.path.join(os.environ.get("USERPROFILE", ""), "AppData", "LocalLow", "House House", "Big Walk", "WinterWalk-logs")
HAND = ("category", "cause", "fix", "status", "notes", "after")      # fields only a person (or Claude) writes

NUM = r"(-?\d+(?:\.\d+)?)"
CAMERA = re.compile(r"^(\d\d:\d\d:\d\d)\.\d+ \[mark (\d+)\] camera at \(" + NUM + ", " + NUM + ", " + NUM + r"\) facing " + NUM + r" deg.*?pitch " + NUM)
SNAP = re.compile(r"SNAPSHOT: MARK (\d+) \(the player pressed [^)]*\): (.*)$")
HOUR = re.compile(r" at " + NUM + r" h\b")
PROBE = re.compile(r"\[mark (\d+)\] under the crosshair:")


def load():
    if os.path.exists(LEDGER):
        with open(LEDGER, encoding="utf-8") as f:
            return json.load(f)
    return {"marks": {}}


def save(ledger):
    os.makedirs(os.path.dirname(LEDGER), exist_ok=True)
    with open(LEDGER, "w", encoding="utf-8") as f:
        json.dump(ledger, f, indent=1, sort_keys=True, ensure_ascii=False)
        f.write("\n")


def read_log(path):
    session = os.path.splitext(os.path.basename(path))[0]
    with open(path, encoding="utf-8", errors="replace") as f:
        lines = f.read().splitlines()
    marks = {}
    hour = None
    for i, line in enumerate(lines):
        m = SNAP.search(line)
        if m:
            n = int(m.group(1))
            e = marks.setdefault(n, {})
            e["screenshot"] = m.group(2).strip()
            # the snapshot block that follows names the hour (in the drivers' line) and the player's place
            for k in range(i + 1, min(i + 40, len(lines))):
                h = HOUR.search(lines[k])
                if "weather" in lines[k] and h:
                    e["hour"] = float(h.group(1)); break
            continue
        m = PROBE.search(line)
        if m:
            n = int(m.group(1))
            block = []
            for k in range(i + 1, min(i + 60, len(lines))):
                if not lines[k].startswith("  "): break
                block.append(lines[k].rstrip())
            marks.setdefault(n, {})["probe"] = "\n".join(block)
            continue
        m = CAMERA.search(line)
        if m:
            n = int(m.group(2))
            e = marks.setdefault(n, {})
            e["time"] = m.group(1)
            e["camera"] = [float(m.group(3)), float(m.group(4)), float(m.group(5))]
            e["yaw"] = float(m.group(6))
            e["pitch"] = float(m.group(7))
    return session, marks


def copy_shot(src, key):
    if not src or not os.path.exists(src):
        return None
    os.makedirs(SHOTS, exist_ok=True)
    out = os.path.join(SHOTS, key + ".jpg")
    if not os.path.exists(out) or os.path.getmtime(out) < os.path.getmtime(src):
        from PIL import Image
        im = Image.open(src).convert("RGB")
        im.thumbnail((1600, 900))
        im.save(out, quality=88)
    return os.path.relpath(out, REPO).replace("\\", "/")


def main(args):
    ledger = load()
    if args and args[0] == "--list":
        for key, e in sorted(ledger["marks"].items()):
            print("%-34s %-22s %-10s %s" % (key, e.get("category", "?"), e.get("status", "open"), e.get("cause", "")[:80]))
        return
    paths = []
    for a in (args or [LOGS]):
        paths += sorted(glob.glob(os.path.join(a, "session-*.log"))) if os.path.isdir(a) else [a]
    added = 0
    for path in paths:
        session, marks = read_log(path)
        folder = os.path.dirname(path)
        for n, e in sorted(marks.items()):
            if "camera" not in e:
                continue
            key = "%s-m%d" % (session, n)
            if key in ledger.get("ignore", []):          # a test mark (reshoot.py --probe), not a player's
                continue
            shot = e.get("screenshot", "")
            if shot and not os.path.exists(shot):         # logs moved from another PC: the picture lies beside the log
                shot = os.path.join(folder, os.path.basename(shot.replace("\\", "/")))
            entry = ledger["marks"].get(key, {})
            if not entry: added += 1
            entry.update({k: v for k, v in e.items() if k != "screenshot"})
            entry["session"], entry["mark"] = session, n
            pic = copy_shot(shot, key)
            if pic: entry["before"] = pic
            entry.setdefault("status", "open")
            ledger["marks"][key] = entry
    save(ledger)
    print("%d marks in the ledger (%d new) from %d logs -> %s" % (len(ledger["marks"]), added, len(paths), os.path.relpath(LEDGER, REPO)))


if __name__ == "__main__":
    main(sys.argv[1:])
