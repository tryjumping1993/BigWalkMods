"""Compares the island build's seam checks (logs/seams.tsv, written by WinterIsleSeams) with the ledger's marks: for each
mark, what each check found along the marked view (within 6 m of the line from the camera out to 30 m). A check that
is meant to catch a mark's kind of edge must find something there before its count of zero elsewhere is trusted.

  python seams.py [keys...]     also prints each check's total
"""
import json, math, os, sys
from collections import Counter

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
finds = []
for row in open(os.path.join(REPO, "logs", "seams.tsv"), encoding="utf-8"):
    if row.startswith("#") or not row.strip():
        continue
    x, y, z, check, detail = row.rstrip("\n").split("\t", 4)
    finds.append((float(x), float(y), float(z), check, detail))
print("finds: " + ", ".join("%s %d" % kv for kv in sorted(Counter(f[3] for f in finds).items())))
ledger = json.load(open(os.path.join(REPO, "docs", "visual-bugs", "ledger.json"), encoding="utf-8"))
for key, e in sorted(ledger["marks"].items(), key=lambda kv: kv[1].get("mark", 0)):
    if sys.argv[1:] and not any(p in key for p in sys.argv[1:]):
        continue
    cx, cy, cz = e["camera"]
    yaw, pitch = math.radians(e["yaw"]), math.radians(e["pitch"])
    d = (math.sin(yaw) * math.cos(pitch), math.sin(pitch), math.cos(yaw) * math.cos(pitch))
    near = Counter(); examples = {}
    for x, y, z, check, detail in finds:
        rx, ry, rz = x - cx, y - cy, z - cz
        t = max(0.0, min(30.0, rx * d[0] + ry * d[1] + rz * d[2]))
        if math.dist((x, y, z), (cx + d[0] * t, cy + d[1] * t, cz + d[2] * t)) < 6.0 and math.hypot(rx, rz) < 32:
            near[check] += 1
            examples.setdefault(check, "%s at (%.0f, %.0f, %.0f)" % (detail, x, y, z))
    print("m%-3d %-26s %s" % (e.get("mark", 0), e.get("category", "?")[:26], ", ".join("%s %d (%s)" % (c, n, examples[c]) for c, n in sorted(near.items())) or "-"))
