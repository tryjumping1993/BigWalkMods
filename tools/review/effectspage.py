"""The before-and-after review page of the effects rework and the bridge (2026-12-21).

    python tools/review/effectspage.py

Reads the matched pictures tools/review/pageshots.ps1 took (shots/effects/page-before, page-after) and writes
shots/effects-site/: index.html and one JPEG a picture (1600 px wide). The folder is what the artifact
"Winter Isle effects before and after" is published from (an artifact's files must lie inside the repo; shots/ is ignored).
"""
import html
import os
from PIL import Image

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SRC_BEFORE = os.path.join(REPO, 'shots', 'effects', 'page-before')
SRC_AFTER = os.path.join(REPO, 'shots', 'effects', 'page-after')
OUT = os.path.join(REPO, 'shots', 'effects-site')
WIDTH = 1600

# section id, heading, what the section is about, then (scene, title, what to look for)
SECTIONS = [
    ('bridge', 'The bridge to the island',
     'It was 84 m of plain deck, 46 seconds at a walk. It now carries two moving belts, one each way, at 7 m/s: '
     'standing still, a player crosses in about 13 seconds, and can still walk, sprint and jump on the belt.',
     [('bridge-day', 'Inside, by day', 'Two belts with a candy-striped railing between them, garlands with bulbs along both walls and every tie beam, wreaths and lanterns on the posts, arches of bulbs up the rafters.'),
      ('bridge-night', 'Inside, at midnight', 'The same view after dark. The chasing lights along the kerbs and the hung lanterns are new.'),
      ('bridge-portal-dusk', 'From the mainland portal at dusk', 'Looking down the whole length as the lights come on.')]),
    ('snow', 'Snow on the ground and on things',
     'The ground has finer relief, soft sun shadows, drifts that differ from place to place, and flakes that sparkle '
     'under the sun and under lamps. Roofs carry a real blanket of snow; icicles are drawn as ice.',
     [('snow-morning', 'Open snow towards the morning sun', 'Sparkle across the middle distance, wind ripples that read in shade, softer shadow edges.'),
      ('snow-sparkle', 'The same snow at a walker\'s feet', 'Fine points of light near the camera; relief in the hollows.'),
      ('snow-noon', 'A trail lantern by the frozen creek, noon', 'The creek beside the path is drawn as ice now. The lantern is modelled in detail and unlit by day.'),
      ('snow-dusk', 'The same place at dusk', 'Low light raking across the ripples; the creek mirrors the sky.'),
      ('cabin-day', 'A hamlet cabin', 'A thick blanket of snow on the roof with a rounded edge past the eave.'),
      ('cabin-eaves', 'Under the eaves', 'The roof\'s snow, icicles with highlights, garland bulbs as bulbs rather than blocks.')]),
    ('night', 'Lights and the night',
     'Bulbs have a white-hot heart and a halo, lanterns have a flame behind their glass, The Tree\'s star flares, '
     'and falling snow is lit wherever it passes a lamp.',
     [('snow-night-lantern', 'The trail lantern at midnight', 'Snow falling through the lantern\'s light, its pool on the snow, and its reflection in the creek\'s ice.'),
      ('lights-plaza-dusk', 'The plaza as the lights come on', 'The Tree\'s star is lit at dusk; strung bulbs follow from the shore upward.'),
      ('lights-plaza-night', 'The plaza at midnight', 'The star\'s flare, a lantern with snow in its light, and on clear spells an aurora.'),
      ('lights-strings-night', 'The plaza\'s strings of bulbs', 'Bulb shapes with a bright heart; flakes lit as they pass the strings.'),
      ('cabin-night', 'A cabin at midnight', 'Windows, porch lamp and garland. The night around it stays dark.'),
      ('cabin-hearth', 'A cabin\'s hearth', 'Real flames on the logs with glowing coals, where a flat yellow panel stood. The hearth\'s light flickers on the walls.')]),
    ('fire', 'Fire',
     'Flames stand on what burns and fork and tear at the top. Every fire lights the snow, the trees and the '
     'falling flakes round it, with a falloff, instead of tinting the whole scene one orange.',
     [('fire-bonfire-day', 'A bonfire by day', 'Ragged tongues rooted in the snow; a quarter of the light by day.'),
      ('fire-bonfire-night', 'The bonfire at midnight', 'A pool of warm light that fades with distance; flakes lit as they fall through it.'),
      ('fire-bonfire-far', 'What a bonfire lights, from further off', 'The glow on the ground round the fire and on the underside of its smoke.'),
      ('fire-cabin-day', 'A cabin alight, by day', 'The roof\'s snow goes; char creeps over the walls with a glowing edge.'),
      ('fire-cabin-night', 'A cabin alight, at midnight', 'Cracks of fire in the char; the building\'s light now goes by its size.')]),
    ('weather', 'A blizzard',
     'Falling snow is thicker at dusk and through the evening and thin at midday. In a storm the far air fills in: '
     'a second, wider box of flakes and a haze with fronts that travel down the wind.',
     [('blizzard-day', 'A full blizzard by day', 'The far firs fade into white; streaks down the wind; the storm reads as a storm.'),
      ('blizzard-night', 'The same blizzard at midnight', 'Away from any lamp a storm at night is dark in both builds.')]),
    ('places', 'Ice and other places',
     'The lake, the Crystal Cavern, the ice island and the restaurants each had their materials reworked.',
     [('lake-day', 'The frozen lake', 'It was drawn as mottled snow. It is ice now: pale turquoise, with flaws inside it and the sky mirrored at a distance.'),
      ('lake-low-sun', 'The lake under a low sun', 'A glare path towards the sun.'),
      ('ice-island', 'The ice island', 'Spires and the arch take light through their edges; the ground sparkles.'),
      ('cavern', 'The Crystal Cavern', 'The rock is lit live by the great crystals, so a crystal shot out takes its colour off the walls.'),
      ('restaurant', 'La Carreta\'s hall', 'Every lamp lights the room (four did, by mesh): pools of warm light and darker corners.')]),
]

