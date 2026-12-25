# Regression ledger

What each release candidate was checked on, what was not, and the problems known when it shipped. Newest first. One
entry a release; evidence by path (logs, csvs, shots) so a later session can look again. "Alone" means the one test
player on the "BWM Test" save with the dev profile; anything with two players waits for the friends' walk.

## 2026-12-25: the evening's requests (pings, railings, gondola, skis, discs, Summit Shot, megaphones, hookshot, lamp snow)

Released and installed on this PC as 2026.12.25-0bff464 (both restaurants): 60 pack and plugin files byte for byte the tested ones,
`CpuAffinity` kept, the menu 10.4 s after a Steam start.
CLAUDE.md: "The changes of 2026-12-24". Every pack built again (three lanes, the island last), 45 of 45 current. Checked alone, on the first PC:
- Gondola (`tools\record\gondolatest.py`): with the fix off, the test player stood up, walked and jumped and was carried off up the line; with it, set on
  the deck at the bottom and walking; stood up 250 m short of the top at 19 m/s, 0.6 to 1 m from the cabin's middle all the way, out on the top deck by jump.
- A board (`skifall.py`): thrown up from the run, down 40 and 49 m in one go, never dazed, still in the hand; put down 285 m lower, no daze.
- Discs: `Discs.cs` offline; in the game 10 m into the chains, 0.0 m off its line; 366 m along and 41 left over a 480 m drop off the summit.
- Warehouse (`Z:\Temp\claude\BigWalkMods\ph\wh24.py`): railings stop a walk and are jumped with a 1.4 m run-up (2.5 m drop: no daze; 5 m: dazed); a crouched
  player crawls through a rack on the floor and on a tier where one upright is stopped. Pings: two dummies apart, this PC's player hiding (3 m does not reset, moving away
  does), 60 s at the defaults, none with the switch off. The listener's loudest: -13 dB from 4 m, -20 from 12, -27 from 30, -30 from 45, over -38 to -32 of background.
- Summit Shot (`summitshot.py`): lamps answer the gallery being entered and left; the wrong basket and a ball not thrown from the pen do nothing; four called hits win. Day and night.
- Megaphones: eight, each its own channel, again after a reload; used, only the one in the hand is heard. Hookshot: held, looking up and down, and pulling (`shots\hook-fp-*.png`).
- Lamps at 18.4, 23.5, 6.6 and 12 h from the place of the user's mark: no balls of snow (`shots\lamp-*.png`).
- `test offline`, `validate`, `test game` (45 packs, reload and synchronization).

Not checked: a second player (hearing a megaphone or a ping, a friend's view of a held cabin rider, a real throw called by a real spotter); the monsters and a light gun
against a rider (the guard is one line each); how the ping sounds; a disc let go by hand; the frame rate. One warehouse thing of 1193 no ray reaches (Toolbox 28).
The "BWM Test" save has Summit Shot won since.

## 2026-12-24: the effects rework and the moving walkway

Released and installed on this PC as 2026.12.24-6d2ac51 (both restaurants), rebuilt here from the sources tested on the
laptop on 2026-12-21. CLAUDE.md: "The effects rework". Checked alone, on the first PC (RTX 4090):
- `bwm.ps1 shaders` (36 shaders, no errors), `test offline`, `validate`, `test game` (45 packs, reload and synchronization).
- Both belts ridden standing: 75.7 m in 13.6 s and 74.2 m in 13.2 s. The beach ramp walked down and back up, never stuck.
- The 27 scenes of `tools\review\pageshots.ps1` (`shots\effects\page-rel1224`) looked at: bridge, snow, cabins, hearth,
  lake, fires, lights, cavern, ice island, La Carreta inside, blizzard. Both screen passes proven, none switched off.
- The zip's 61 plugin files are byte for byte the tested ones (`version.txt` is the package's own). Installed over
  2026.12.19-ac70e27 with its own Install.ps1; `CpuAffinity` kept; the menu 9.8 s after a Steam start.

Not checked: a second player; the frame rate on this PC; Cast Iron Pizza's inside; hours of play; a walk in the installed
copy (its menu only).

Known: the game's private memory passed 14 GB in the test session, which had reloaded every pack once (12 GB after a reload
was seen on 2026-12-12).

## 2026-12-19: La Carreta rebuilt as a round hall, from the user's photographs

Released and installed on this PC as 2026.12.19-ac70e27 (both restaurants). The La Carreta-alone edition was built and
checked but not packaged again.

CLAUDE.md: "La Carreta is a round hall since 2026-12-19". Checked alone, on the default build (both restaurants) and on
La Carreta alone (`-Restaurant LaCarreta`, the south-west lot):
- Shots by day and at midnight, outside and in (`shots\rc-r1-*.jpg`, `rc-r2-sheet.jpg`, `rc-m1-sheet.jpg`).
- Walked with the game's input: in and out of the door on both lots (7.1 m each way), across the front of the island,
  through the kitchen's doorway, behind the bar; stopped by the island (1.93 m from the middle), the partition under the
  pass, a wall post and the outside wall.
- Seats with the game's own click: a serape booth's from either side, an orange booth's, the waiting bench, a table's
  chair, a bar stool: all six sat.
- No snow indoors in either restaurant from the player's own view (`shots\rc-r2-selves.jpg`): the plugin now knows each
  restaurant's room box. **In release f3ee2f8 it knew one of the two** (both were named "Indoors Pizzeria"), so it snowed
  inside the other; not noticed then because the shots were taken with a camera of their own.
- Cast Iron Pizza built from the changed shared code and looked at outside and in: as before.
- `bwm.ps1 test game` (45 packs), `validate`, `test offline`: passed. `build-changed -DryRun`: packs up to date.

Not checked: a second player; carrying the skillets and the chips; the frame rate inside the hall; Cast Iron Pizza
alone (`-Restaurant CastIronPizza`) since the terrace's code changed; the build's warning counts 7,877 corners of drawn
meshes with no normal in La Carreta's pack (4,101 before; the old building and other packs carry such counts too, and
no glowing disc was seen in any shot).

## 2026-12-18 (evening): both restaurants on the summit by default

Released and installed on this PC as 2026.12.18-f3ee2f8 (both restaurants). Packaged, not released:
2026.12.18-f3ee2f8-lc (La Carreta alone, for the wider audience's repository to come).

CLAUDE.md: "The summit's restaurants are a build flag". Checked alone:
- Both: the summit from above and both buildings from the snow by day and at midnight (`shots\both-sheet2.jpg`); from the
  snow up La Carreta's ramp and in through its door and back down; its pad to the plaza and the plaza's pad to the
  pizzeria's door; `bwm.ps1 test game` with 45 of 45 packs; `validate`, `test offline`.
- La Carreta alone (`-Restaurant LaCarreta`): built, seen on the south-west terrace, walked in through the door, 44 packs;
  its zip holds no file or text naming the pizzeria. `bwm.ps1 release` refused that zip.
- The island's pack rebuilt (it no longer bakes La Carreta's light strings): its data beside the plugin and the dressing
  check's cache unchanged.

