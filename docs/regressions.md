# Regression ledger

What each release candidate was checked on, what was not, and the problems known when it shipped. Newest first. One
entry a release; evidence by path (logs, csvs, shots) so a later session can look again. "Alone" means the one test
player on the "BWM Test" save with the dev profile; anything with two players waits for the friends' walk.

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
