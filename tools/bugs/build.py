"""Writes the visual-bug review page from the ledger (docs/visual-bugs/ledger.json): shots/bugs-site/index.html plus
its pictures, published as the artifact "Winter Isle Visual Bugs". One card a mark: the player's screenshot, the
reshoots (by day, after the fix), where it is, its category, the cause in the code, the fix and its status.

  python build.py
"""
import html, json, os, shutil

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
LEDGER = os.path.join(REPO, "docs", "visual-bugs", "ledger.json")
SITE = os.path.join(REPO, "shots", "bugs-site")
PICS = ("before", "day", "after")
LABEL = {"before": "As marked", "day": "Reshot by day", "after": "After the fix"}
ORDER = {"open": 0, "triaged": 1, "fixed": 2, "not a bug": 3}

CSS = """
:root { --bg: #f4f6f9; --card: #ffffff; --fg: #18202b; --dim: #5b6676; --line: #d9dfe7; --accent: #b0283a;
  --open: #b0283a; --triaged: #a86a00; --fixed: #1f7a4a; --nb: #6b7280; }
@media (prefers-color-scheme: dark) { :root:not([data-theme="light"]) { --bg: #10151c; --card: #18202a; --fg: #e8edf3;
  --dim: #98a3b3; --line: #2a3442; --accent: #ff7a8a; --open: #ff7a8a; --triaged: #f0b44c; --fixed: #5fd39a; --nb: #9aa3af; color-scheme: dark } }
:root[data-theme="dark"] { --bg: #10151c; --card: #18202a; --fg: #e8edf3; --dim: #98a3b3; --line: #2a3442; --accent: #ff7a8a;
  --open: #ff7a8a; --triaged: #f0b44c; --fixed: #5fd39a; --nb: #9aa3af; color-scheme: dark }
body { background: var(--bg); color: var(--fg); font: 15px/1.5 Inter, system-ui, sans-serif; margin: 0;
  padding-left: max(16px, env(safe-area-inset-left, 0px)); padding-right: max(16px, env(safe-area-inset-right, 0px)); padding-block: 24px 48px; }
main { max-width: 1180px; margin: 0 auto; display: grid; gap: 20px; }
h1 { font: 600 26px/1.2 "Space Grotesk", Inter, sans-serif; margin: 0; text-wrap: balance; }
.lede { color: var(--dim); margin: 4px 0 0; max-width: 70ch; }
.tally { display: flex; flex-wrap: wrap; gap: 8px; }
.tally span { border: 1px solid var(--line); border-radius: 999px; padding: 2px 10px; font-size: 13px; color: var(--dim); }
.card { background: var(--card); border: 1px solid var(--line); border-radius: 10px; padding: 14px; display: grid; gap: 10px; min-width: 0; }
.head { display: flex; flex-wrap: wrap; gap: 8px 14px; align-items: baseline; }
.head b { font: 600 16px "Space Grotesk", Inter, sans-serif; }
.st { font-size: 12px; letter-spacing: .05em; text-transform: uppercase; font-weight: 600; }
.st.open { color: var(--open); } .st.triaged { color: var(--triaged); } .st.fixed { color: var(--fixed); } .st.nb { color: var(--nb); }
.meta { color: var(--dim); font-size: 13px; }
.pics { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: 10px; }
figure { margin: 0; min-width: 0; } figure img { width: 100%; border-radius: 6px; display: block; border: 1px solid var(--line); }
figcaption { font-size: 12px; color: var(--dim); margin-top: 4px; }
dl { display: grid; grid-template-columns: max-content 1fr; gap: 4px 12px; margin: 0; font-size: 14px; }
dt { color: var(--dim); } dd { margin: 0; min-width: 0; overflow-wrap: anywhere; }
code { font: 12.5px ui-monospace, Consolas, monospace; }
@media (max-width: 560px) { dl { grid-template-columns: 1fr; } dt { margin-top: 6px; } }
"""