### Not checked
- Two players anywhere on the summit; players of different editions trying to join each other.
- The frame rate at the summit with both restaurants; the pizzeria alone (`-Restaurant CastIronPizza`) since the lots
  were made (its code path is the south-west terrace's, as in Both).
- The gondola's cabins passing the east terrace's north corner (about 8 m aside by the plan; not watched).

## 2026-12-18: the summit's restaurant a build flag; La Carreta in the public build

Released as 2026.12.18-337c17f (public, La Carreta; GitHub). The user's edition, 2026.12.18-edfbed3-cip (Cast Iron Pizza),
packaged and installed on this PC, not released.

CLAUDE.md: "The summit's restaurant is a build flag". Checked alone:
- La Carreta in the game by day and at midnight, outside and in (`shots\car*.png`); the door walked in and out, the tiled
  steps up and down, the kitchen's doorway; a bar stool, a table chair, a left and a right booth, the corner bench and the
  waiting bench sat on with the game's own click; the plaza's teleporter pad to the door.
- The pizzeria built with `-Restaurant CastIronPizza` and looked at outside and in: unchanged by the refactor.
- `bwm.ps1 test game` (44 of 44 packs, ids, snow sync, reload) and `test offline` passed; `validate` passed in both builds.
- The public zip: no file name or text naming the pizzeria; 59 pack and plugin files the tested ones. `bwm.ps1 release`
  refused the -cip zip.
- The island's pack was built again (it bakes La Carreta's light strings now): its data beside the plugin and the dressing
  check's cache unchanged.

### Not checked
- Two players in either restaurant; a public guest joining a -cip host (they should be refused by the version).
- Carrying the fajita skillets and the chips; the frame rate inside La Carreta; a players' update from 14ed409 to the
  public zip on a real install (the installer's own fixtures passed).

## 2026-12-17 (late night): the slopes' puzzles finishable, the runs level across, the half-pipe gone

Released and installed on this PC as 2026.12.17-14ed409 (the zip's 44 packs and plugin byte for byte the tested ones; the menu 9.1 s after a Steam start).

CLAUDE.md: "The slopes checked: Downhill, Slalom, Big Air and the park". Checked alone, the new handling unless said:
- Before any change: Big Air won on a board in one session; Slalom won on skis and 3 of 3 through on a board; Downhill 1
  run of 5 through its lit gates (the rest lost at row 3), its start pad not walked onto from any side
  (`Z:\Temp\claude\BigWalkMods\slopes\padwalk.py`), the half-pipe ridden wall to wall on a board (stopped a dozen times).
- On the final build: Downhill 4 of 4 to the win (skis and board twice each, `need=1`), every gate within 1.2 m of its
  lane's middle; on the build before it (the same rows' rule) also the outside lanes in turn, 4 of 4. The start pad
  walked onto from all four sides. Slalom 6 of 6. The park's kicker 4 of 4 (skis and board, from the cat track and from
  90 m above). Big Air 12 of 12 (each lane, gear and handling) and its run-out in all three lanes.
- The mine's bore audit with every dressing cell on: nothing in the bore. `bwm.ps1 test game` passed. `clipcheck`: 90 things
  the ground shows through, 110 wholly buried, nothing new on the slopes but a gear post and Slalom's finish board by
  0.13 and 0.16 m. Seams as before (L1 14, L2 76, L4 27 and 32, L6 0). Mine line, railway and lodge byte for byte as before.
- `tools\ride\runs.py` on the trial grids: no rise over 0.3 m on any run's middle or 5 and 10 m either side.

### Not checked

- Two players on Downhill (its sensors want a pair), or a person's hands on any of it.
- The frame rate after the dressing was dealt anew (the same counts of trees and rocks, in other places).
- The island by night on the changed runs (the tiny lights along the runs' edges were laid again by the build).

## 2026-12-17 (night): jumping down the mountain no longer outruns the snow

Released and installed on this PC as 2026.12.17-27ed174.

CLAUDE.md: "A flight has the air's drag and the top speed too". Checked alone with the test player on a board, the new handling: twelve rides before the change (the upper face's fall line plain, carving, uncapped,
a jump every 2.5 s; from the summit's edge; the Downhill run plain, stick forward, hopping by test switch and by the game's own jump key; skis hopping) and three after. Hopping the Downhill run: 27 to 29 m/s (37 to 42
before), no trend in the airs; the run ridden plain as before (1 % in the air). Big Air 12 of 12 (`tools\ride\bigair.py`). The model's tests (`test offline`: a hopper on 38 degrees ends no faster than a rider,
a Big Air flight under 0.2 m shorter, a long fall held to 40 m/s) and `test game` passed. Only the plugin changed.
Not checked: a person's hands on it (how much air feels right), two players, Slalom's and Downhill's course tests again (their rides are 0 to 1 % in the air).

## 2026-12-17 (evening): five puzzles reworked from the user's comments on the gallery

Released and installed on this PC as 2026.12.17-68e47a2.

CLAUDE.md: "Five puzzles reworked from the gallery's comments". Checked alone on the test save, with the game's own pick-up and drop (`WornGear.TestHold`, `TestDrop`) and test switches for other players. **Snowman:** one built by hand
(each ball picked up where it lies, let go before the plot), the small ball lifted and put back, the large one pulled out (the others fall), all three snowmen by the switch to the win; a first version let a lifted ball fall through the
ground in the hand. **Snowball Range:** four lanes: one hit lit for 2 s, a ball let go out on the range not counted, the fourth hit 3 s late not counted, three rounds to the win; one player: one basket, three held balls to the win; all 24 balls back in the
buckets; day and midnight. **Blizzard Walk:** the order seen only with somebody in the nest (the test player stood in it), five in order to the win, a found alcove again (nothing), a wrong one and an empty nest (a new order), a brief step
(nothing). **Sleigh Run:** a present off the shelf and a load checked with the game's own use, 3, 4 and 5 right, the win; the build fires 120,000 lines of voice: only rooms next to each other have open ones. **Summit Shot:** up the ramp, the door opened and
shut with the game's use from both sides, walked into the gallery; a ball let go in the pen counts, one let go in the gallery does not. Snow Bridge's blocks laid in their slots by the player's own drop (not possible to test before). Every pack
rebuilt, `test offline` and `test game` passed.
Not checked: two or more players (voices in the shed above all: the game's own muffling was not heard, only the walls' lines counted), a real throw (how hard the far and the sliding baskets are, whether a snowball thrown at a snowman sticks),
a present handed through a hatch by two people.

## 2026-12-17 (afternoon, second): Snow Bridge for two or more, the hint posts the host's choice

Released and installed on this PC as 2026.12.17-47fd602.

CLAUDE.md: "Snow Bridge, two or more", "Hint posts". Checked alone on the test save, with test switches for the second player and for laying blocks: the board empty from the hut's porch and filled in once the player stood in it;
three wrong blocks sent home; the order dealt anew after the hut stood empty; three right blocks judged only when somebody read; both spans up; the win on the far bank; a stop and a new start; a pack reload; a block picked up
with the game's own use, its symbol with it in the hand; day and midnight. The orders: 4,000 deals. Hint posts: off by default in all 35 places, on by the row on the host's page (clicked), the rules by the reader, off
again with the start posts' caps on, Prop Hunt's board with its frame. Snow things on a thawed coast are snow (`_Loose`).
Not checked: a block put down in a slot by a player's own throw or drop (no test input lets go of a thing; the slots were filled by sending blocks there), two real players and their voices across 9 m, a guest's PC hearing that the posts
are on.

## 2026-12-17 (afternoon): the sleigh's bells higher, faster and in a space; the laugh gone