PAGE = '''<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Winter Isle effects before and after</title>
<meta name="claude:search" content="Before-and-after pictures of the Big Christmas Walk mod's graphics rework: snow, fire, falling snow, lights, ice and the covered bridge's new moving walkway. Each pair is a slider to drag between the old build and the new one, taken from the same place, hour and camera. A review page with notes on what changed, what is off by default and the measured frame rate.">
<link rel="preconnect" href="https://fonts.googleapis.com">
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Bricolage+Grotesque:opsz,wght@12..96,500;12..96,700&family=IBM+Plex+Sans:wght@400;500;600&display=swap">
<style>
/* layout: one reading column; each pair a full-width frame with a drag handle, its caption beneath */
:root {
  --bg: #f3f5f7; --panel: #ffffff; --ink: #16222e; --soft: #55677a; --line: #d5dce4; --accent: #0f6e8c; --accent-ink: #ffffff;
  --display: "Bricolage Grotesque", "Segoe UI", system-ui, sans-serif;
  --body: "IBM Plex Sans", "Segoe UI", system-ui, sans-serif;
}
@media (prefers-color-scheme: dark) {
  :root:not([data-theme="light"]) { --bg: #0e151c; --panel: #16202a; --ink: #e6edf3; --soft: #9fb0c0; --line: #2a3846; --accent: #6cc7e2; --accent-ink: #06222c; color-scheme: dark; }
}
:root[data-theme="dark"] { --bg: #0e151c; --panel: #16202a; --ink: #e6edf3; --soft: #9fb0c0; --line: #2a3846; --accent: #6cc7e2; --accent-ink: #06222c; color-scheme: dark; }
* { box-sizing: border-box; }
html { scroll-behavior: smooth; }
@media (prefers-reduced-motion: reduce) { html { scroll-behavior: auto; } }
body { margin: 0; background: var(--bg); color: var(--ink); font-family: var(--body); font-size: 16px; line-height: 1.55; }
main { max-width: 1180px; margin: 0 auto; padding: 28px 20px 64px; display: flex; flex-direction: column; gap: 40px; }
header { display: flex; flex-direction: column; gap: 14px; }
h1 { font-family: var(--display); font-weight: 700; font-size: clamp(1.9rem, 4vw, 2.7rem); line-height: 1.1; margin: 0; text-wrap: balance; }
h2 { font-family: var(--display); font-weight: 700; font-size: 1.55rem; line-height: 1.2; margin: 0; text-wrap: balance; }
h3 { font-family: var(--body); font-weight: 600; font-size: 1rem; margin: 0; }
p { margin: 0; max-width: 68ch; }
.lede { font-size: 1.08rem; color: var(--ink); }
.soft { color: var(--soft); }
nav { display: flex; flex-wrap: wrap; gap: 8px; }
nav a, .mode button { font: 500 0.92rem var(--body); color: var(--ink); background: var(--panel); border: 1px solid var(--line); border-radius: 999px; padding: 6px 14px; text-decoration: none; cursor: pointer; }
nav a:hover, .mode button:hover { border-color: var(--accent); }
nav a:focus-visible, .mode button:focus-visible, .cmp input:focus-visible + .handle { outline: 3px solid var(--accent); outline-offset: 2px; }
.mode { display: flex; flex-wrap: wrap; align-items: center; gap: 8px; }
.mode span { font-size: 0.92rem; color: var(--soft); }
.mode button[aria-pressed="true"] { background: var(--accent); border-color: var(--accent); color: var(--accent-ink); }
section { display: flex; flex-direction: column; gap: 18px; scroll-margin-top: 16px; }
.pairs { display: flex; flex-direction: column; gap: 26px; }
figure { margin: 0; display: flex; flex-direction: column; gap: 8px; }
.cmp .frame { position: relative; border-radius: 10px; overflow: hidden; border: 1px solid var(--line); background: #000; aspect-ratio: 16 / 10; }
.cmp img { position: absolute; inset: 0; width: 100%; height: 100%; object-fit: cover; display: block; max-width: 100%; user-select: none; -webkit-user-drag: none; }
.cmp img.before { clip-path: inset(0 calc(100% - var(--pos, 50%)) 0 0); }
.cmp .tag { position: absolute; top: 10px; font: 600 0.78rem var(--body); letter-spacing: 0.04em; text-transform: uppercase; color: #fff; background: rgba(10, 18, 26, 0.72); padding: 4px 9px; border-radius: 6px; pointer-events: none; }
.cmp .tag.b { left: 10px; } .cmp .tag.a { right: 10px; }
.cmp .handle { position: absolute; top: 0; bottom: 0; left: var(--pos, 50%); width: 2px; margin-left: -1px; background: #fff; box-shadow: 0 0 0 1px rgba(0, 0, 0, 0.35); pointer-events: none; }
.cmp .handle::after { content: ""; position: absolute; top: 50%; left: 50%; width: 34px; height: 34px; margin: -17px 0 0 -17px; border-radius: 50%; background: #fff; box-shadow: 0 1px 6px rgba(0, 0, 0, 0.45);
  background-image: linear-gradient(90deg, transparent 13px, #16222e 13px, #16222e 15px, transparent 15px, transparent 19px, #16222e 19px, #16222e 21px, transparent 21px); }
.cmp input { position: absolute; inset: 0; width: 100%; height: 100%; margin: 0; opacity: 0; cursor: ew-resize; }
figcaption { display: flex; flex-direction: column; gap: 2px; }
figcaption span { color: var(--soft); max-width: 78ch; }
.cards { display: grid; grid-template-columns: repeat(auto-fit, minmax(260px, 1fr)); gap: 14px; }
.card { background: var(--panel); border: 1px solid var(--line); border-radius: 10px; padding: 16px 18px; display: flex; flex-direction: column; gap: 8px; }
.card ul { margin: 0; padding-left: 1.1em; display: flex; flex-direction: column; gap: 6px; }
.tablewrap { overflow-x: auto; }
table { border-collapse: collapse; font-variant-numeric: tabular-nums; min-width: 420px; }
th, td { text-align: left; padding: 7px 18px 7px 0; border-bottom: 1px solid var(--line); }
th { font-weight: 600; color: var(--soft); font-size: 0.9rem; }
td.n { text-align: right; }
</style>
</head>
<body>
<main>
<header>
  <h1>Winter Isle effects, before and after</h1>
  <p class="lede">Every pair below was taken from the same place, at the same hour, with the same camera, first in the build as it was and then in the reworked one. Drag across a picture to compare.</p>
  <p class="soft">Clouds and the snow in the air are dealt afresh each time the game starts, so skies differ a little between the two. Most pictures are the player's own view at 2560 x 1600, Very High.</p>
  <nav aria-label="Sections">__NAV__<a href="#notes">Notes and numbers</a></nav>
  <div class="mode" role="group" aria-label="Set every picture"><span>Set every picture to</span>
    <button type="button" id="all-before" aria-pressed="false">Before</button>
    <button type="button" id="all-split" aria-pressed="true">Split</button>
    <button type="button" id="all-after" aria-pressed="false">After</button>
  </div>
</header>
__SECTIONS__
<section id="notes">
  <h2>Notes and numbers</h2>
  <div class="cards">
    <div class="card"><h3>Built, then left off</h3>
      <ul>
        <li>Sun shafts in mist. Looked at in the game, the pass laid a pale veil over every low-sun view for half of each day. It is a setting, off as shipped.</li>
        <li>The player's own breath before their own eyes: a white puff in the middle of the picture. Other players' breath shows.</li>
        <li>A skirt of snow at the foot of fir trunks: it drew with holes in it.</li>
        <li>Frost at the screen's edge in a blizzard: a setting, off.</li>
        <li>The mountain's own shadow across the lowland at dusk is at half strength: at full it took every sunlit slope from the last hour and a half of each day.</li>
      </ul></div>
    <div class="card"><h3>Found and fixed on the way</h3>
      <ul>
        <li>With two sets of flakes in the pack, the game drew both with the far set's settings: nothing fell near the player, and none in a lamp's light. Fixed before these pictures.</li>
        <li>Falling snow could hardly be seen from late morning to mid afternoon; midday now keeps a light fall.</li>
        <li>The bridge's island end stood up to a metre over the sand; a boarded ramp runs down to it.</li>
      </ul></div>
    <div class="card"><h3>Not tested</h3>
      <ul>
        <li>A second player. Everything was tried alone on the test save.</li>
        <li>Other graphics cards, and a long session.</li>
        <li>Effects in motion were judged from stills and short looks, not played for hours.</li>
      </ul></div>
  </div>
  <h3>Frame rate at the twelve island viewpoints</h3>
  <p class="soft">This laptop (RTX 5070 Laptop, 2560 x 1600, Very High, uncapped, hour 13). Readings at one viewpoint moved by up to 8 fps between passes of the same build, so the two builds are level within the noise.</p>
  <div class="tablewrap"><table>
    <thead><tr><th>Build</th><th>Mean fps</th><th>Mean 1% low</th><th>Lowest viewpoint</th><th>Video memory</th></tr></thead>
    <tbody>
      <tr><td>Before</td><td class="n">52.2</td><td class="n">42.0</td><td class="n">34.4</td><td class="n">5.99 GB</td></tr>
      <tr><td>After, first pass</td><td class="n">50.3</td><td class="n">45.3</td><td class="n">34.8</td><td class="n">6.26 GB</td></tr>
      <tr><td>After, second pass</td><td class="n">53.0</td><td class="n">46.6</td><td class="n">37.2</td><td class="n">6.22 GB</td></tr>
    </tbody>
  </table></div>
</section>
</main>
<script>
(function () {
  var figures = Array.prototype.slice.call(document.querySelectorAll('.cmp'));
  function set(figure, value) { figure.style.setProperty('--pos', value + '%'); }
  figures.forEach(function (figure) {
    var input = figure.querySelector('input');
    input.addEventListener('input', function () { set(figure, input.value); pressed(null); });
    set(figure, input.value);
  });
  var buttons = { 'all-before': 100, 'all-split': 50, 'all-after': 0 };
  function pressed(id) { Object.keys(buttons).forEach(function (k) { document.getElementById(k).setAttribute('aria-pressed', k === id ? 'true' : 'false'); }); }
  Object.keys(buttons).forEach(function (id) {
    document.getElementById(id).addEventListener('click', function () {
      figures.forEach(function (figure) { var input = figure.querySelector('input'); input.value = buttons[id]; set(figure, buttons[id]); });
      pressed(id);
    });
  });
})();
</script>
</body>
</html>
'''