def main():
    with open(LEDGER, encoding="utf-8") as f:
        ledger = json.load(f)
    if os.path.isdir(SITE):
        shutil.rmtree(SITE)
    os.makedirs(os.path.join(SITE, "img"))
    marks = sorted(ledger["marks"].items(), key=lambda kv: (ORDER.get(kv[1].get("status", "open"), 9), kv[0]))
    tally = {}
    for _, e in marks:
        tally[e.get("status", "open")] = tally.get(e.get("status", "open"), 0) + 1
    cards = []
    for key, e in marks:
        figs = []
        for p in PICS:
            src = e.get(p)
            if not src or not os.path.exists(os.path.join(REPO, src)):
                continue
            name = os.path.basename(src)
            shutil.copy(os.path.join(REPO, src), os.path.join(SITE, "img", name))
            figs.append('<figure><img loading="lazy" src="img/%s" alt="%s, %s"><figcaption>%s</figcaption></figure>' % (html.escape(name), html.escape(key), LABEL[p].lower(), LABEL[p]))
        st = e.get("status", "open")
        cls = {"not a bug": "nb"}.get(st, st)
        cam = e.get("camera", [0, 0, 0])
        rows = []
        for field, label in (("category", "Category"), ("cause", "Cause"), ("fix", "Fix"), ("notes", "Notes")):
            if e.get(field):
                rows.append("<dt>%s</dt><dd>%s</dd>" % (label, html.escape(e[field])))
        cards.append("""<section class="card"><div class="head"><b>Mark %d</b><span class="st %s">%s</span>
<span class="meta">%s · camera (%.0f, %.0f, %.0f) facing %.0f°, pitch %.0f° · %s h</span></div>
<div class="pics">%s</div><dl>%s</dl></section>""" % (
            e.get("mark", 0), cls, html.escape(st), html.escape(e.get("session", "")), cam[0], cam[1], cam[2], e.get("yaw", 0), e.get("pitch", 0),
            ("%.1f" % e["hour"]) if "hour" in e else "?", "".join(figs), "".join(rows)))
    page = """<title>Winter Isle Visual Bugs</title>
<meta name="claude:viewport-fit-sides" content="cover">
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Inter:wght@400;600&family=Space+Grotesk:wght@600&display=swap">
<style>%s</style>
<main><header><h1>Winter Isle visual bugs</h1>
<p class="lede">Every F8 mark from the walks, as the player saw it, reshot by day, and again after its fix. The cause names the
code that made the edge; each category has a check in the island's build so it cannot come back unseen.</p>
<p class="lede"><b>Since then the island has been rebuilt</b> at half its area (release 2026.11.29-921a405) and its summit moved
inland (2026.11.29-a17a92d): the mine was re-routed to eight stops and the railway to one line, so most of these places no
longer stand as they were marked, and the same cameras now look at other ground. The fixes went into the generators, so
the rebuilt island has them, and the build's checks ran on it: on release 2026.11.29-bda9b72, L1 102 uncovered cut edges
(of 280) in 21 places, L2 68 ground cells meeting a structure's top, L3 no gaps between segment boxes, L4 38 steep facets
and 33 spikes on cuts, L6 ground in 1 of 14 tunnel openings (the Northwest station's mouth, -1455, -840). They are for the
next round of looking; no player has marked anything on the rebuilt island yet.</p></header>
<div class="tally">%s</div>
%s</main>""" % (CSS, "".join("<span>%d %s</span>" % (n, html.escape(s)) for s, n in sorted(tally.items(), key=lambda kv: ORDER.get(kv[0], 9))), "\n".join(cards))
    with open(os.path.join(SITE, "index.html"), "w", encoding="utf-8") as f:
        f.write(page)
    print("%d marks -> %s" % (len(marks), os.path.relpath(os.path.join(SITE, "index.html"), REPO)))


if __name__ == "__main__":
    main()