CLAUDE.md: "Santa's sleigh", Sounds. The user, having heard the first. Checked alone by measurement: the loop's centre of weight 6.9 kHz (from 4.4), 3.44 strong shakes a second (from 2.08), 10 dB from a beat to the wash under it, no step at its seam,
as loud as the old one to the ear's weighting (-18.9 against -19.3 LUFS); in the game from the airfield (`clip\santa4.mp4`) the bells' band rises 13 dB as he comes, to the wind's own level at 56 m; no laugh anywhere on the way; he still waves and looks round.
Every pack rebuilt. Released and installed as 2026.12.17-de61b34. `test game` failed on the first start after the rebuild (every pack read cold: the start's black screen reached its limit of 25 s, which the test forbids) and passed
on the next. Not checked: anybody's ear on the new bells, two or more players.

## 2026-12-17 (noon): release 2026.12.17-1bc23c2, Santa's sleigh, the ice island filled out, the baby T-rex

CLAUDE.md: "Santa's sleigh (2026-12-17)", "What fills it", "The baby T-rex". Checked alone. **The sleigh:** stays in by day (40 s at 12 and 16 h with the mean set to half a minute) and set out by itself three times of three at 21 h
(after 4, 60 and 64 s); flown over the summit and the lowland, looked at held still from six sides and filmed from the ground (`clip\santa3.mp4`); from the ground at 49 m the bells -32 dB at 100 m against an ambience of -40, the laugh -15 at
64 m (at 0.7; now 0.6); 161.4 fps with it 158 m off against 163.2 and 163.5 without; gone and back after a pack reload. **The T-rex:** woken, petted with the game's own use, followed 16 points across the isle, sent to five places and home again
(a first version was stuck in its own doorway, on a small stone, at a ground's corner and among the crown's spires: each is in `IcePuzzles.Rex.cs`); after a reload asleep and woken again. **The isle:** twelve views by day and by
night; 149 to 163 fps on it at Very High. Every pack rebuilt (the Winter Isle's own files unchanged), `test offline`, `test game` and `validate` passed. Not checked: two or more players (the sleigh and the T-rex as another PC shows them,
a friend petting it), anybody's ear on the six new sounds, a weaker graphics card.

## 2026-12-17: release 2026.12.17-a37b80c, the ice island solid again

CLAUDE.md: "It is a sixth of its first size". The glass, its pass and its shader taken out, snow over whiter `BWM/Ice` back. Checked alone: looked at by day, at sunset and at midnight, from above, below and inside the puzzles; Frozen
Freight's answer, Snowball Drop by the bot and Black Ice's three crossings to their wins (a first run counted two: the test's teleports had dropped the blindfold); a block pushed and the yard reset with the game's own use; the plane
down on the runway and stopped with 43 m to spare; footsteps the snow's; 134 fps at Very High on it. Every pack rebuilt (1070 s; the Winter Isle's own files unchanged), `test offline` and `test game` passed, the zip's 43 packs and plugin are the
tested build's, this PC's 575cf74 updated in place. Not checked: two or more players, a landing by a person, another make of graphics card.

## 2026-12-16 (late night): release 2026.12.16-575cf74, prop hunt's button, guesses and outline; the ice island a sixth of its size and glass

CLAUDE.md: "Prop hunt since 2026-12-16", "It is a sixth of its first size, and glass". Checked alone with the game's own use: the hut's button from inside; nothing from the sign, through the wall or from outside the doorway;
a second press while hiding and as the dark lifts does nothing; giving up later does; six wrong guesses, the clock untouched; a dummy and this PC's own hider outlined at 30 s, still outlined 4 m away, not at 5.8 m, again 30 s
later. On the ice island: all three puzzles played to their wins (Frozen Freight's answer, Snowball Drop by the bot twice, Black Ice's three crossings and a fall); every stair, gate and room walked, and the paths between them; up by
jetpack (85 s) and by plane, down on the shorter runway with 40 m to spare (the first try glided off its end: planes settle now); looked at by day, at sunset, at midnight, from below, at Very High, Medium and Very Low, and on Direct3D 12 with hardware ray tracing and extra frames on; after a reload; 121 to 151
fps on it. Every pack rebuilt (1056 s; the Winter Isle's own files byte-identical); `test offline` and `test game` passed. Not checked: two or more players at any of it, a landing by a person, another make of graphics card, how extra frames over the glass look in motion.

## 2026-12-16 (night): release 2026.12.16-033d983, the ice island, the graphics options, the settings row

`graphics` and `ice-island` merged into `main` (the entries below say what was checked of each). Every pack rebuilt from `main`; `test offline` and `test game` passed (the latter once gave up on the snow's round trip at 300 s: the test save's 25,749 blocks take
about that long at 32 KB a second; it waits longer now); the three puzzles started once more; the zip's 58 packs and plugin files are the tested build's; the installer updated this PC's ab14078, kept `CpuAffinity`, menu 19.2 s after a
Steam start. Its manifest says dirty: 70 generated pictures and materials, repainted in the build, were not committed yet. Not checked: two or more players at anything new.

## 2026-12-16 (night): the review before the merge

Four reviewers over the whole diff of `graphics` and `ice-island`, each with a second agent that tried to refute its findings, and one for what they missed: 12 faults stood, 4 claims did not. Fixed and, where one PC can,
tried in the game: gates the host held open before hosting never reached friends (said before the link was there); a guest's own old mask taken for the next host's; a guest's view of the host's page showed their
own settings; a plane on the ice island went home after 15 minutes while its party was at a puzzle; Black Ice's third fall could leave the walker on the new way, uncounted; dinosaurs heard players 600 m overhead; the symbols' sheet given
once a session; hardware ray tracing left the mainland without the screen-space light, and the ice island out of its scene; with frame generation the game's sky cube kept wrong faces, vertical sync was given
back wrongly, and two loading stalls passed for a slow screen; the build checks now know that the ice puzzles are built with the island's shape, and that the plugin's shaders have a source. Not tried: the second walk of a session, a guest's PC.

## 2026-12-16 (night): the mod's row in the game's settings

CLAUDE.md: "The mod's row in the game's settings". Checked alone, in the pause menu and the main menu: both pages, arrows and two-way choices, each change in force at once and in the config (bounced light, frame
generation, footsteps with a sample step); Planes and Jetpacks opened for the host's walk (the hangar's doors too) and shut again; the links a controller follows, row by row; the game's other pages unchanged; nothing of
ours in the game's own saved settings. Not checked: a real controller, a guest's view of the host's page, other languages (ours is English), a narrow or ultra-wide screen.

## 2026-12-16 (night): the floating ice island and its three puzzles

CLAUDE.md: "The ice island". Checked alone: flown up by plane (a wide climb, lined up, down on the runway, out beside the plane) and by jetpack from the beach (89 s); every stair, tower, gate and sealed
room walked with the game's input; Black Ice in the blindfold to its win (a wrong plate, the fall, put back on the bank, three crossings by three ways); Frozen Freight: a push and the red button by the
game's own use, then its answer played to the win; Snowball Drop: a ball let go and a bar tipped by use, then won by the test bot; a look by day and at 23:30; the plaza 155.7 fps with the island and
160.8 without (Very High), 141 on the island. Not checked: two or more players at any of it (the split maps of three players, the intercoms, the relay, a joiner mid-game), whether the difficulty is right for people, the six sounds by ear, a
walk of the Black Ice by voice.

## 2026-12-16 (night): bounced light, ray traced light, extra frames (all optional, off)

CLAUDE.md: "Optional graphics". Checked alone: each level at six places (a wood, a cabin, the plaza, the cavern, the hamlet at night, the
mine) on Direct3D 11 and 12; what each costs; made frames beside the real ones after them while walking, turning with the hookshot in hand and
flying a plane straight and banked (the same to the eye with `Travellers`, the cockpit in pieces without); level 4 asked for without
Direct3D 12 (falls back to 3); both off gives the game's own settings back. The release tools ship `WinterWalk.graphics` (until then they would
not have). Every pack was rebuilt for the shaders' own colours. Not checked: another make of graphics card or an older one; even pacing by eye (this PC's screen
was a virtual one that holds any game with vertical sync on to 4 fps); long play; a train or mantrip ride with extra frames on.

## 2026-12-16 (evening): release 2026.12.16-ab14078, regional fireworks, gear and riders fitted to their bodies, the recut trailer