def picture(src, dst):
    im = Image.open(src).convert('RGB')
    h = int(round(im.size[1] * WIDTH / im.size[0]))
    im.resize((WIDTH, h), Image.LANCZOS).save(dst, quality=84, optimize=True, progressive=True)


def main():
    os.makedirs(os.path.join(OUT, 'img'), exist_ok=True)
    nav, sections, files = [], [], ['index.html']
    for sid, heading, about, scenes in SECTIONS:
        pairs = []
        for scene, title, look in scenes:
            before, after = os.path.join(SRC_BEFORE, scene + '.png'), os.path.join(SRC_AFTER, scene + '.png')
            if not (os.path.exists(before) and os.path.exists(after)):
                print('missing', scene)
                continue
            for tag, src in (('before', before), ('after', after)):
                name = 'img/%s-%s.jpg' % (scene, tag)
                picture(src, os.path.join(OUT, name))
                files.append(name)
            t = html.escape(title)
            pairs.append(
                '<figure class="cmp"><div class="frame">'
                '<img class="after" src="img/%s-after.jpg" alt="After: %s" loading="lazy">'
                '<img class="before" src="img/%s-before.jpg" alt="Before: %s" loading="lazy">'
                '<span class="tag b">Before</span><span class="tag a">After</span>'
                '<input type="range" min="0" max="100" value="50" step="1" id="cmp-%s" aria-label="%s: drag between before and after">'
                '<div class="handle"></div></div>'
                '<figcaption><h3>%s</h3><span>%s</span></figcaption></figure>' % (scene, t, scene, t, scene, t, t, html.escape(look)))
        nav.append('<a href="#%s">%s</a>' % (sid, html.escape(heading)))
        sections.append('<section id="%s"><h2>%s</h2><p>%s</p><div class="pairs">%s</div></section>' % (sid, html.escape(heading), html.escape(about), ''.join(pairs)))
    page = PAGE.replace('__NAV__', ''.join(nav)).replace('__SECTIONS__', '\n'.join(sections))
    with open(os.path.join(OUT, 'index.html'), 'w', encoding='utf-8', newline='\n') as f:
        f.write(page)
    total = sum(os.path.getsize(os.path.join(OUT, n)) for n in files)
    print('%d files, %.1f MB, into %s' % (len(files), total / 1e6, OUT))
    with open(os.path.join(OUT, 'files.txt'), 'w', encoding='utf-8') as f:
        f.write('\n'.join(files))


if __name__ == '__main__':
    main()