The user: "Add more firework stations at the various towers, and make them different colors depending on the region of the
island. Also, for the trailer, there are portions where the players had no body (the minecar), or objects were not placed on
the players body correctly (jetpack looks like its floating in space)". The faults were the game's own, as friends saw them, so
they were fixed there and the shots filmed again. CLAUDE.md: "Firework stations", "Worn gear fitted to the body", "Where a
seated player's body goes". Every pack rebuilt (`build-changed`, 994 s).

### Checked, alone

- The ten tower stations looked at by day; real presses at the airport (two red shells, day), The Tree (green) and the summit
  (violet, from 1.5 km, night). A full display of 17 shells at once: 158 fps before, 159 during (Very High, uncapped).
- The booms by the listener's meter: -27 dB at 105 m, -34 at 400 m, over an ambience of -39 to -41. Nobody has heard them.
- A body in every kind of seat, filmed from outside: mantrip, gondola cabin, lift chair, both plane seats, coach, armchair,
  stool, lodge bench, booth, bar stool, table and terrace chairs; the radios still reached and sending from a mantrip, a coach
  and both plane seats; the pilot's and the front rider's own views.
- Skis, board, poles and jetpack standing, crouched, carving and flying; a horned and a long-necked dinosaur ridden (the plated
  one was hidden by others in its shot); the hookshot held and fired.
- `bwm.ps1 test offline` and `test game` to their ends; the island's data files unchanged.

### Not checked

- A second player's own PC drawing any of it; a joiner pressing a station; the sounds by ear; a jetpack worn over a backpack
  since its fit changed. (Getting off a lift chair was tried at the top, after its seat moved: set down on the deck.)

### The release

- Packaged from ab14078 (clean tree, `verify-package` passed), https://github.com/tryjumping1993/BigWalkMods/releases/tag/v2026.12.16-ab14078;
  installed here over 3e4267a with its own installer, the `CpuAffinity` line kept, the menu 11.6 s after a Steam start.

## 2026-12-16: release 2026.12.16-3e4267a, boughs that bend where they are touched and rest on what is there

The user: the tree interactions "currently do not rest up against the environment realistically, and fling out of the way
cartoonishly when a player approaches branches"; and "Merge all work into the default branch, and only work there". `main` was
fast-forwarded to `island-spike` (b14f98a) and everything since is on `main`. CLAUDE.md's "Boughs that bend where they are
touched" says what replaced the formula of 2026-12-13. Every pack rebuilt (`build-changed`: all 39, 947 s).

### Checked, alone

- The simulation offline (`tools\tests\Boughs.cs`, in `bwm.ps1 test offline`): nothing moves before it is touched, every bough
  comes to rest, no rod stretches, much the same at 30, 60 and 144 fps, a settled bough stays out of the ground and sleeps.
- Films and stills in the game (`Z:\Temp\claude\BigWalkMods\trees`, `tools\record\boughs.py`): walks past a trunk on level and
  steep ground, a sprint, first person, standing and crouched in a fir; firs at rest with the bends off and on on slopes, by
  three rocks, Big Air's mast and the mine yard's stand.
- The twelve viewpoints: 155.5 fps on average against 155.4 with bb4dcfc's island and plugin the same hour (single views from
  3.5 % slower, w4, to 9 % faster, w12); the densest forest, walking: 143 and 151 fps with it on, 151 and a disturbed 113 off.
- `bwm.ps1 test game` to its end (before the first-use compile was moved behind the start's black screen). It had stopped at
  `SnowTrails.RoundTrip`: the companion could not set a text; now it can.
- Every file the island writes but `WinterIsle.boughs` the same as before; The Tree's and Hold the Star's firs as before.

### The release

- Packaged from 3e4267a (clean tree; `verify-package` passed; plugin and island pack the same as the profile's), published as
  https://github.com/tryjumping1993/BigWalkMods/releases/tag/v2026.12.16-3e4267a; installed here over bb4dcfc, `CpuAffinity`
  kept, the menu in 11.5 s from Steam (`logs\startup-20261216-015722.csv`).

### Not checked

- A second real player among the boughs (a test body sent through at 2 and 15 m/s moved them, seen by its counts only); skiing
  or flying through a wood by film; the snow's puffs at night.

## 2026-12-14: release 2026.12.14-bb4dcfc, the radios' microphone buttons as the game starts them; passes in slices

Found after cc0f78c (a review of that release): its re-apply gave 29 radio microphones a desk button the game's own radios
start without, and each pass took 46 to 65 ms in one frame, two of them after the start fade (`[start] +17.36 s: a 64 ms
frame ... worn gear 49.10`, `+47.38 s: a 77 ms frame ... worn gear 65.32`).

### Checked, alone

- The game's own lookout radios in a fresh walk: "microphone-desktop-Button" and its "-Depressed" both hidden (Lookout_RedCone,
  Lookout_BlueTube); after this release all 40 in the walk hidden, the copies included.
- The copied FM radios silent at state 0 (only ambience, a GPS's fan and the voice microphones within 3 m: `WornGear.TestSounds`),
  so their switch shown off is right.
- In a fresh walk: the first pass done before the fade lifted, no frame of the passes in the start-up trace, Winter Walk about
  1 ms a frame in the heartbeats; the copied belts' and backpacks' looks still managed (10).

### The release

- Packaged from bb4dcfc (clean tree; `verify-package` passed; the plugin the same as the profile's), published as
  https://github.com/tryjumping1993/BigWalkMods/releases/tag/v2026.12.14-bb4dcfc; installed here over cc0f78c, `CpuAffinity`
  kept, the menu in 6.5 s from Steam. cc0f78c's published notes corrected the same day.

### Not checked

- As cc0f78c's.

## 2026-12-14: release 2026.12.14-cc0f78c, worn gear as its wearer sees it

The user: wearing a belt, "the player can no longer see themselves and just sees the beltstrap floating in space. Other
objects in the mod also exhibit unexpected visuals in the players viewport; review these implementations across the SDK".
CLAUDE.md's "Worn gear as its wearer sees it" says what was wrong and how it is fixed. Plugin only (`WornGear.cs`; no pack
changed).

### Checked, alone

- Found with the game's own pick-up and pocket actions (`WornGear.TestWearNear`, `TestHold`) and `Report`: the game's own
  belt worn has "belt_hung" off; the SDK's copy had it on (state 'placed on hanger' 0, its switch never applied); the
  floating loop in first person (`shots\belt-vs-none.png`: with and without the belt, the body present in both).
- The re-apply in a fresh walk: 33 models switched (29 microphone desk buttons: 4 intercoms and our 25 radio sets; 2 FM radios'
  switch, both sides), none on the later passes, none of the parts Radios.cs trims; no copy's effect wired outside its own copy
  (`TestCensus`). **Wrong in part**: the 29 buttons were not out of step (the game's own radios start without one), and the
  passes caused slow frames after the start fade; see bb4dcfc.
- First person (`shots\fix-fp.png`): the copied belt worn shows the game's fake belt on the body and nothing floating; the
  copied backpack worn has the same models on as the game's own backpack; a jetpack worn shows no belt. The copied belt held
  and dropped shows its closed look, on its hook its hung look (`hooks-fixed.png`, as before the change).
- Held in first person, nothing out of place: the nine Island Gear tools (`hold-sheet.png`), the hookshot, a light gun and
  skis (`hold-sheet2.png`), a worn blindfold (the game's blur). The 125 custom items each draw their own model.

### The release

- Packaged from cc0f78c (clean tree; `verify-package` passed; the plugin the same as the profile's), published as
  https://github.com/tryjumping1993/BigWalkMods/releases/tag/v2026.12.14-cc0f78c; installed here over c0be29f,
  `CpuAffinity` kept, the menu in 7.1 s from Steam.

### Not checked

- Another player's view of the copied belts and backpacks and of a jetpack wearer; a joiner's copies (each PC re-applies its
  own); the night-vision goggles worn on the face.

## 2026-12-13: release 2026.12.13-c0be29f, firs by rocks found round the camera as it goes

Found while checking d3b5e6d's claim about rocks: the walk's one scan finds only the rocks the Dresser has switched on round
the camera when it runs (8, 32 or 231 firs into rocks by where it ran), so a player's walk caught rocks only near where they
first came onto the isle. Plugin only (`TreeSway.StepLocal`); no pack changed (`build-changed -DryRun`: up to date).

### Checked, alone

- A walk whose first scan ran at the plaza (24 firs: 7 built, 17 rocks; then 45 within 150 m once the cells there had woken),
  then a teleport to Big Air with no other scan: 2 s later the rescan there drew in 67 firs within 150 m (2 built, 65 rocks).
  `TestScan` from Big Air: 237 (7 built, 231 rocks), its file listing each rock fir with its rock's place.
- Not by picture: two tries at an A/B of one rock contact by Big Air came out from under the slope and then with another
  boulder filling the view. The mine yard's fir (a building) is still the only contact looked at with the rule off and on.

### The release

- Packaged from c0be29f (clean tree; `verify-package` passed; the plugin the same as the profile's), published as
  https://github.com/tryjumping1993/BigWalkMods/releases/tag/v2026.12.13-c0be29f; installed here over d3b5e6d, `CpuAffinity`
  kept, the menu in 6.5 s from Steam.

### Not checked

- A rock contact by picture; two players; the order of `BwmFirPlace`'s steps (left for the next pack rebuild: CLAUDE.md).

## 2026-12-13: release 2026.12.13-d3b5e6d, fir boughs moved as whole boughs

The fix for what the release before got wrong (its entry's "Found after the release"). CLAUDE.md's "Boughs that lift and
part round players, rest on the snow and stop short of what is built" says how. Every pack built again (BWM/Fir's passes
take the bough's frame; Kit.cs changed).

### Checked, alone

- The island's twelve files beside the plugin byte-identical after the bough frames went into the meshes (so the dressing
  check's cache holds).
- No falling snow (`MineDriver.NoSnow`, `SnowFall.TestCount` 0). A player standing at six places in fir:26 (1 to 2.3 m from
  the trunk, on and between the old eighths), from the side and from outside looking in, off and on, the eye clip off for
  these (`shots\sw2-third-a.png`, `-b`): with it on, from outside the tree, no frond crosses the body at any of them; from
  the side, at 30 and 45 degrees, a bough swung aside stands in front of or over part of the head (the outward views show the
  body clear). First person facing out and
  in (`sw2-first-a.png`, `-b`): with it off fronds filled the view at three of six; on, none within reach of the eye.
- A sapling (2.3 m) and a spruce, and the whole fir from 8.5 m with a player inside (the crown's shape as before).
- A walk through the fir at real speed (`shots\fir-walk.mp4`): the head stays clear passing the trunk.
- The frame rate off and on, uncapped at Very High, three rounds each, with it live: inside the fir 110.9 and 110.7 fps, by the
  mine yard's reach-listed fir 163.1 and 162.6.
- The scan with the sprays' own reach: 7 firs into built things; 5,664 with ground above their lowest tips. Its rock count (32,
  "39 in all" in the published notes, corrected that evening) was only what was switched on round the camera when it ran: see
  the next release.
- The snow steps' board at its new place: its button pressed four times with the game's use (normal, loud, off, quiet, normal).

### The release

- Packaged from d3b5e6d (clean tree; `verify-package` passed; the plugin, the island's and Island Gear's packs the same as the
  tested profile's), published as https://github.com/tryjumping1993/BigWalkMods/releases/tag/v2026.12.13-d3b5e6d; installed
  here over 3d401c1, `CpuAffinity` kept, the menu in 11.4 s from Steam.

### Not checked

- Another player pushing through boughs as this PC draws them (each PC works it out alone); a player sprinting or skiing
  through a fir; a weaker graphics card; the wake's bounce looked at only in the walk's frames; birches, the game's own trees
  and logs, and puzzles' firs (not covered).

## 2026-12-13: release 2026.12.13-3d401c1, boughs that part, rest on the snow and stop short of buildings

The user: "Move the board to be to the left of the cast iron pizza teleporter. Also give the trees and their branches
realistic interactions with the environment and the players". CLAUDE.md's "Boughs that part round players, rest on the
snow and stop short of what is built" says how. Every pack built again (BwmCanopy.hlsl is in every pack's fir shader).

### Checked, alone

- A/B stills with each rule off and on: a player standing in a fir's low boughs hidden inside them (off), the boughs parted
  round the body (on), `shots\sway-ab.png`; the mine yard's gear-stand fir short of the stand's back board, `reach-ab.png`;
  a slope fir's lower boughs along the snow, `ground-ab.png`; a still test body's push in the frame difference, with the
  tree's shadow moving too. A walk through a fir at real speed, `Z:\Temp\claude\BigWalkMods\clip\fir.mp4`.
- The walk's scan: 15 firs drawn in short of something (4 built, 11 rocks); 5,030 of 8,603 with ground above their lowest
  tips.
- The frame rate the same off and on (grove 159/159 fps, plaza 140/141, uncapped at Very High, three rounds each).
- The board left of the pizza teleporter (`shots\board-left.png`).

### The release

- Packaged from 3d401c1 (clean tree), published as https://github.com/tryjumping1993/BigWalkMods/releases/tag/v2026.12.13-3d401c1;
  installed here over 0894044, `CpuAffinity` kept, the menu in 10.8 s from Steam.

### Not checked

- Another player pushing through boughs as this PC draws them; a weaker graphics card's cost of the ground rule; the birches,
  the game's own trees and logs, and puzzles' firs (not covered); the sway seen in first person through a grove.

### Found after the release

- **The push was wrong.** It moved single vertices by one spring for each eighth round the trunk, so every bough of an eighth
  went one way and boughs on a body's far side were driven into it: the "on" picture at the 30-degree spot in `sway-ab.png`
  (sent to the user) has fronds across the torso that the "off" one does not. The release notes' "Branches no longer pass
  through players" was taken out of the published notes the same evening. Fixed in the next release (each bough moved as one
  piece); see its entry.
- The scan's crown was 0.3 of a fir's height, short of where its sprays reach: with the sprays' own reach it finds 7 firs into
  something built and 32 into rocks (4 and 11 here).

## 2026-12-13: release 2026.12.13-0894044, the snow steps' board moved clear of a fir

The user: "move the sign so the branch doesn't clip through the sign". The board kept 3 m from any fir (the stand's rule),
and stood 4.1 m from a full-size one; now `CrownClear` (1.5 + 4.5 x scale + 0.8 m) and only before or beside the stand
(the first new spot was behind it, hidden). At -682.6, -814.7, the nearest crown 2.6 m off; its button pressed with the
game's use there; `shots\snowsteps-sheet.png`. Every pack built again; only Island Gear's scene changed. Published as
https://github.com/tryjumping1993/BigWalkMods/releases/tag/v2026.12.13-0894044; installed here over e834cdb, `CpuAffinity`
kept, the menu in 6.6 s from Steam.

## 2026-12-13: release 2026.12.13-e834cdb, a board for each player's snow step volume

The user: "make the snow step sounds configurable for the user in the world similar to how prop hunt is configured", "off
to the side near the equipment bench". A "SNOW STEPS" board beside the plaza's gear stand (Island Gear); CLAUDE.md's
"Footsteps in the snow" says how it works. Every pack built again (the pipeline counts builder code, textures and the sign
script as shared).

### Checked, alone

- Five presses of the game's use on the button: normal, loud, off, quiet, normal, loud; the config and the lamps followed
  (`shots\snowsteps-sheet.png`).

### The release

- Packaged from e834cdb (clean tree), published as https://github.com/tryjumping1993/BigWalkMods/releases/tag/v2026.12.13-e834cdb;
  installed here over a1c3d33, `CpuAffinity` kept, a Steam start reached the menu in 11.9 s (`logs\startup-20261213-171814.csv`).

### Not checked

- Two players at the board in one walk; the levels heard (quiet and loud are 0.5 and 1.6 of the normal volume, by setting).

## 2026-12-13: release 2026.12.13-a1c3d33, the snow work merged, prop hunt disguises turn with the view

The branch `snow-particles` merged into `island-spike` at the user's word ("You can merge the snow work onto the release
line"; a fast-forward): simulated snowfall, snow on players and their bodies in the snow, powder footsteps (reworked: no
pitched heel, quieter, a little brighter), steps kicking up snow lit as the ground's own, and the steps' clips kept loaded
(they fell silent a minute after they last played). Then prop hunt's disguises turned with their player's view (the user:
"the prop models ... should rotate with the players' viewport"). CLAUDE.md's "Falling snow", "Snow on the players",
"Footsteps in the snow", "Footprints" and "Prop hunt" paragraphs say what was done and how each was measured. Every pack was
built again (`build-changed`: all 38 stale, shared builder code and shaders), in one Unity run of 848 s.

### Checked, alone

- The snow on this build after the merge: on the airfield's snow, crumbs thrown and lying (209 and 95), prints, 47,761
  flakes falling; the snow steps' 39 clips held loaded, no "Cannot create FMOD::Sound" in the session.
- The steps' level against the game's moss step in the Crystal Cavern (gain 1: 0.9 dB under it; 0.75: 3.8 dB), and walk
  steps at full level before and after 75 s idle (the unloading). Clips `Z:\Temp\claude\BigWalkMods\clip\kick3.mp4`
  (sound raised a fixed 13.3 dB: the loudest steps 5.7 dB under the clip before, `kick.mp4`).
- A disguise (a crate, `PropHunt.TestHider` 2) at the camera's yaw (34.8, 341.0, 356.1), settling to 330.0 from a view at
  330.2 (the warehouse's square), following again on looking away; `shots\ph-turn-sheet.png`.

### The release

- Packaged from a1c3d33 (clean tree). `package` first refused ("Stale build"): every `companion` run that session had been
  piped into `Select-Object -First 2`, which stops bwm.ps1 before it records the plugin's stamp (confirmed afterwards). The
  stamp was recorded by hand for the profile's plugin, built at 15:19 from the committed sources and tested: 283 files, zip 357 MB; the plugin and the island's, prop hunt's and dinosaurs' packs byte for byte the tested
  build's. Published as https://github.com/tryjumping1993/BigWalkMods/releases/tag/v2026.12.13-a1c3d33.
- Installed on this PC with its own `Install.ps1 -Yes` over 2026.12.13-f40c1e1; the `CpuAffinity` line kept; a Steam start
  reached the menu in 9.8 s (`logs\startup-20261213-154017.csv`).

### Not checked

- Everything with a second player: another player's snow, hollows and kicked snow, hearing their steps, their disguise
  turning (it follows the turn the game sends; only this PC's own was seen).
- The skis' spray and the kicks by night or from a first-person view (the crumbs' new shading applies to them).
- The published notes first said the snow footsteps' silence was fixed; players never had snow footsteps before this release,
  so that line was taken out of the release's notes the same hour.

## 2026-12-13: release 2026.12.13-f40c1e1, footprints, soft troughs, the march's slices, two old track bugs

From the user's F8 marks 6 and 7 of 2026-12-12 (`session-20261212-215245`): tracks seen up close "look like tiered cliffs
rather than smooth graduations of powder", and players "just step in the snow and it will deform at a slight time lag".
CLAUDE.md's "Tracks" and "Footprints" paragraphs say what was done. Every pack was built again (`BwmTrail.hlsl`, which
every pack's snowy shaders include, changed; the island's ground shader took the march and `BwmPrints.hlsl`).

### Checked alone in the game

- The causes: the ground shader's march (8 fixed slices over 0.26 m, one guess between) drew steep walls as stacked
  slices; the walking trough's wall was half its width; above about 60 fps every walk pressed a ski's 46 mm groove with
  30 mm banks (the speed was the distance since the last press over one frame's time); the trough was sent ten times a
  second and pressed at the body, half a stride behind the planted foot.
- Footprints on the airfield's strip (-575..-545, -950..-840): prints under each foot as it lands (`shots\w2-*.png`,
  `shots\wt1.png`), the feet sunk into them, the line of prints forming behind a walker in a slow-motion film
  (`Z:\Temp\claude\BigWalkMods\videos\steps-walk.mp4`); 255 mm of powder after a forced storm: a 25 cm trench, smooth
  walls, post-holes in its floor once a print's wall was capped (`shots\w5-*.png`); sprinting (a print every 0.7 m) and
  walking crouched; the trough 16 to 18 mm along a whole walk once a stroke outlives a frame off the snow (it grew to
  40 mm and hid the prints), and at 100 fps uncapped a walk pressed the walking trough, not a slide.
- The tile sends: the region copy (`Graphics.CopyTexture`) works in the game's build; standing still nothing is sent;
  the window following the camera sends only tiles that held prints.
- `tools\snow\snowtest.py`: the storm fills the (now shallow) trough, the thaw brings it back faintly, a walk through
  125 mm of powder plows 86 mm. `alivetest.py cut`: the trough (16 to 18 mm) crosses the drift and the drift is cut
  there (`shots\cut-top.png`; the script's own cameras stood in a fir). `SnowTrails.TestPeer`: the copy the same as the
  host's 13,822 blocks.
- Frame rate at Very High, uncapped, looking along the tracks on the strip: 112.5 and 112.4 fps with the prints, 111.4 and
  112.1 without. The twelve viewpoints (`tools\perf\measure.ps1`): 144.2 fps, 145.0 with the tracks' shader path off
  (`_BwmTrail` 0), 145.5 with the monster and Mothra away; Winter Walk's own time 0.45 ms a frame (tracks 0.05). Six
  lowland views facing the mountain (w2, w4, w6, w7, w8, w12) were 9 to 13 % under the 2026-12-12 run (153.3) in all three:
  not this change. Followed up the same day: a fresh start of the same build read 150.8 (w2 151.8, w12 163.7), so it was the
  long test session's state (forced storms and thaws); the snow's state moves the lowland views (the scatter about 5 % at
  w7), and the PC was short of memory (commit 52 of 56 GB, non-paged pool 5.3 GB, the game paged out to 1.4 GB resident
  in one run; back-to-back readings 10 fps apart), so nothing finer could be measured. No release was bisected: nothing
  pointed at one.
- A review found that the "put somewhere else" test had been tied to the time since the last press: after 20 s of standing,
  a set-down 90 m away at ground level pressed a track across the airfield (relief -16 mm at its middle, 117 prints along
  it). Judged frame by frame since: the same repro left no track, and an uncapped walk (98 fps) still presses the walking
  trough.
- The hook on `PlayerFeet.UpdateForFoot` made 3 s into a walk, in every game start since (no crash); made as the plugin
  loaded together with one on `FootstepSound.DoWalkRunLand`, the game crashed in Steam's tier0 1.4 s into the walk.

### The release

- Packaged from f40c1e1 (clean tree): 283 files, zip 356 MB; the zip's 53 packs and plugin files byte for byte the tested
  build's. Published as https://github.com/tryjumping1993/BigWalkMods/releases/tag/v2026.12.13-f40c1e1.
- Installed on this PC with its own `Install.ps1 -Yes` over 2026.12.13-8589601; the `CpuAffinity` line kept; a Steam start
  reached the menu in 10.6 s (`logs\startup-20261213-025116.csv`) and wrote `Footprints = true` into the game folder's config.

### Not checked

- Another player's prints (from the feet this PC draws for them), a joiner's, two players on one path.
- A board or skis at walking pace (the slide groove is unchanged; the feet may or may not step).
- Night (the prints' self-shadow is the sun's only).
- How the old tracks in a player's save look beside new ones (they keep their stored shape).

## 2026-12-13: release 2026.12.13-8589601, prop hunt's clock, switches and outline, the pick modules, gates opened

From the user's walk of 2026-12-12 (`session-20261212-215245`, F8 marks 1 to 5): prop hunt's seekers had too little time
and the tall racks were out of reach; characters glowed white in the warehouse; skis, boards and the pizzeria's pads were
gated; locked gear was invisible to the host and some mantrips not seen; no way to get on a dinosaur with a gun in hand.
CLAUDE.md's "Prop hunt" and "Tower gates" paragraphs say what was done. Every pack was built again (the new outline
shader, signs and light strings are shared inputs; the island baked the warehouse's new light strings).

### Checked alone in the game

- Prop hunt: the switches pressed with the game's use, square on and from a step aside (the first build's boxes took the
  ray without their scale and a look aside pressed the next switch: fixed, `PropHunt.RayBox`); the clock counting down the
  seek time (`shots\wh2-clock-seek.png`); a wrong guess taking 30 s; nine misses running a 5-minute clock out ("the hiders
  win: the time ran out"); the tries' rule (a miss took a try, the booth's lamps: `shots\wh2-tries.png`); "costs nothing";
  a dummy hider outlined after `OutlineAfter` (15 s for the test) and seen through the racks (`shots\wh2-outline-*.png`),
  then tagged from the first tier's aisle (the seeker won).
- The warehouse: 1,289 things, none that no ray reaches; 895k vertices; 164 fps inside at Very High looking at the
  modules. Walked with the game's input in 0.5 m steps (`Z:\Temp\claude\BigWalkMods\ph\climb.py`): the west tower floor
  to roof, the terraces floor to the third step, the east roof over its bridge to L2 (round a cluster of goods first; the
  cluster was then moved off the bridge's line), L1 into the west module and out to the side block. Never stuck.
- Characters indoors: from the player's own camera the hands glowed white-yellow under the aisles' tubes; with the
  warehouse lamps' real lights at 0 they were dark, at 0.25 as outdoors (`shots\wh-hands-room-*.png`): `RoomLights.Baked`
  0.25. Cutting the sky's ambient indoors and taking players off the light probes changed little and the second was
  taken out.
- Gates with nothing unlocked: skis, boards, a jetpack and a hookshot in their places (`shots\gate-*.png`); skis picked up
  with the game's use ("carrying skis"); the plaza's pad to the pizzeria; the six mantrips at six stations
  (`shots\mantrip-parked.png`).
- A dinosaur: crept up crouched (the test PC muted with the game's own button: its microphone heard the room) and got on
  with a light gun in hand; the first build also fired the gun from the saddle, the second says "the press that got its
  holder onto dinosaur 0: not a shot".
- With the release's packs: the round's line read back by OrdersCheck in every session with rounds (none "cannot be read
  by a joiner", lines with an outlined hider among them); this PC's own player hiding as a drum (`TestHider`) outlined after
  `OutlineAfter` and cleared by a 12 m walk with the game's input ("moved on: no longer outlined",
  `shots\wh2-hider-outlined.png`); the rules board read with use (31 boards, "PropHunt: rules shown",
  `shots\wh2-rules-board.png`); the hands in the warehouse at noon and midnight (`shots\wh-hands-final-*.png`); the
  dressing check taken from its cache after the island's rebuild.

### The release

- `bwm.ps1 package`: 283 files, zip 356 MB, clean tree; its 39 packs, both plugins and the island's data files are the
  tested profile's (53 of 53 by hash). Its own Install.ps1 updated this PC's 2026.12.12-f4e4175 in place, `CpuAffinity`
  kept; the menu came 10.6 s after a Steam start.

### Not checked

- Anything with a second player: a friend's switches, the outline and the clock on their PC, a joiner mid-round.
- A locked jetpack in the hand (its present's walls kept the reach off it); the hookshot's refusal at a calm dinosaur.
- The warehouse at night; the pizzeria with `RoomLights.Baked` (its lamps are not "baked": unchanged).

## 2026-12-12 (night): release 2026.12.12-f4e4175, the glowing circles, the mark key's flight recorder

The user's "circles of light" were NaN pixels from the shed lids' sides (CLAUDE.md, "Glowing circles were NaN pixels
from the shed lids"); F8 now keeps the screen 10 s before and 5 s after (`winterwalk\DiagFlight.cs`). Every pack was built
again for the shared shader include's zero-normal guard.

### Checked alone in the game

- The disc: on the walk west along z -937 from x -690 at 15.6 h it showed in 8 of 8 walks before (with the tree snow off,
  our firs hidden or the drifts hidden too), standing still at (-731.0, 14.4, -936.6) yaw -82.8 pitch 2.7, and hiding
  "Shed Lids" alone took it away. After the fix: none in 3 walks along the line and one with the release's own packs.
- The recorder: contact sheets of 60 frames written beside the log, the press framed in red; the probes name the
  particles on the screen (snowfall flakes, the trees' lumps) and the lights; a mark's probes take a frame of about 0.8 s.
- `bwm.ps1 test offline` passes. The zip's 53 packs, plugins and data files are the profile's; its own Install.ps1 kept
  `CpuAffinity`, wrote `FlightRecorder = true`, and the menu came 10.8 s after a Steam start.

### Not checked

- The new build check names other packs' meshes with corners of no normal (the decoy baubles 1,440, the pizzeria's front
  1,108, the cavern's boulders 441, the bell ringers' bells 204 and more): probably corners of zero-area triangles, which
  draw nothing, but not proven; their lit shaders (`BWM/Snowy`, `BWM/Picture`) still normalize without a guard.
- Anything with a second player.

## 2026-12-12 (evening): release 2026.12.12-ce75ed9, the new handling for everyone, lighter frames

Since 2026.12.12-8a663c4: the riding model is everyone's handling (`OldRiding = true` rides as before), the uninstaller
removes the mod's empty folders, the shader check waits for this walk's puzzles, the physics sync only near a moving
vehicle, no periodic scene searches in the tower log, cheaper checks for destroyed gear, every driver's time in
`Diag.AllShares`, failures in SharedIds and Riders logged, a multiplayer audit (`docs\engineering.md`).

### Checked alone in the game

- The handling: `OldRiding = false` added to the dev profile's config at the first start and `SkiDriver.Prototype` true;
  the old `PrototypeRiding = false` still in the file is ignored.
- Winter Walk's own time a frame, settled at the 30 fps cap: 0.9 ms at the ski face and the hamlet; the physics sync
  skipped 1,867 times in a minute with no vehicle near and run 0 times.
- First visits (`bench visits`: The Tree, Summit Shot, the Crystal Cavern, Cast Iron Pizza, teleported to in turn): every
  frame within the 30 fps cap in the benchmark's own windows (which begin 3 s after each arrival), and the debug log's
  heartbeats over the arrivals themselves say a worst frame of 33 to 36 ms. A teleport to the ski face a minute before
  had one of 354 ms, of which Winter Walk's own code took 0.6 ms (the game's, or our content drawn for the first time).
- The 30-minute soak (`bench soak`, standing at the summit at the 30 fps cap, the monster and Mothra not switched off;
  the game ran the code of 520a378, though the bench recorded 0229375 with the tree dirty, the commits being made during
  it): 120 samples of 10 s, every one at 30 fps, the 1 % low never under 29.9, the worst frame 39 ms; the game's private
  memory 11.05 to 11.24 GB from the first minute and 11.14 at the end (7.11 while loading): no growth. No frame over 100 ms
  after the fade; the fade released 9.5 s into the walk, with 19 frames over 50 ms before it.
- Riding with the physics sync's new distance: seated in a moving mantrip and a moving train, the sync ran every frame
  (92 in 3 s), the game's reach found the radio's switch in front of the seat while moving, and holding use sent.
- The gondola's 0.34 ms at the plaza was the walk's set-up: measured again there after 30 minutes, 0.07 at most
  (Winter Walk 1.1 ms in all; the dinosaurs 0.22, the skis 0.17). NightVision's look for goggles once a minute (about
  30 ms of the whole world) shows as 0.07 ms in the heartbeat it falls in: a frame of about 30 ms a minute, left as it is.
- Prebaked collision meshes, tried and left off: the island's pack built in 533 ms instead of 867, for 23 MB more (+14 %),
  and the fade released 9.3 s into the walk against 9.5.
- `bwm.ps1 test offline` after all of it: the build order, save fixtures and report parsing, the ride model's tests and the
  installer's scenarios pass; at the end of the uninstall scenario the fake game folder holds only its original
  `winhttp.dll`, the edited `BepInEx.cfg` and another mod's plugin, none of the mod's folders.

### The release

- Packaged from a clean tree at ce75ed9: its 53 packs, plugins and data files the same as the tested profile's;
  the package step verified the zip against its manifest. The release's own Install.ps1 updated this PC's 8a663c4 in place and kept the `CpuAffinity`
  line; started from Steam the menu came in 8.6 s, and the game folder's config gained `OldRiding = false`.

### Not checked

- Anything with a second player; every row of the multiplayer audit is one PC's check.
- The handling as players feel it on keyboard and controller (it went out as the default on the user's word).

## 2026-12-12: release 2026.12.12-8a663c4, the engineering pass (Codex's plan, finished by Claude)

Since release 2026.12.12-538d39e: Codex's start-up and runtime changes (885e4d0), its riding model (cb4fbfa) and tooling
(1b240a9); Claude's dismount, board-scan and tower fixes (08cc23f, ff2339e), the groomed runs, the edge brake, the
loading screen's snowflake, the shader check under the fade, buildings the monster sets alight, the transactional installer. CLAUDE.md, "The engineering
pass of 2026-12-12", says what each is.

### Checked alone in the game

- Codex's runtime (885e4d0): driver states before and after a pack reload; skis with a jetpack worn (Driven.Available),
  skis taken off; a plane flown; a dinosaur ridden and left; a mantrip's stop button; a teleporter; a rules board read; the
  ski lift ridden up and down and walked off at both decks.
- Dismounts: off a dinosaur on level ground and beside a 50 degree slope, and off a lift chair at both stations, the
  player stands and walks (before: sat down for good once the ignored falls ran out).
- Start-up: the shader check now runs behind the black screen (12:44:30, released 12:44:41 in session-20261212-124410);
  the snowflake draws (`shots\startfade-flake.png`).
- The groomed runs on the 3 m grid (`Z:\Temp\claude\BigWalkMods\groom\runcheck.py`, before.land and after.land): rises
  of up to 6.7 m before, none over 0.5 m after; 13 to 74 m steeper than 45 degrees on a line before, 0 to 5 after; the
  slope across Slalom's and Downhill's rows as it was (Downhill's fourth 16 degrees, from 36). The island's build: the
  mine, the lodge, every site and the seams' counts unchanged (L2 77, from 76).
- Riding on the groomed island (`tools\ride\`; the test skier holds 7 to 9 m/s on Slalom, 8 to 11 on Downhill): Big Air 12 of
  12 (three lanes, skis and board, both handlings, each into its window); Downhill's middle lanes 4 of 4 (every one stalled
  before the grooming), the worst case 2 of 4 (both boards 3 m short of row 6's right lane); Slalom's three deals 11 of 12
  (2 of 12 before; the new handling's board 6.9 m short of row 4's right lane in one deal). One new-handling ski run stood
  for good at the foot of a 0.5 m rise where run 0 joins run 1 until poling was made stronger (5 m/s2 under 4 m/s); then
  it passed. The new handling turns gently for small corrections, which is all the test skier makes.
- Buildings on fire: a cabin set alight by `BuildingFire.TestNearest` (ablaze by 4 s, out by 61 s, charred and bare of
  snow, `shots\bf2-*.png`) and by the monster's own breath at the test player beside hamlet cabin 7 (`shots\bf3-monster.png`).
- The carving sound: -33 dB in the mix carving at 18 to 23 m/s against -37 dB of ambience (HookSound.TestMeter); its
  level not judged by ear.
- The riding model's offline tests, with two new ones for the edge brake (`bwm.ps1 test offline`).
- Start-up (`bench startup -Label claude-final`): the fade released 9.5 s into the walk, no frame over 100 ms in the minute
  after it (Codex's last run had one, the shader check, now behind the fade); 18 frames over 50 ms in the first 20 s, all
  behind the black screen. Views (`bench views`): 153.3 fps on average, the lowest w1 at 106.8, every point within 5 % of
  Codex's run on a second pass (the first flagged w1 and w4 at -6.6 and -5.8 %).
- The release's installer over this PC's 2026.12.12-538d39e (Gate 2): 283 files as the manifest says, the player's
  `BepInEx.cfg` and the `CpuAffinity` line kept, the menu 9.6 s after a Steam start with 41 packs; its uninstaller on a copy of
  the folder restored the three files from before the first install and kept settings and caches.
- The zip's 53 packs and plugin files are byte for byte the tested profile's.
- After the grooming: the mine's bore audit with every dressing cell on (`MineDriver.TestAudit`: 1150 spans, 24150 rays,
  nothing in the bore); the clip check (`bwm.ps1 clipcheck`: 79 things the ground shows through, 106 wholly buried parts; the
  deepest are the ones already accepted: the ski lift's top-station base in its 37 degree slope, the gondola's feet, the
  summit airstrip's stilts, the pizzeria's bastion).

### Not checked

- Anything with a second player: another PC's view of a rider or of a building on fire, a joiner's start-up, the host's
  unlock mask on a joiner.
- The new handling with a person's hands, on keyboard or controller, and the A/B choice between the two handlings.
- The 30-minute soak (`bench soak`) and memory over a long walk (12 GB private after a pack reload was seen once).
- Prebaked collision meshes (the plan's "evaluate"): not tried; the SDK's build frame is behind the black screen.

### Known problems

- The uninstaller in this release leaves empty folders behind (the plugin folders, `dotnet`, the backup folder); the old one
  removed them. Fixed after the release (in the next): it removes the mod's own folders once empty.

- Downhill's lamps are seen late from up the run at rows 2, 3 and 6 (14, 6 and 14 m: "too late to steer for" in the
  build's log): the rows' windows do not consider sight. Rows 2, 3, 4 and 6 were short before the grooming too.
- The frames over 50 ms in a walk's first 20 s did not halve (16 and 16): nearly all are behind the black screen (the SDK's
  3.7 s build frame, the game's own spawning, the drivers' set-up turns).
- On this PC the game died loading once with "System out of memory" at 41 of 52 GB of Windows' commit charge (other
  programs and a 5.2 GB kernel pool); not the mod's own growth.
