# Big Walk Mods

Custom puzzles for the game Big Walk (House House; Unity 6000.3.17f1, IL2CPP), written as code and built
headless. Claude authors the puzzles; the user directs and playtests with friends. Puzzles are built on the
community [BigPuzzleSDK](https://github.com/markviews/BigPuzzleSDK) (MIT), pinned at 0.1.7.

The long-term goal is a Christmas edition: see `docs\winter-edition-plan.md`.

## Commands

All through `tools\bwm.ps1` (Windows PowerShell):

| Command | Does |
|---|---|
| `build <Puzzle>` | Builds one puzzle, renders previews, runs the SDK's checks, exports the pack. About 25 s. |
| `build <Puzzle> -Resite` | Same, but searches for a new site instead of reusing the remembered one. |
| `build-all` / `list` | All puzzle definitions. |
| `play` | Starts the game with mods if needed and hosts a solo walk on the "BWM Test" save, capped at 30 fps (`BWM_FPS` overrides, 0 = no cap). Unattended, about 80 s. |
| `game <command>` | Asks the running game's companion: `status`, `reload`, `'teleport?puzzle=X'`, `'shot?file=x&cx=..&cy=..&cz=..&tx=..&ty=..&tz=..'`, `'puzzle?name=X&do=start'` (or `stop`, `win`), `'time?hour=12'`, `'look?x=..&y=..&z=..'` (how far the level view is open in 12 directions), `'walk?x=..&z=..&speed=1.5'` (moves the player over the ground in a line), `'get?path=Type.member.member'` / `'set?path=...&value=v'` (read or change any game object's fields live), `'press?action=jump'` / `'press?action=crouch,moveY&ms=1500'` (pretends the game's input, Rewired, has those actions held: the test player jumps, crouches and walks as a player would), `player` (the local player's ground, grip, pose, jump and crouch state, and its colliders' boxes about its origin: standing, the body's capsule is 1.5 m tall, -0.75 to +0.75; crouched 1.15), `render` (quality levels and renderer features; `'render?quality=2'` switches level, `'render?feature=HBAO&on=0'` one feature, `'render?awake=1'` keeps the player from falling asleep so the view holds still), `'use?name=Plaza Fireworks Button'` (clicks that object as the game does, `PlayerDecisions.UseCastableTarget`, whatever the distance; with no name, says what the player's reach sees under the crosshair), `'flare?name=Plaza Fireworks Launcher'` (an SDK firework launcher's states, flare and timer; `&fire=1` fires it), `quit`; `game help` lists all. |
| `companion` | Rebuilds the companion and Winter Walk plugins (the game must be closed). |
| `launch` | Starts the game with mods without hosting. A normal Steam launch stays vanilla. `play` and `launch` tell Doorstop on the command line to load the dev profile, so they work even while a players' install sits in the game folder (a plain Steam start then runs the install). |
| `log` | The puzzle-related lines of the last game run. |
| `logs [n] [-Full]` | Winter Walk's debug log of the latest session (n = 2 the one before): the header, what became of the session before, warnings, snapshots, marks, slow frames, the last heartbeat. |
| `release [<version>] [-Notes <file>]` | That zip (default the newest) as a release on the GitHub repo, tagged `v<version>` at its commit: the user's own versioning. They copy it to Google Drive themselves. |
| `package [<version>] [-Restaurant LaCarreta\|CastIronPizza]` | (Without the flag: the default zip, both restaurants on the summit, which `release` ships; with it one alone, version ending `-lc` or `-cip`, which `release` refuses.) The players' download: `Z:\Temp\claude\BigWalkMods\dist\BigChristmasWalk-<date>-<commit>.zip` (about 340 MB since the scatter left the island's pack) with `Install.cmd` / `Uninstall.cmd` and the players' `README.txt` (sources in `tools\install\`). Build the packs and plugins first. Since 2026-12-12 it runs `tools\pipeline.py release` (every pack and the plugin's data up to date and checked) and stages only what `tools\release.py` lists (`runtime.json` pins BepInEx, .NET and the SDK by hash), writes `manifest.json` (every file's SHA-256, the commit, whether the tree was dirty) and verifies the zip; a version that exists is refused. |
| `doctor` / `validate` / `build-changed [-DryRun]` | (Codex, 2026-12-12; `tools\pipeline.py`) The editor, Python, .NET, paths and disk; scene roots and puzzle ids, sites, packs and the plugin's data files; rebuilds the packs whose inputs changed and those that read the island's outputs, in dependency order (WinterIsle first), `-DryRun` says which and why. |
| `test [offline\|game\|ride]` | `offline`: `tools\checks.py offline`, the riding model's fixed-step tests (`tools\tests\Models.csproj`) and the installer's fixtures (`tools\tests\Installer.ps1`: install, upgrade, downgrade, an interrupted update, uninstall on a fake game folder in `logs\`). `game`: shared-id repair, snow sync, movement, a puzzle's start and stop, a reload, in the running game. `ride`: four runs (each gear, each handling) from -1610, -1460 into `logs\ride-*.csv`. The course tests are `tools\ride\` (below). |
| `bench <startup\|views\|visits\|soak\|vanilla\|menu> -Label x` / `compare -Label x -Baseline y` / `report -Label x` | `tools\bench.py`: labelled measurements in `logs\bench-<label>.json` (startup launches the dev profile and hosts, then reads the debug log's start-up trace: frames over 50 ms in the first 20 s, the fade's release, frames over 100 ms in the minute after it). The game must be closed for startup, menu and vanilla. |
| `verify-package <zip>` | Checks a zip against its own manifest: no file missing or undeclared, every hash, the pinned runtime, the version in all three places. |
| `survey` | Renders `world\heightmap.png` (whole island) and `world\heightmap-zoom.png` (the coast by the opening area). Both include the Winter Isle. |
| (trailer) | `tools\trailer\plan.py` plans a fly-over (`frames.csv`), `capture.py --hide GameOverlay` shoots it from the running game into `shots\trailer\` (resumable), `encode.ps1` makes the MP4s in `Z:\Temp\claude\BigWalkMods\trailer\` (`-Music <wav> -MusicStart 2.4` lays the game's menu theme under it; `menu_theme.py` extracts that from the game). `GameOverlay` is the HUD (the arms reticle) and the sleep fade. `tools\trailer\cut.py list | shoot [shots] | preview <shots> | assemble | sheet <clips>` is the cut trailer (2026-12-10, 75 s, 20 shots, to the menu theme cut on its bars: `EDIT` holds each shot's in-point and length) into `Z:\Temp\claude\BigWalkMods\trailer2\`; it slows the game with the film clock (`DinoDriver.TestClockRate`, which the trains, lifts, mantrips and fight club also follow) so rides and monsters play at real speed at 24 fps. **The third trailer** (2026-12-16; the user: "Cut an updated trailer for the mod, keeping Cast Iron Pizza and Mothra/Godzilla hidden") is `tools\trailer\film.py list \| shoot [shots] [--fresh] [--restore] \| assemble`, into `Z:\Temp\claude\BigWalkMods\trailer3\`: 80 s at 30 fps, 23 shots filmed in real time by the companion's camera (`follow?path=...&track=...` with `grab`, 1080p), so players walk, ski, ride and fly at their own pace. It keeps the monsters away and switches the pizzeria, its terrace and the booths that name it off in the world; the fight club is left out too. It ends on The Tree by night under a red and green display (`display()`, laid out by bearing and height, sent to `Fireworks.TestShow`; its volleys burst on the music's bars) with the title over the snow. `hold()` really picks gear up (a test switch leaves the hands empty). The user had the shot of a player walking through a fir cut ("not a super exciting feature to highlight"). `--fresh` lays a storm's snow first (a fir once brushed has dropped its load). The PC needs about 12 GB of free commit for it. |
| `dump-world` / `part-metrics` | Rewrite `world\world-index.tsv` (every world object) / `world\part-metrics.tsv` (each SDK part's size about its pivot). |

| `shaders [filter]` | Compiles every pass of every shader in `unity\Assets\Shaders` in five keyword sets and lists the errors (two minutes). Run it after any shader change, before a build. |
| `graphics` | Winter Walk's own shaders (bounced light, its ray traced kind, extra frames) into `winterwalk\WinterWalk.graphics` (26 s; the game closed), shipped beside the plugin. It leaves `unity\ProjectSettings\ProjectSettings.asset` changed: `git checkout --` that file after. |

**Build lanes:** several Unity editors can build at once from full copies of the checkout (robocopy the repo, keeping
`unity\Library`, to `Z:\Temp\claude\BigWalkMods\lanes\laneN`), each run with `$env:BWM_LANE = 'N'` (bwm.ps1 then
allows other editors, and gives each lane its own Unity temp folder on Z:); copy each built puzzle's folder, code,
previews and pack back. Unity batch builds mostly use one core, so three lanes barely load this PC.

Build output is only the framework's `[BWM]` lines; the full Unity log is `logs\unity-<command>.log`. Exit
code 0 and a final `[BWM] OK` mean success. Other build flags: `-NoPreview`, `-NoExport`, `-AllowIssues`.

## A second machine: the laptop (2026-12-21)

Much of this file describes the first PC (the `Z:` drive, the faulty CPU core, `CpuAffinity`). Since 2026-12-21 the
user's laptop (`C:\Users\jacob\...\BigWalkMods`; Intel Ultra 9 275HX, RTX 5070 Laptop, 2560x1600) builds and tests too;
the user installed Unity Hub and editor 6000.3.17f1 there ("I can install the unity toolchain"). **Check which machine
this is before trusting a path** (`Test-Path Z:\`). What a fresh checkout needed, in order:
- `bwm.local.ps1` (not committed): `$Unity` (the editor's exe: `C:\Program Files\Unity\Hub\Editor\6000.3.17f1\Editor\
  Unity.exe`), `$env:BWM_SCRATCH` (scratch files: Unity's temp folder, the players' zips, build lanes; `C:\BwmScratch`
  there, the stand-in for `Z:\Temp\claude\BigWalkMods`), `$env:BWM_GAME_WITH_UNITY = '1'` (no faulty core: the game may
  run while a build lane's editor is busy). `bwm.ps1` finds the game through Steam's library list (`BWM_GAME_DATA`,
  which `World.GameData` reads). Test tools under `tools\record`, `tools\trailer` and others still name `Z:\Temp\...`.
- `.venv` made with **Python 3.10 to 3.13** (`py -3.10 -m venv .venv`, `pip install -r tools\requirements.txt`): the
  pinned numpy and scipy have no builds for 3.14. `bwm.ps1` puts it first on the path.
- The dev `profile\` (ignored) copied from a players' install in the game folder: `BepInEx\core`, `interop`,
  `unity-libs`, `cache`, `patchers`, `plugins\markviews-BigPuzzleSDK`, `config\BepInEx.cfg`, and `dotnet\`; then
  `bwm.ps1 companion`. No intro-skipping helper there, so each start stops at the game's welcome and microphone check:
  the companion's `host` presses its Continue (`play` waits for `title|micCheck`).
- **Unity's first open of a fresh checkout deletes the `.meta` files of the generated textures** (Snow, Trees, Stone,
  Pizzeria, Carreta, Warehouse: their PNGs are not committed, so the metas are orphans), and the first build then
  imports the new PNGs with default settings (normal maps as colour, wrong sizes). After `bwm.ps1 setup` and before any
  build: let one build's scripts paint the PNGs, stop it, `git checkout -- unity/Assets/Textures`, build again. (Seen
  as 25 metas deleted, then "modified", in `git status`.)
- `world\catalog.tsv` (ignored; the island's build needs it: "world\catalog.tsv is missing") comes from the running
  game: `bwm.ps1 play` with no packs yet, then `bwm.ps1 game catalog`.
- Then `build-all` (23 minutes there for all 46 packs, in a lane). The island's ground, `.land`, `.tops`, `.openings`, the
  mine and the railway came out the same as the first PC's; `git status` showed dozens of generated files "modified"
  that were line endings only (`git add` settles it).
- The "BWM Test" save was there already (Steam's cloud).

## Layout

- `unity\` — Unity project. `Assets\Editor\Bwm\` is the framework, `Assets\Editor\Puzzles\` holds one
  `PuzzleDef` class per puzzle, `Assets\Puzzles\<Name>\` holds what a build generates for it (scene,
  `site.json`, materials), `Assets\BigPuzzleSDK\` is the imported SDK (do not edit).
- `companion\` — the test companion, a BepInEx plugin serving http://127.0.0.1:17361 inside the game.
  Dev profile only; it must never ship with a puzzle.
- `winterwalk\` — Winter Walk, the edition's own BepInEx plugin, which every player needs. It gives the island
  its sky and light: near the island's box (kept in step with `WinterIslePuzzle.cs` by hand) it blends the
  game's sky system (Enviro) towards winter for that player, and back on the mainland. It also dresses the island
  with the game's rocks and plants (`Dresser.cs`) and keeps the tracks players leave in the snow (`SnowTrails.cs`).
  The dressing (84,500 copies since the lowland's trees were thinned on 2026-11-24: 35,000 of our trees, 23,600 game
  rocks, 25,900 game plants and logs; it was 91,000 with 40,900 trees) is drawn by
  distance: 64 m cells in three tiers, tier 0 within `NearFar` 600 m (big rocks, one tree in ten), tier 1 within
  `NearMid` 500 m, tier 2 within `NearAll` 200 m (live statics on `Dresser`). With all of it on, the island ran
  about 20 % slower than the base game, and our firs' near meshes were most of that. Each kind (per snow line) is
  made once as a cleaned prototype under the holder's switched-off "Prototypes" and every place is a plain copy of
  it; the cell groups are made switched off and switched on in steps of `WakeMs` (60 ms) once all are made. The
  drivers' first look for their puzzle goes through `Setup.Turn()` (Plugin.cs): one driver's set-up a frame.
- `profile\` — the mod profile: BepInEx 6.0.788 (IL2CPP), the SDK mod, the companion and dev helpers
  (UnityExplorer hidden at startup, NoClip, SkipIntro). Builds export to `profile\BepInEx\plugins\BigPuzzleSDK\`.
- `previews\<Name>-*.png` — editor renders of the last build. `shots\*.png` — screenshots from the real game.
- `world\` — the world index and part metrics.
- `vendor\` — the SDK's `.unitypackage`, and `BigPuzzleSDK-src\` (its source: `Mod\` is the in-game code,
  `Unity\BigPuzzleSDK\Internal\` the editor stubs and checks, `docs\components.txt` the component reference).
- `docs\` — plans. `docs\puzzle-variety\` is the review of all the puzzles and the plan for reworking them (see
  "What kind of puzzle" below).

## Writing a puzzle

Add a class in `unity\Assets\Editor\Puzzles\`. `GlassBoothPuzzle.cs` is the model for a real puzzle (pad,
walls, soundproofing, wall-mounted parts, wiring); `TutorialPuzzle.cs` is the minimal smoke test.

- **No prompts or helper text in the world** (the user, 2026-12-07, of the crossbow rack's "PICK ONE UP - AIM AND
  PRESS USE": "there is no need for [it]. This isn't in the style of the game"). A painted board names its thing and
  no more: "CROSSBOWS", "DINO FIGHT CLUB", "RED HORN", a teleporter's destination. Never how to use something, which
  button to press or where to stand. That day every sign in `tools\sign_art.py` lost its instruction line, and the
  how-to-play boards over the start switches became name plates (the puzzle's name and "players: n"; Claude's reading
  of the rule). **The rules are there for whoever asks** (the user, later that day: "have the players be able to walk
  up to the puzzle signs and use the action button to read the rules/hints if they desire, otherwise keep them
  simplified"): `howto_art.py` also paints each board with its lines into `Textures\HowToRules\`, `IsleKit.HowTo`
  hangs it as "How To Rules", switched off, on the same quad as "How To Board", and `winterwalk\BoardReader.cs` swaps
  the two on this PC only when its player presses use looking at the board from within `Reach` 4.5 m (the camera's ray
  against the plate's box; the board has no collider); use again, walking `Away` 8 m or `ReadSeconds` 90 turns it back.
  Nothing is sent. **The posts stand only if the host wants them, and are off by default** (2026-12-17: "in the settings menu for the host, allow for the toggling of the hint posts for
  the puzzles. They should be off by default"): see "The mod's row in the game's settings". `BoardReader.TestRead` turns the nearest board, `State`, `Last`. Tested alone at Footprints with
  the game's own use button (`shots\board-2.png`). So change a puzzle's rules, change its lines in `howto.json`.
- **What kind of puzzle (the user, 2026-11-24):** "there aren't enough puzzles that don't rely on timers or
  isolation. Isolation should be seldom; the majority of the puzzles should be completable by 3-4 players and shouldn't
  always isolate them and include some puzzles that 1 or 2 players could complete (like the basketball puzzle in the
  base game)". The redesign of 2026-11-22 had made all 29 the same thing: a player shut in a hut with the answer,
  one-way voice to the others, a clock or a streak that resets (24 hid the cue in a hut, 26 had a timer, every one
  needed three players with fixed jobs). So by default players work together in the open, in sight and earshot of each
  other, with no clock and little to lose on a miss; sealed rooms, one-way lines and timers are the exception. Five
  relays stay as they were (Glass Booth, Radio Silence, Snow Globe, Lookouts, Midnight Finale), about ten puzzles are
  for one or two players (skill, counting, logic), the rest are for three or four together. All 24 others were
  reworked on 2026-11-24 (which five stay, and each design, are Claude's choices for the user to review). The plan for
  each puzzle, and what it is now (`now`), is in `docs\puzzle-variety\puzzles.json`; `python docs\puzzle-variety\build.py`
  writes the review page (`shots\puzzle-variety\puzzle-variety.html`), which is published as the artifact "Winter Isle
  Puzzle Variety". The base game's own puzzles for any number of players are the model: `LandmarksPlayerCountAny` in
  `world\world-index.tsv` (BasketballChallenge, EggHunt, PerspectiveCounting, MemoryBombs, CannonBallCarry, Fielding,
  KickUpPits and more).
- **Scripts for puzzles with no clock** (`unity\Assets\PuzzleScripts\`; each finds its parts by name under the
  puzzle's root, and only the host decides):
  - **`Tally`**: targets that each count once, in any order (a basket hit, a window flown through). Wire each target's
    event to `Hit(k)` (k from 1, as the event's int argument) and the root's `onPuzzleStop` to `Clear()`; the lamp named
    `<lampPrefix>k` lights, every bar named `<barPrefix>...` goes up, all marked wins. `BigAirPuzzle.cs`,
    `SummitShotPuzzle.cs` (through `FairThrow`: a hit counts only if the ball was let go in the pen). For things that lie in a place wire
    the sensor's `onReleased` to `Unhit(k)` too, and `onPuzzleStart` to `Begin()`, so what already lies there when
    the puzzle starts counts (a sensor does not fire again for a thing that never left). Never `Begin()` where
    targets only have `Hit`.
  - **`Seek`**: one spot of a set is lit; stand on it for `dwell` seconds and it counts and another lights; `rounds`
    found win. Spots are the Presence Sensors named `<sensorPrefix><tag>`, each with the lamp `<lampPrefix><tag>`. Wire
    `onPuzzleStart` to `Begin()` and `onPuzzleStop` to `End()`. It exists because the SDK's Press In Order cannot do
    this: untimed, it fails on the first other sensor a walker crosses; timed, it needs a phase clock.
    `ThinIcePuzzle.cs`, `FootprintsPuzzle.cs`.
  - **`ItemReturn`**: lays an item that has come to rest in a catching box back at a home spot (Snowball Range's
    baskets). **The game pins a prop that stops moving**, so no sloped floor empties a basket: on 15 and on 48 degrees
    the snowballs stayed where they landed. It reads the item's place and moves it through the SDK mod's own
    `PuzzleItem` (`prop`, `SendTo`) by reflection; an SDK update can rename them, and the log then says so. Also
    what brings back a thing thrown where nobody can fetch it: Summit Shot's gallery, the top of Snowman's wall,
    Sleigh Run's roofs, Snow Bridge's far bank.
  - **`LightsOut`**: a ring of lamps `<lampPrefix>k`; a button's `onPressed` to `Press(k)` flips lamp k and both its
    neighbours; all lit wins. `count` must not be a multiple of 3 (then some deals cannot be solved). `Begin()` on
    start deals, `End()` on stop. `FairyLightsPuzzle.cs`.
  - **`Echo`**: a memory game. The lamps `<lampPrefix>k` play a sequence, the players step on the sensors
    `<sensorPrefix>k` in the same order; a round done adds one (`first` to `last`), a wrong step plays the round
    again. `pairSpot` is a spot that needs `pairNeed` players at once. `BellRingersPuzzle.cs`.
  - **`Guess`**: a deduction on a Peg Board. The script holds a hidden answer (one picture a slot); when every slot
    holds a tile, the first n lamps `<lampPrefix>k` show how many are right, never which; all right wins. The SDK's
    checks fail a Peg Board with no Answer From, so the board has one-flap Displays buried under the pad as its
    answers, which the script ignores. `StockingSortPuzzle.cs`.
  - **`Differ`**: two Displays (`listA`, `listB`) are dealt the same pictures but for `differ` places; a button a
    place (`Press(k)`) marks it (lamp `<markPrefix>k`), and the named Validator is right when the marks are the
    places that differ. No Peg Tiles: the SDK's log then warns "0 tile(s) for 10 display flap(s)", which is expected.
    `SantasListPuzzle.cs`.
  - **`CountDeal`**: lights `least` to `most` of the lamps whose names start with `lampPrefix` and sets that number
    on a Count Validator. Its `onIncorrect` goes to `Redeal()`, which deals again 3 s later: the Count Validator
    counts up to the right number as it checks, and a new answer blanks its screen at once, so a deal in the same
    frame hid the cross. `ReindeerCountPuzzle.cs`.
  - **`HeldOpen`**: a Door (mode Control With Functions Only) that stands open while a player is on any of its
    plates (`plates`: sensor names separated by `;`). The SDK's events cannot do "this plate or that".
    `WhiteoutMazePuzzle.cs`.
- **Reworking a puzzle with a helper:** a sub-agent edits a copy in `Z:\Temp\claude\BigWalkMods\rework\` (its rules:
  `README.md` there), never the repo, and compiles it alone with csc; Claude copies it in, builds and tests. Read its
  header before trusting the design: Bell Ringers came back as two rooms with a wall between (the wall came out),
  Sleigh Run with plain doorways a present could be walked out of (turnstiles went in).
- **What the SDK's parts turned out to be** (found in the game, 2026-11-24):
  - **Lamps:** a pendant (Light 2) shows only its shade from across a site, lit or not: for a lamp whose state must
    be read, use the disc (Light 6) on a dark board, facing the players. The small round Light 8 reads only from a
    few metres (a lit one has a white ring).
  - **A five-flap Display's pivot is its flap 1**, a reader's far left; the frame runs 1.4 m to the reader's right
    (0.35 m a flap). A one-flap frame is 0.42 m wide.
  - **A Sign's text does not show in the game** (its TextMeshPro has no material there): paint pips, arrows and
    pictures into a mesh instead (Advent Trail's fingerpost, Santa's List's die-pip plaques).
  - **A Peg Tile's picture is drawn in grey**, our own sheets too: tell tiles apart by shape, pattern and light or
    dark, never by hue (Stocking Sort's red and green papers look the same).
  - **A Validator thinks for 5 s** before its tick or cross; its `TurnOn()` cancels a check that is running.
  - **Presence Sensors fire whether the puzzle is running or not, and `PuzzleSDK.Win()` does not ask.**
    Sleigh Run and Whiteout Maze are won by what the players do, switch or no switch; their Start Switch only
    lights lamps.
  - **Gate No items** (the turnstile: players pass, things do not) is 2.12 m wide, 2.3 m high and 1.41 m deep, its
    pivot 5 cm off its middle: a doorway for it is 2.16 x 2.32 m. A player who enters it drops what they hold where
    they stood (tried at Sleigh Run: a present picked up with `press?action=use`, then `use?name=Workshop Gate`).
  - **Snow things players carry** (snowballs, snow blocks) are drawn by the ground's own shader, `BWM/Snow`, which
    reads a vertex's colour as the state of the ground: a mesh with no colours is white, which it takes for bare,
    sandy ground with rock on every steep face (the snowballs were dark boulders with white caps). Wrap the mesh in
    `Kit.AsLooseSnow(...)`, or build it in `Kit.LooseSnow`, the colour of fresh snow lying in a hollow, **and set the material's `_Loose` to 1** (2026-12-17): until then the
    shader read the thaw of the ground where the thing lay, and every snowball and block on a thawed coast turned to rock again.
- **Downhill counts skiers in pairs** (`Pack` and `CatchPack` in `DownhillPuzzle.cs`), so the one test player lights
  nothing: the companion's `parts?puzzle=Downhill&need=1` makes every sensor of the running game want one (until the next
  pack reload) and lists the lit lamps and the bars, which is how `tools\ride\gates.py Downhill <gear>` rides it. Its start
  pad is 17 m off run 1's edge, and gear comes off 6 s after its wearer leaves a piste (`SkiDriver`), so the island
  stands a pair of racks on the run's edge by the pad (rack 6); the lift-top pair is 67 m away.
- **The companion's `use?name=` takes the first object of that name in the whole world**, and several puzzles have a
  "Check Button": stand in front of the one meant (`teleport?...&yaw=`, `press?action=stickLookY&value=1&ms=400` to
  look up), ask `use` what the reach sees, then `press?action=use`.
- **Advent Trail's post boxes look for free ground** (the landing, every station of the railway's first line up to four,
  and the lodge for the fifth since release S's line has three) on the stations' flats from `WinterIsle.dressing`, as Island
  Gear's firework posts do: build `WinterIsle` first, then `IslandGear` and `AdventTrail`.
- **A lamp's `color` tints its lens whether it is lit or not.** Slalom's gate lamps in a strong green looked the same
  on and off in daylight (only the glow on the snow told them apart). Keep a lamp whose state must be read near white
  (1, 0.92, 0.75): off it is a dull olive disc, lit a bright white one, readable at 50 m by day. Say whose lamp it is
  with a painted board or banner beside it.
- **The gourd's corner stands on the puzzle's own site** (the level, cleared ground where the island's path arrives),
  not beside a ski run: the island plants a wall of firs along every run's edge, and Big Air's vice at its gantry's
  foot stood inside it.
- **How far players throw is not measured.** The companion's `press` picks an item up (`use`, looking at it within
  2 m: `stickLookY` -1 for a second looks 40 degrees down) but nothing it presses lets go of it again (`drop`, a held
  `use`, the wave buttons), so no test throw has been made. Known: the hand holds an item 1.24 m up, a jump lifts
  1.03 m (`jumpForce` 4.5), a throw winds up for at most a second (`PlayerTunings.maxWindUpDuration`), and the base
  game's own basketball hoop (`BasketballChallenge`) has its ring 3.1 m up and its funnel's mouth about 4.6 m.
  Snowball Range's baskets (rims 3.0 to 3.6 m, players standing where they like) are set from that. Ask the user how a
  throwing puzzle plays before building another on it.
- Coordinates are local metres from the puzzle's centre, `+z` forward. `height` is measured from the terrain
  under that point; pass `onGround: false` to measure from the root's level instead. For anything with walls,
  build one level pad (`b.Box`, sunk about 1.5 m) and place everything `onGround: false` on it.
- Call `b.ClearGround(sizeX, sizeZ)` for the whole working area. The island is covered in trees, shrubs and
  loose boulders that neither the SDK map nor the previews show.
- Parts face their local `+z`, and most are wall-mounted with the pivot at their centre: give them a height
  (boards about 1.3 m, displays about 1.6 to 2.3 m) and a wall behind them. `yaw` turns the facing: 90 faces
  `+x`, -90 faces `-x`, 180 faces `-z`. Sizes are in `world\part-metrics.tsv`.
- `Part(name, ...)` takes an SDK prefab's file name. `Set` / `Add` / `On` take the SDK component's type name
  and its serialized field name; enums are set by index. Field names and enum orders are in
  `vendor\BigPuzzleSDK-src\Unity\BigPuzzleSDK\Internal\Puzzle*.cs`.
- `b.MeshPiece(name, mesh, colour)` adds geometry built in code (land, ramps), with a collider. Override
  `PuzzleType => 2` for packs that are scenery or land, not a puzzle. Sea level is height 0; with `FixedSite`
  offshore the root sits on the sea floor, so subtract the root's position from world coordinates.
- **The Winter Isle** (`WinterIslePuzzle.cs`) is the island the winter edition is built on. Its build writes
  `unity\Land\WinterIsle.land`, a height grid the framework reads as ground, so puzzles can be sited on it and
  snap to it. Rebuild every island puzzle after changing the island's shape. To put a puzzle on the island,
  give it a `FixedSite` on the lowland, 70 m or more from the others (the island now marks its woods, rocks and
  paths as taken, so the site search finds nothing there, or a spot on the sea floor); the island's build levels
  and clears it, so build the puzzle, then `WinterIsle`, then the puzzle again. **Every island build ends by naming the
  puzzles whose ground has moved** ("build these again, their ground has moved: ..."; `CheckSiteHeights`, from each
  site.json's `y`, the root's height as last built, and `fixedHeight`): the island levels a site to the ground's height
  there at the time, so any change to its shape can move a site, and from 2026-12-09 to 2026-12-11 five puzzles were
  released under the snow (Big Air 7 m, Stocking Sort 4.5, Downhill and Light the Tree 3, Santa's List 1.5). The editor previews do not show
  the island (puzzles there look as if they float over the sea); use game screenshots.
- **Island puzzles share `IsleKit.cs`:** the colours, `StartCorner` (start switch, live lamp, gourd vice, pillow,
  confetti), `BoardOnPosts`, `Lobby` (a Hider group), `Sensor` (a sized presence sensor), `BlindfoldHook` and
  `BlindGate`. `Sdk.SetFlags` sets a flags enum (a hook's `acceptedVanilla`), `Sdk.AddInts` an int list (a peg
  board's `answerFromFlap`, needed when its answers are Sound Peg Answers). Part sizes that caught me out: a Peg
  Board's pivot is at one end (it runs 2 m to its left), the Door is 1.24 m wide, a turnstile 2.12 m.
- The island's terrain is low shelves in the east and middle, a mountain of 580 m in the south-west with two lower
  peaks, a ravine and a frozen lake (`Peaks`, `Lake` and the ravine constants in `WinterIslePuzzle.cs`). Its
  build levels every island puzzle's site, so a puzzle can be sited on a slope, and prints how much level
  ground is left. **Since release S (2026-11-29) it is half its old size:** 1.78 km2 above the sea (it was 3.54; the
  base game's island is 1.67), the box -2250..-360 by -2052..-501, the peak at -1800, -1490 (`Peak`; -1800, -1580 in
  release S itself, see "The summit" below), `SteepRadius` 460, `SkiRadius` 975.4 at `SkiBearing` 0.2323 (1000 at 0.32
  in release S). The lowland is a crescent round the mountain's north and east, which carries nearly every puzzle;
  the plaza, the lake and the creek from the lake to the south sea lie under 2.6 m, so the east lowland (plaza,
  airfield, landing) joins the rest only by the neck between the lake and the north shore (the mine cannot pass under
  them: see the mine).
- **The coast is closed** (island steps 3d and again after the mine's snow banks, `CloseCoast`): beyond the submerged
  rim there is no ground at all, so wherever levelling, benching or heaping leaves the ground's edge standing above
  -6.5 m, more ground is grown out from it, each ring 58 degrees lower, down to -14 m. Before 2026-11-24 the mine's
  snow banks at two cliff-top stations hung over the sea as rows of sheer strips with the water showing between
  (players: "some map edges look unfinished").
- **The island's ground** is a 3 m height grid (`height[]`, which paths, sites and the dressing work on) drawn as a
  mesh twice as fine: `HeightAt` is a smooth curve through the grid with crags on steep ground, and the mesh and
  its collider follow it exactly. Use `HeightAt` for anything placed on the ground. On top of it the build lays
  drifts as merged meshes by district, the scatter (tussocks, sticks, stones: section 7b), ice floes in the bays, and
  the dressing's game rocks and plants. The scatter is 23 small models in the pack ("Scatter Models", switched off)
  and 385,000 places in `WinterIsle.scatter` beside the Winter Walk plugin; `winterwalk\Scatter.cs` draws the ones
  near the camera instanced (`Graphics.DrawMeshInstanced`; grass within `Scatter.GrassNear` 70 m, sticks and stones
  within `LitterNear` 50 m, shrinking away over the last 14 m; `Scatter.Off` for tests). A material drawn that way
  needs `enableInstancing` set in the build, or the shader's instanced variants are left out of the pack. As merged
  meshes the scatter was 49 million vertices: 4.4 GB of the game's memory and 2 GB of video memory.
- **Meshes that are only drawn are not readable:** the island's build ends by clearing "readable" on every mesh of
  its own that no collider or particle system uses, so the game keeps them on the graphics card alone (a readable
  mesh is also kept in main memory). Other packs' meshes are left readable. Players' eyes are only 60 cm above the ground, so what lies on the snow
  matters more than the view from above suggests. The coast's line is `CoastFull` (points and inlets), sand lies
  only in bays, and dense woods are planted across the trails (`Land.Woods`).
- **How good is it?** `tools\review\README.md`: matched screenshots of both islands judged by a fresh agent. The
  user's goal is every one of its six scores "adequately close" to the base island's.
- **Sky:** the game copies some sky settings from its quality levels every frame (the flat cloud switch is
  one), so a value that will not stay set has to be changed in `Quality.Settings` instead. A screenshot's
  temporary camera does not move the sky: Winter Walk goes by the player's own camera, so `teleport` first.
- The island grows pine groves and boulders and treads paths from the causeway to the plaza and from the
  plaza to every puzzle on it, all clear of the puzzle sites, and marks that ground as taken so the site
  search keeps new puzzles off it. So after adding or moving a puzzle, rebuild `WinterIsle` too: that is what
  clears its trees and lays its path. `TheTreePuzzle.cs` is the gourd tower in the plaza
  (`WinterIslePuzzle.Plaza`), one plinth per puzzle.
- **The lowlands' trees are thinner by two thirds** (the user, 2026-11-24: "decrease the overall tree density in the
  lowlands by 33% to accommodate walking around"; 2026-11-28: "lowering the tree density further in the lowland", half
  of what was left): `WinterIsleDressing.Thinned` (`Thinning` 2/3) leaves out two trees in three on ground below 45 m
  (fading out by 65 m, where the trees have a gap of their own below the mountain's forest): our firs, spruces, pines and
  birches, the saplings under them, the stands across the trails, the game's dead trees, and since 2026-11-29 its fallen
  logs and stumps (with the trees gone they were what fenced a walker in); not bushes or rocks, and not the wall of firs
  right along a ski run. Which go is decided by each place's own number (the test is monotone: whatever went at a third
  is still gone), and the build's run of random numbers goes on as if the tree stood, so nothing else on the island
  moved. **The "ski forest" is most of the lowland's woods:** `Land.Forest` (`SkiForest`) has no outer edge, so east of
  the mountain it plants everything above 16 m, twice over. The same 100 m straight through the wood at -900, -1512 to
  -1612 (`tools\perf\walk.ps1`, walking): 116 s and stuck five times with every tree, 91 s and three at a third (2026-11-24),
  82 s and twice on 2026-11-29 before the second thinning, then 114 s and seven times with two thirds gone but the logs
  left: stuck at the same seven logs on two walks. Rebuild Island Gear and Advent Trail after the island (they read the
  dressing).
- **The mine** (`WinterIsleMine.cs`, built by the island's pack): one single-track loop (2.9 m wide, 2.95 m to the
  crown: room for a rider standing on a mantrip's deck) that surfaces at six stations, plus one big hall under the lower
  ski face (`Hub` -1200, -1310) and a halt where the Crystal Cavern's way down meets it. **No ride from one stop to the
  next takes over 30 s** (the user, 2026-11-28): `LegTimes` works out each leg as MineDriver runs it (20 m/s, easing to
  1.4 m/s over the last and first 34 m: 416 m of track at most) and fails the build otherwise, prints every leg, and
  sets `Trips` to run about 45 s apart (`TripGap`). On 2026-11-29: 8 stops, 2,370 m, a round of 264 s with the waits
  (7 s at stations, 15 at the hall and the cavern's halt), legs 18.6 to 28.5 s, 6 mantrips (the old island's: 15 stops,
  10,982 m, 792 s, legs up to 77 s, 12 mantrips).
  The stations are the island's wishes (`wanted` in step 3; `PlaceStations` takes each to the nearest good ground within
  60 m, at least `Apart` 120 m from the others, and adds none of its own: given a count it filled a dropped one with a
  station on the far west coast); the line runs through each from the station before to the one after, unless the
  island gives it a facing (`StationFacing`: the plaza's faces south, or its leg out ran into the lake and round 1 km of
  the island). `FindRoute`'s `via` is a place the line must pass along a given way, straight for 30 m each side (the
  cavern's: `MineTarget`, square to the way from the chamber), and is not a station. The mine cannot pass under ground
  below 2.6 m, nor under the creek where its bed is under 18 m (`MineShut`: at first it crossed the creek's valley in a
  shed on a 13 m bank, then, allowed from 12 m, 13 m under a 13 m bed with the creek's ice in its bore, held up by the grade
  from the plaza's high station), nor under the cavern's corkscrew; it may pass under the chamber (35 m and more below its floor).
  `tools\mine\legplot.py` draws the line as the last build routed it (`logs\mine-route.txt`, written even when the leg
  rule fails the build) with its stops. Until release S the tunnels were 1.75 m high (seated riders only; Riders sat
  anyone standing in a mantrip as it set off, and the timber caps were 1.37 m over the floor), `Cover` was 3.4 (now 4.6:
  the same rock over the crown) and the seats 0.12 m up (now `Kit.SeatBody`). The stations are placed and the line routed by the
  build (`PlaceStations`, `FindRoute`); where the ground is too thin the tunnel runs in a stone shed and the
  island's ground is heaped over its roof (`ShedRoofs`; never into a station's open track: until 2026-11-24 the banks
  met over every station and buried it 2 m deep). Stations go only where their level ground lasts (`StationAllowed`:
  the sea further off than the flat plus a 58 degree fall from its level, no mountainside), since two used to stand on
  the brink of 50 m sea cliffs with the track diving 16 m. A leg of the line leaves its station straight on and may not
  come within 28 m of any other station, nor turn back within 34 m of its own (`FindRoute`'s `Leg`: at the station
  by the bridge the line used to reverse in 4 m and the returning tunnel's shed stood on the station's track), and
  always passes under the railway where it crosses it (`MineCeiling`: within 8 m of the rails its floor is held
  Crown + 2.2 m below them; at -699, -977 it used to run through the railway's tunnel 4 m above the rails and its unseen walls
  knocked standing passengers out of the coaches). `tools\mine\minecheck.py` checks a built
  line: each station's open track, the line near its own stations, every crossing of the railway. The build writes the line and the lamps' places beside the
  Winter Walk plugin as `WinterIsle.mineline`, and the mine tower's place to `unity/Land/WinterIsle.mine`, which
  The Tree reads, so build WinterIsle before TheTree. In the game `winterwalk/MineDriver.cs` runs the
  mantrips from the network clock, opens the gates, stops the snowfall underground, and gives the mine the game's
  own tunnel material (`Concrete_Mottle_Vertex`, tinted by our vertex colours) and prop material, with a small
  pool of real lights that follows the camera from lamp to lamp. So the mine's faces must wind the right way
  (`Q` takes the point a face is seen from) and carry texture coordinates in metres; `BWM/Mine` is only the
  fallback. `game 'set?path=WinterWalk.MineDriver.ForceOpen&value=true'` opens it for testing, as
  `GondolaDriver.ForceOpen` does the gondola; `game 'mat?x&y&z&r&name=Text'` lists what the game draws near a
  point (materials, textures, lights), which is how the game's tunnels were matched.
- **The cavern's halt and the stop button** (release S; the user, 2026-11-29: "the part of the mine around the cavern
  entrance should be much larger, and players should be able to get out ... allow players to stop the mantrip so that
  they can get out of it"). At the junction the tunnel opens into a chamber 28 m along the line (`HaltRings` 7 points
  each way), 13 m across (`HaltSide` 6.5) and 5.2 m high (`HaltHigh`), floor either side of the track, benches, crates,
  lamps; the main tube is left out there (`Open` returns true for every panel and the floor, panel -1, in that stretch)
  and the room is a `Tube` of its own rectangular profile with a wall at each end round the bore. The adit (now 3.2 m wide
  and 2.9 m high: walked upright) leaves the chamber's wall, so the plate is `JunctionReach` (10.45 m) from the line's
  middle and the cavern's corkscrew `ScrewFromLine` 36 m (31 before). Mantrips wait `DwellLong` 15 s at the hall and the
  halt, 7 s at stations (MineDriver and `LegTimes`). **Every mantrip has a stop button** ("Mine Stop k", the game's push
  button on a red post at the front of the well, facing the seats), wired to the island pack's `MineControl.Stop`
  (`unity\Assets\PuzzleScripts\MineControl.cs`, a `SyncedString` as the trains' RailControl): the host holds every
  mantrip at once for `MineDriver.HoldSeconds` 20 s (one alone would be run into by the next), or lets them go if they
  are held, and publishes "offset pausedSince"; every PC runs the mantrips by the network clock less the offset.
  `MineDriver.TestStop` k presses it from the host, `HoldState` says what it is doing; the debug log's states line shows
  "held". MineDriver counts the chamber as underground (within 7 m of its middle stretch). **The hall's dome is solid**
  (all its bands have colliders; until release S only the lowest 4.4 m, and Winter Walk's Unstuck, finding no roof of ours
  overhead, lifted anyone standing in the hall onto the ski face 117 m above), and its wall's lowest two bands are left
  out where a tunnel comes in (the second, 2.2 to 4.4 m, stood in a standing rider's face; the bulkhead round the tunnel
  there now reaches 4.6 m). Tested alone on 2026-11-29: the stop button with the game's own click (`use?name=Mine Stop 1`:
  every mantrip still for 20 s, off again on a second press), a rider standing on the front deck through a whole leg at
  20 m/s and free to walk at the stop (`tools\record\ridestand.py`), the halt chamber's floor and a walk from it through
  the adit into the cave (`tools\record\minestop.py`).
- **Nothing stands in the mine's bore** (the user, 2026-11-28: "another instance of the mine being blocked by geometry.
  Clear out all instances of this"). **The check is `MineDriver.TestAudit`**, not a look at a video: with every
  dressing cell switched on (`Dresser.NearAll`, `NearMid`, `NearFar` = 99999; wait 40 s), `set?path=WinterWalk.MineDriver.TestAudit&value=true`
  casts rays through the room a mantrip and its riders need, the whole round (`SweepBore`: point to point at five
  heights up to 2.15 m over the rails, a standing rider's head, in the middle and 0.9 m either side, and across the bore
  at three; until release S three heights to 1.3 m, a seated rider's), and `get?path=WinterWalk.MineDriver.Audit`
  must say "nothing solid stands in the bore". Three recorded laps were looked over at every tenth or fifteenth frame
  and a timber post standing in the bore was in all three, in three frames of 2,900. What has no collider (grass, a
  light's stake) the build leaves out by rule, and a lap is the check for it: `tools\record\ride_full.py <name> [seconds]`
  (770 s; 10 parts in `Z:\Temp\claude\BigWalkMods\videos\` and a csv of frame, time and place), then
  `tools\record\lap_sheets.py <name>` (every 15th frame of the lap, and every second frame round each change between
  daylight and tunnel, which is where things from the surface get in). What had stood in it, each fixed at its source:
  1. **The island's ground in a shed or a tunnel's mouth** (the ground is heaped over a shed's roof, but not near a
     station, and a heap's sides slope): `WinterIsleMine.MarkCuts`, called once the ground is final, leaves the ground's
     cells out wherever it stands within a shed's height across the bore, or is above it at one sample and below it at
     the next (`InCut`, which the ground's mesh, the scatter, the drifts and the lights' stakes ask; 266 rows, 545 cells).
  2. **A pit beside a shed, its side standing in the bore** (-2857, -2339). The drifts against big rocks (`Bank`, called
     by the dressing) wrote `preDrift[k] + bump`: each cell near a big rock went back to its height from before the
     houses' ground was settled and the sheds heaped over. Beside a shed on its bank that dug a hole down to the old
     ground, 22 m deep. It now adds the drift to the ground as it is. (The same bug cut notches in the west cliff's top
     in every earlier build.) **Any step that runs after the heaps must change heights, never restore them.**
  3. **The gates**, shut while the mine is closed, in a running mantrip's face: `MineDriver.GatesForTrips` holds each
     open while a mantrip is within `GateReach` 16 m.
  4. **The line crossing itself** (one tunnel's lining across another's bore at three places): `FindRoute` marks the cells
     each leg has used and a later leg pays to come near them away from its own ends; the build prints "the line comes
     within its own bore at N places" (`SelfCrossings`: 0).
  5. **The posts of the mouths' timber frames.** A gate and its frame ("Mine Portals") stand 4 m inside each mouth and
     were turned as the mouth is: on a curve a post came through the lining. They are now square to the tunnel where
     they stand, the posts 0.4 m clear of the lining. (The frames, with their name boards, stood in the rock where
     nobody saw them, and as the floor behind a mouth climbs, their lintels and hoods came up through the mouths' caps as a
     slab: since 2026-12-11 there are none, and their light strings, "Portal Lights n", hang along each mouth's own lintel.)
  6. **The dressing.** The Dresser's check always runs: it switches off every rock whose box touches a tunnel's wall, every
     copy inside the bore (`MineDriver.InBore`), and at the end, while every copy is still switched on, every copy the
     bore's rays meet (125 in all; `Dresser.removed`, `KeepTunnelRocks`). The first renderer's box alone missed three. **Its result is cached** (2026-12-09): it is the same
     on every PC, so the check writes the copies it took away to `WinterIsle.dresscheck` beside the plugin, keyed by hashes
     of `WinterIsle.dressing`, `.mineline` and `.railline`; with a matching file the dresser switches those copies off as it
     makes them, wakes only the cells drawing by distance wants and skips the check (which held all 26,552 copies on for 5 s
     at a low frame rate). **After an island build** the key no longer matches and the check runs at the next walk and
     writes a new file: copy it from `profile\BepInEx\plugins\WinterWalk\` into `winterwalk\` (the plugin's build ships it)
     and commit it. `[Debug] DressingCheck` runs the full check every walk.
  7. **The scatter, the drifts and the lights' stakes**, laid on ground that is then cut away: none over a cut, none
     within 2.2 m of the line's middle from 2 m under the track to its roof (`WinterIsleMine.InBore`; 127 scatter places).
  Also: the wall round a mouth stands 4 cm inside the tube's end (3 cm before it, the slit between them was a white
  hairline round every opening). **The route keeps to ground that covers it** (the user, 2026-11-28, of the west coast's shed on a 25 m bank: "rework
  that"): `FindRoute`'s legs pay `BankCost` (5) a metre for each cell whose lowest ground (it and its eight neighbours,
  the sea as 0) lies more than 1 m below the floor the grade holds the line at from either end (a station's floor, or
  the hall's, less 0.14 a metre), so near a high station the line keeps to high ground; and the ground ahead of a
  station (80 m out) belongs to the leg leaving it, behind it to the leg coming in (a leg swung round a station's front
  and the next ran through it at the same level; a self-crossing now fails the build). The build lists every shed
  standing on a bank over 4 m ("points of shed; N of them on a bank over 4 m"): on 2026-11-28 the worst was 7 m beside
  the south-east coast's station (-976, -2247; the old line ran there too), three just over 4 m, and the west coast's
  25 m bank is gone (its inlet is natural slope to the beach again). **Cross-cuts** go only to a side with ground at
  least Crown + 4 m over their whole 12 m (one beside a cove came out of the cliff's face, and its inside showed on the
  snow as a black arch). The line is 10,982 m (9,667 before) with 814 m of shed (1,130 before).
- **Every house can be walked into** (the user, 2026-11-28: "all of the houses around the winter isle can be entered
  and they feature cozy christmas decorations and a few pieces of furniture one might expect to find in a cabin").
  `Kit.AddCabin` builds a hollow log cabin (walls 0.22 m, an open doorway with a ramp, a plank floor 0.3 m up, a
  fireplace with stockings, a tree with presents, a bed, a table and stools, an armchair, a rug, a shelf, garlands,
  coloured lights on the tie beams; in a big house a long table with benches) and returns a `CabinInside`;
  `Kit.FitCabin` gives it box colliders ("Cabin <name> n"), PuzzleSeats and lamps for `RoomLights`
  ("Room Light Cabin <name> ...": one, the hearth's, and two more in a big house). Twelve houses: nine in the hamlet,
  the lodge and its hut, the mine's lamp house (the airport's terminal went with the old airport in release S). Each is its own mesh ("Cabin Hamlet n"...): a
  mesh drawn forward takes four lights, and as one mesh the hamlet shared four. Inside, colours are `Kit.Dry` (no
  snow). The island lowers the ground under each house to its lowest point (`Settle`: the snow stood above the floors),
  keeps trees out of the lodge and its hut (structures), and moves any hamlet cabin that stands on the mine's line to
  a place 22 m or more from it (3 of 9: "one of the mine entrances overlapping with a cabin"), and since 2026-12-11 any
  that stands by the gondola's or the ski lift's bottom station or line (`ClearOfLifts`: cabins 2, 7 and 8 moved; 7 stood
  in the gondola's station, the parked cabins through its roof). **The lodge's place is searched** (2026-12-11, after the
  mine is routed): the flattest ground 35 to 130 m from the pistes' finish, clear of every puzzle's site by 24 m, the
  pistes, both lifts, the mine's line, the railway, the airport and the paths, facing the finish; its hut on a ring 17 to
  27 m from it, behind its front, where the ground is nearest the lodge's level, and the hut's levelling never cuts inside
  the lodge's (`Settle`'s keep). Both go to `unity\Land\WinterIsle.lodge`, which `LodgeSpots()` reads for other packs
  (Advent Trail's post box): build WinterIsle before them. Before, a sum on the run put the lodge in the run-out's bank
  with its corner in Stocking Sort's pad (the run's surface came through its back room as a slanted sheet), and the hut,
  16 m down the slope and levelled after it, cut the lodge's ground away. On 2026-12-11 it stands at -997, -1190, its
  hut at -1012, -1199, floors 68.5 and 68.7 m. Looked at inside and
  out with `Z:\Temp\claude\BigWalkMods\videos\cabin_probe2.py`-style sheets (four sides and two views inside from the
  lamp's place, which `find?name=Room Light Cabin` lists). Not tried: sitting on the cabins' seats with a real player.
  **Drawn in detail since 2026-12-11** (`unity\Assets\Editor\Bwm\Kit.Cabin.cs`, the user's "significant visual upgrades
  for ... buildings"): hewn logs (a superellipse section) with chinking and ringed ends crossing at the corners (the front
  and back walls' top courses stop short of the low eaves), windows set into the logs with linings, casings, a drip cap, a
  sill, cross bars and shutters where the wall has room, a board-and-batten gable with a small window, a tin roof with
  standing seams or cedar shakes (by the seed), fascias, rake boards, a ridge cap, rafters, icicles, a stone chimney,
  fieldstones round the footing, a plank door hung open (ajar in a narrow cabin), a hood over the doorway, a wreath, a
  garland of lights along the front, a woodpile against the left wall (its box is the one new collider, added last); inside
  plank floors, a stone fireplace with a fire on andirons, stockings, candles, a garland and a wreath, fire irons, a braided
  rug, an upholstered armchair with a throw, a log bed with a patchwork quilt, a shelf of books and a snowman, a turned table
  with stools, plate, mug, loaf and candle, a tiered tree with tinsel, baubles and bowed presents, a garland, a picture,
  snowshoes, and an iron lantern where each lamp hangs. **Its solid parts, seats and lamps are exactly as before**: the
  build of that day ran the old cabin beside each new one and compared them (all twelve the same), and every file the
  island writes came out byte-identical. The lodge's windows are a `Kit.LodgeFront()` list given to `AddCabin` (they were
  glow slabs laid over its wall). About 55-65 thousand vertices a cabin (the lodge 87k). `Kit.CabinCloseUps` renders sample
  cabins, outside and in, from the Airfield's build (`$env:BWM_CLOSEUPS` and `$env:BWM_CABINS` = 1; 25 s, the island's
  build is 3 minutes). Tested alone that day: all twelve houses by day, five at night, three seats with the game's input (an
  armchair 11, a stool 10 and a lodge bench 9 of 15 tries, as before), a walk from the snow up the ramp and in through the
  door (never stuck), and the frame rate with the houses on and off at the hamlet (114.3 against 114.1 fps) and the lodge
  (151.0 against 153.7: within the noise).
- **The Crystal Cavern** (`CrystalCavernPuzzle.cs`, `unity\Assets\PuzzleScripts\CrystalShots.cs`,
  `winterwalk\CrystalDriver.cs`; the user, 2026-11-28: "a secret, beautiful crystal cavern that hollows out the backside
  of the mountain and has a puzzle in the middle that involves players shooting out certain crystals in a certain
  order"). A chamber 92 x 80 m and 38 m high inside the mountain's north-west foot (centre -1490, -1093, floor at 97 m,
  about 17 m of rock over its roof), reached by a 57 m passage from a mouth behind a curtain of icicles at -1563, -1031
  looking north-west over the lowland (no path or sign leads there, only a few pale shards in the snow below). **The
  cavern is turned** (release S, 2026-11-29): its frame (mouth at -x, the mountain's heart at +x) is the root's yaw
  `Turn` 40, and every place it gives the world goes through `Rot` / `ToWorld` (`MouthWorld`, `MouthInside`,
  `MineTarget`, `MarkCuts`, the descent file) and back through `Unrot3` (the junction's plate, the line's points). Until
  then it faced west on the old mountain's back (-2392, -2356, floor 116, 135 m of rock): on the half-size island every
  west-facing place lay 700 m or more from where the mine can run with legs under 30 s. `tools\sites\cavernsite.py`
  (`--land`, `--summit`, `--anywhere`, `--target x,z,r`) finds west-facing places only; the turned place came from a
  search of any facing near the mine's legs (as cavernsite.py, with the mouth on any slope and the way down's target
  within a leg's reach).
  It is the only puzzle under the ground: `PuzzleDef.Underground` (other puzzles' site searches ignore it) and
  `FixedHeight` (its root is not put on the ground). The rock is a field (negative in air: dome, grottos, four
  pillars, the passage) made into a mesh by surface nets on a 1.5 m grid, every face wound towards the air, with the
  light of some 125 crystals worked out at build time into the vertex colours and drawn by `BWM/Mine`; the crystals are
  `BWM/Crystal` (they glow; they are not lights). So the cavern looks the same at any hour, and a great crystal that is
  shot out goes dark while its glow stays on the rock. The island leaves its ground out in the mouth
  (`CrystalCavernPuzzle.MarkCuts`, through `WinterIsleMine.InCut`) and plants nothing within 9 m of it; the hood of
  rock over the mouth spreads 2.4 m wider at its feet than the cut, whose whole 1.5 m cells showed as a square hole
  beside it. **The puzzle** (one or more players, no clock, nothing lost but the row): the altar on the mound shows
  five of the seven great crystals' colours in a row, read from the mound with one to five pips before the sockets (a
  back of rock stands on the passage's side: from there the row read backwards); a player takes a crystal lance from
  the rack, aims and presses use. The right crystal goes dark, one already out does nothing, any other relights them
  all. Each PC judges its own player's shot (`CrystalDriver`: a ray from the camera; a great crystal's collider is
  "Crystal Target k") and hands it to `CrystalShots.Report`: the host judges at once, a client's goes to the host as
  a `SyncedEvent`; the host publishes the state ("running|order|done|misses|won") and each beam as `SyncedString`s.
  A won puzzle can be played again (the SDK's `Win()` does nothing the second time). **A held item stands upright a
  third of a metre before its holder's eyes, its pivot half a metre below them:** the lance is 34 cm (the first, 82 cm,
  stood across the middle of the view), and its beam is a cone from 1.2 cm to 7 cm so it looks an even line to its
  shooter. Inside, `CrystalDriver.Cave` (0..1, from the "Indoors Crystal ..." boxes) takes the mist and four fifths of
  the sky's light away, and the same boxes stop the snowfall (`MineDriver`). Tests: `CrystalDriver.TestShot` k (fires at
  great crystal k from where the player is; -1 straight ahead), `BeamSeconds`, `State`, `Shots`;
  `get?path=CrystalShots.State`; `tools\record\cavern.py [way] [hall] [puzzle]` records the way in, the chamber and
  the puzzle. Tested with one player on 2026-11-28: a lance picked up and fired with the game's own input, the row
  shot out in order to the win, a wrong crystal, one shot twice. Not tested: a second player (their shots reach the
  host as an event; their beams). It is not on the puzzle variety page (that page is the review of the 29 reworked).
- **The way down to the mine** (the user, 2026-11-28: "expand the caverns to link up with the mine at one point. Light
  the path from the big cavern to the mine with crystals"): from the south-east grotto's east end, level, then a
  straight ramp in that meets the corkscrew along it (where a line from the grotto touches its circle), down the corkscrew
  on the line's far side (radius 19 m, as many turns as the drop needs at a ramp of 0.28 at most, its centre 31 m from the
  line; the passage 3.4 m to either side), widened half way into a middle grotto, into a lower grotto beside the line,
  and a neck to the plate at the end of a 4 m lined adit from the tunnel's wall. Since release S: 173 m in all, 0.78 of a
  turn from -4 to -22.8 m about the cave's floor (it was 276 m and 1.8 turns), and the island's line is routed through
  `MineTarget` (`FindRoute`'s via) rather than the junction being looked for on a line routed without it. The island's build picks the junction (`WinterIsleMine.ChooseJunction`: the straight tunnel nearest
  `CrystalCavernPuzzle.MineTarget`, clear of stations, sheds and bends for 28 m each way, the adit on the side away from
  the chamber; no cross-cut within 40 m) and writes it to `unity/Land/WinterIsle.mine` as a "J" line; the cavern's
  build reads it (`LoadJunction`) and lays the way out (`DesignDescent`). **Build order: WinterIsle, then CrystalCavern
  (and TheTree, IslandGear, AdventTrail); the cavern again whenever the line changes.** The cave's rock faces on the
  mine's side of the plate are left out (`BehindPlate`), so none of its rock stands in the adit or the tunnel (the bore
  audit counts the cavern's colliders too); the cavern's build fails where the way comes within 4 m of rock of the line
  elsewhere or within 3.5 m of the cave's floor above it. The mantrips halt 15 s at the junction (7 s until release S) (stop 2 in
  `WinterIsle.mineline`: MineDriver stops at any stop, the tools count only 1 as a station). Crystals every 6 m on
  alternate walls (pale teal, every fourth in one of the great crystals' colours), more in the grottos, two flanking the
  plate's opening (seen through the adit from a halted mantrip), a miners' lamp on the plate and one in the adit (mine
  lamps: real lights from MineDriver), room lights along the way; the box "Indoors Crystal Descent" (in CrystalDriver's
  and MineDriver's lists) takes the sky's light away. `tools\sites\descent.py` lays the same out from
  the files (clearances, and the path's points for walking and recording; it is the old cave's, unturned, and not kept
  up since release S); `tools\record\cavern.py down` records it (cavern.py turns its frame by `TURN`).
  **Players walk on a hidden ramp** ("Cavern Walkway", collider only, renderer off, as the mine's "Mine Walls"): laid on the
  designed floor 0.8 of the passage's width across, wherever the path is below -0.5 m; the rock's floor over it (every face
  facing up, and every face below knee height within 0.74 of the width, alongside a segment that carries ramp or at a
  bend between two) is drawn only ("Cavern Rock Floor"). On a 1.5 m grid the rock's own floor was lumpy where it turns up
  into the walls, where the path runs across the grid's diagonal, and at the corkscrew's top, which the ramp in met in a
  hairpin (100 degrees in 8 m) until it was made to meet the corkscrew along it: the test player, walking up with the
  game's input, stalled 11 times at the same spots on every run. The floor is also one plane, the nearest segment's slope
  carried past its ends (each segment's own floor, clamped at its ends and the lowest taken, made a staircase 0.4 m low).
  **A rock face that loses its collider must have ramp under it:** the first version left a hole where the ramp began,
  and a test player fell 58 m to the mine. Checks after any change to the way down: `tools\sites\droptest.py` (the
  player set down 1 m over the floor every 3 m along it and out to 0.7 of the half-width each side, and in a fan round the
  corkscrew's foot: none may fall, and `CrystalDriver.Cave` must read 1 everywhere, or the mist and the sky's light come
  in), and `tools\perf\walk.ps1` up and down with routes every 8 m and every 2 m over the top. **A rock face loses its
  collider only with all four corners over the walkway** (release S: a 1.5 m face at the walkway's upper end, its middle
  over the ramp's last segment and its far half past the ramp's end, let a test player walking up fall through to the sea
  floor; set-downs every 3 m missed it): `droptest.py --ends` sets the player down on a 0.5 m grid 4 m across round each
  end of the walkway. On 2026-11-29: 231 set-downs, none fell; down 159 m in 102 s and up in 112 s, never stuck, and from
  the halt chamber through the adit into the lower grotto. **Check a walk's heights** (`reached ... (at x, y, z)`): a
  player who falls through walks on the sea's swim floor at y 0 under the island and reports no trouble at all. Both read the path as the
  cavern's last build laid it, `unity/Land/CrystalCavern.descent` (x y z half-width a metre); `descent.py` is the prototype.
  The box "Indoors Crystal Descent" runs from the plate (5.4 m from the line's middle) out past the middle grotto: centred
  on the corkscrew, it left out the middle grotto's outer half and the last 1.6 m before the plate. On 2026-11-28, final: up 241 m in 188 s, down 238 m in 167 s, the top
  densely, and from the mound to the way down, all with no stall; 279 set-downs to the band's edge, none fell. A walk test that reports
  "stuck" at exactly the same coordinates on every run is geometry; check the player's ground (`player`: grip, collider)
  and cast `look` rays at knee height before blaming the route. Every fourth marker crystal is in one of the great
  crystals' colours: from inside the south-east grotto a red one shows in the way down's mouth (not from the mound).
  **A test player teleported into the adit while a mantrip halted there was carried off by it** (until release S also
  sat down in it, and `sit?stand` did nothing while it moved): park test players in the lower grotto. The real lights at the junction (room lights within 70 m, the mine's lamp pool) follow the player's own
  camera, so stills taken there with the player elsewhere show the mine's surfaces black.
- **Skiing** (`winterwalk\SkiDriver.cs`): picking up a pair of skis or a board (items "Skis n" / "Snowboard n", on
  stands of a table and a few pairs where the racks were: the gondola's top, both ends of each lift, the lodge,
  Downhill's pad; and at the summit) puts them on for as long as they are held; put down, they are off. Walking up to
  a rack put gear on until 2026-11-29 (the user: "walk-up pickup should also be removed for skis and jetpacks"). On
  anything whose collider is named "Piste Sheet" the player glides, steering by
  where they look; past a kicker's lip they fly (gravity, until the sheet comes back up). The island's sheet, its
  terrain park's kickers and Big Air's kicker all carry that name (give the mesh asset another name: `MeshPiece`
  saves meshes by piece name, and a second "Piste Sheet" asset replaces the first). The ski lift (lodge to the bench
  at the tree line) is a second `GondolaDriver`, set up by `ConfigureLift`, and opens with the gondola; its state is
  `GondolaDriver.LiftState`.
- **Worn gear as its wearer sees it** (`winterwalk\WornGear.cs`, 2026-12-14; the user: "In the basegame, players viewing
  themselves with a backpack or belt on could look and see the belt properly placed on their body. In the mod, when wearing
  a belt, the player can no longer see themselves and just sees the beltstrap floating in space. Other objects in the mod
  also exhibit unexpected visuals in the players viewport"). **How the game draws your own gear:** your own body is a
  separate first-person copy (`PlayerRegistry.localBum`, "localBottom_mesh" with its "local bottom" balls; the real body is
  drawn as shadows only); a belt you wear shows as a fake belt on that copy (`PlayerRegistry.fakeHolster`,
  "fakeHolsterBelt"), the real one as shadows only. A belt has three looks under its kernal's "holster" ("belt" worn,
  "belt_closed" in a hand or on the ground, "belt_hung" on a hanger), a backpack three straps under "backpack"
  ("backpack_straps_open/closed/hung", the frame always), each switched by a `PeckEffectToggle` on "IsWornEffects" from the
  prop's states ('backpackWornSystem', 'backpack not worn', 'placed on hanger'). **What was wrong:** (1) **The SDK's copies
  keep the look of the thing they were copied from while their states start afresh at 0**, and a toggle acts only when its
  state changes: Island Gear's belts and backpacks are copies of ones hanging in the pavilions, so "belt_hung" and
  "backpack_straps_hung" stayed on whatever they did, and a worn belt showed its hung strap loop floating in front of the
  wearer's legs (the body itself was there, lower in the view). The same had 2 FM radios (copies of playing ones, silent
  themselves) showing their switch on. Now 3 and 15 s after each walk's packs change, every toggle under an object named
  "Vanilla..." is applied for its state's value through its own `Peck`, `Slice` 120 of the game's ~3,000 toggles a frame
  (done in one frame a pass took 46 to 65 ms, and the later passes came after the start fade: the debug log's `[start]`
  lines; sliced, no frame of it shows there and Winter Walk stays about 1 ms a frame). On 2026-12-14 that switched the 2 FM
  radios' switch (4 models). **The radios' microphone buttons are left alone** (state 'stationary radio'): the game's own
  lookout radios start with neither "microphone-desktop-Button" nor its "-Depressed" shown, as the copies do, and show one
  once used; applied, 29 copies (4 intercoms, our 25 radio sets) gained a button the game's radios start without (released
  in cc0f78c, taken back in the next release). The copied belts and backpacks are left out of that: on Island Gear's hooks (the
  SDK's "Standard" hook, not the game's hanger: the game sets 'placed on hanger' only on its own hangers) all their states
  stay 0, and applied they showed only a buckle or a frame; so WornGear picks their look every frame from where each one
  is: worn in a player's pocket, hung in any other home, closed in a hand or on the ground. (2) **The jetpack is worn in the
  belt's slot**, and the game shows its fake belt for anything there: a jetpack wearer saw a belt round their middle. The
  fake belt is kept off while the slot holds anything but a belt (a prop with no "holster" under its kernal). Each PC does
  both for itself; nothing is sent. **Reviewed and fine:** the nine Island Gear tools held in first person (binoculars,
  walkie-talkies, megaphone, laser, clock, map, torch, night-vision goggles), our hookshot, light gun and skis, a worn
  blindfold (the game's blur, no mask in view), the 125 custom items (each draws its own model, never the cowbell's it is
  built on); no copy's effect is wired to the thing it was copied from (`TestCensus`). Tested alone with the game's own
  pick-up and pocket actions (`TestWearNear` 1 belt, 2 backpack, 3 blindfold; `TestHold`, `TestDrop`, `TestEmpty`;
  `Report` lists the pockets, the fake belt and every worn renderer with its states): the copied belt and backpack worn look
  exactly as the game's own (`shots\fix-fp.png`), held and dropped closed, hung again on their hooks. Not tried: another
  player's view of them (each PC switches the looks from where the prop is, which the game syncs).
- **Other players' gear** (`winterwalk\OtherGear.cs`): every PC looks at every `PlayerCharacter`'s hand
  (`hands.heldProp`) four times a second, and for a jetpack also its pockets (`prop.currentHome.parentCharacter`: the
  back pocket JetpackDriver puts it in, or a belt or backpack). A held "Skis n" or "Snowboard n" and a worn "Jetpack n"
  are hidden and the gear models drawn on that player instead, both at once if need be (`GearItems.OnFeet`,
  `GearItems.JetpackOf`; skis under the feet turned the way they move, a jetpack on the back, flames
  while they rise faster than `FlameRise` 5.5 m/s or speed up upwards by over `FlameAccel` 3 m/s squared: nothing new is
  sent). `GearItems` (same file) is the list of gear items SkiDriver, JetpackDriver and OtherGear share. **An item's
  model is under its prop's "Kernal"** (`VanillaItem/Kernal/cowbell/cowbell_large_bell`), which the game moves into the
  holder's hand while it is held: hiding the prop's own children left a held jetpack in view, so `GearItems.Show` hides
  the kernal's renderers too (and checks every frame that they stay off). For tests: `tools\record\seattest.py`-style
  pick-ups (stand 1.1 m off, look 10 to 55 degrees down until the companion's `use` says "prop yes", press use); a full
  hand picks up nothing, and a long teleport (hundreds of metres) drops what is held, a short one does not.
  `OtherGear.TestSelf` draws this PC's own player through the others' path (the drivers' own models are switched off
  meanwhile), `State` says who wears what.
- **Worn gear fitted to the body** (`winterwalk\GearFit.cs`, 2026-12-16; the user: "jetpack looks like its floating in space"):
  the jetpack used to hang on "localBottom_mesh", the copy of a player's bottom drawn for their own eyes, 0.37 m behind the
  real one. Now, for every player this PC draws: the pack lies against the plane that touches the backs of the torso's and
  the bottom's balls (0.126 and 0.225 m), in any pose, with shoulder loops and a belt ("Jetpack Harness Top / Belt",
  `ItemModels`), its exhaust `BWM/JetFlame`; skis and boards lie on the snow under the wearer with the feet put into the
  boots, the knees bent and a pole in each hand; others see a rider lean into their turns; a dinosaur's rider has the feet
  against its flanks ("Stirrup L/R" in the pack, `RideUp` 0.2). A hookshot held is levelled along its aim or its beam for
  everyone (`HookshotDriver.AimAll`; for its holder's own eyes too since 2026-12-24: `AimMine`). **It must run last in the frame** (`GearLate`, switched off
  and on again by `Last()` whenever a player or some gear is new): the game sets hands, feet and the bend of the limbs in its
  own LateUpdate, and a limb moved after that needs `LimbSpline.RefreshShaderMode`. A player dressed as a thing in prop hunt
  shows none of it (`PropHunt.InDisguise`). `SnowCoat.TestSelf` draws this PC's own player whole, seated or not. Nothing is sent.
- **Scripts in PuzzleScripts run inside the game (IL2CPP):** engine methods the game never calls are stripped, so
  `GetComponentsInChildren<T>(bool)` / `GetComponentInChildren<T>(bool)` throw MissingMethodException there
  (GlassBoothTileReset failed every frame, ConsoleShuffle never dealt). Walk children with `BwmFind`
  (`GetChild`, `GetComponent<T>`). Check each new script's log lines in the game (`puzzle-capture.ps1` collects them).
- **Calm Air:** a jetpack does not fire inside an empty named "Calm Air ..." (an oriented box: position, rotation,
  scale). Every walled puzzle puts one over its area (`IsleKit.CalmAir`), so nobody flies over walls or fences.
  Thrust is cut, not momentum. `JetpackDriver.CalmBoxes` says how many are known.
- **Night is the game's night** (players, 2026-11-24: the island's night was "way too bright"): the game's sky gives no
  light at all from about 23 h to 1 h (`RenderSettings.ambientSkyColor` 0, sun 0) and little from 21 h to 4 h. Our
  shaders used to add a constant to the sky's light (0.14 to 0.18, "shade is never black"), which at night was all the
  light there was and made the snow glow mid-blue. Every such constant is now scaled by `BwmDaylight()`
  (`BwmSnowCommon.hlsl`: the sky's light straight up over 0.3, clamped), so after dark only lamps light anything: the
  garlands' pools, the island's lamps, room lights, torches (the ground, `BWM/Fir`, `BWM/Snowy`, `BWM/SnowOverlay` and
  `BWM/Picture` take additional lights). A new lit shader of ours must do the same, and take the island's lamps from
  `BwmLamps.hlsl` and the Christmas lights from `BwmGlow.hlsl` (both below). Compare with `shots\night-*.png`.
- **Night vision** (`winterwalk\NightVision.cs`): the game's night-vision goggles are an unfinished item (kept switched
  off in its "SecretZone"; `PostProcessingManager.SetNightVision` moves none of its volumes and changes no pixel, on
  the mainland either), but the SDK hands them out and Island Gear has them. Winter Walk watches goggles whose
  `PeckEffectTelescope.givesNightVision` is set, and while one is in use by this PC's player
  (`isActiveForLocalPlayer`), shines a green directional light with no shadows the way they look, tilted 32 degrees
  down so level ground takes it (`NightVision.Strength`, `Tilt`; `TestOn` for tests). Only the wearer's PC has the
  light. Do not hook `SetNightVision` as the signal: the game throws it about 90 times a frame. It looks for the goggles
  once a minute, in a walk only (`FindObjectsOfType` goes through every object in the world: about 30 ms; every 5 s,
  as it was in the 2026-11-24 release, took the 1% low frame rate at the plaza from 110 fps to 81).
- **Swimming** (`winterwalk\SwimDriver.cs`): the game's swimmers stand on `Ocean/FloatFloorCollider`, a box 2500 m
  square about the world's middle; most of the island's sea lay outside it and players fell through the water for ever.
  Winter Walk widens that box's collider to the island's box plus 400 m, switches the game's depth limit
  (`PlayerGround.limitWaterMovement`, measured to the game's terrain, which is 13 m down or absent out here) off near
  the island, and keeps swimmers within `SwimDriver.Reach` (60 m) of the island's land from `WinterIsle.coast` (the
  island's build writes it: the sea's distance from land on a 6 m grid): beyond it a swimmer is moved back towards
  land at `Pull` 3.2 m/s (the game's mover sets a swimmer's speed itself every step, so changing the rigidbody's
  velocity does nothing). `SwimDriver.State`, `ShoreDistance`, `Off`.
- **Winter Walk can only move a player the game is not moving** (`winterwalk\Driven.cs`, 2026-11-25): the game's `PlayerMover` sets a standing player's speed itself every physics step, so a speed written into the Rigidbody is gone a step later. Skiing and flying had only ever been tried with the teleported test player, whom the game takes for sitting (`isSittingLocal`) and leaves to the physics: for every real player the skis did nothing and a plane was left behind at once (the user: "skis and snowboards don't work at all", "players immediately fall out of planes"). A driver now calls `Driven.Take(pc, who, sit)` every step it drives (it sets `PlayerMover.bypassFixedUpdate`, and sits a pilot down) and `Driven.Give(who)` when it stops. **Test movement with a player on their feet:** after `teleport`, `press?action=jump&ms=200` stands them up (`player` shows `isSittingLocal=False`). Measured standing: with the mover running the skier's real speed was 0 while SkiDriver said 13 m/s; held off, 330 m down the Downhill run; a plane off the summit airstrip at 34 m/s, jump pressed in the air, still aboard. `Driven.NoBypass` is the old behaviour. With the mover off the stick walks nobody, so on a piste the stick pushed forward poles a skier along the way they look (`PoleSpeed` 4 m/s). A plane flown into the sea puts its pilot out to swim and is back on its stand (nothing is under the water out there: a test flight was 170 m down and still "flying"). The companion's `walk` never finishes for a player on skis and blocks the companion for minutes: take the gear off first.
- **Looking at it from outside** (2026-11-28): `tools\record\rec.py <scene>...` records scenes (ski, plane, sit, trainseat, train, mantrip, lift, snow, shed; trainseat stood in the old summit spur's train and no longer works) as frames from the companion's `shot` with a camera that follows the player, and encodes MP4s into `Z:\Temp\claude\BigWalkMods\videos\`. Fast things are shot at `Time.timeScale` 0.15 to 0.25 (about 0.34 s a frame, so 20 to 24 fps of game time); rides run on the network clock and are shot in real time and played about three times faster. It works with the PC at its lock screen, where a screen recorder sees only the lock screen. Aim the view by reading `Camera.main.transform.eulerAngles` (`look_to`), never by timing the look stick: its up limit is not where it seems. `tools\gallery\capture.py` shoots every puzzle (above, four raised views, the start corner from both sides, running; `active?name=GameOverlay&on=0` hides the HUD) and `build_gallery.py` makes the page; both artifacts are published from `shots\gallery-site\` and `shots\videos-site\` (an artifact's files must be inside the repo; `shots\` is ignored). What the first recordings showed, all fixed that day:
  - **Where a seated player's body goes: `Kit.SeatBody(seat, pose, top, ahead)`** (2026-12-16; the user, of the trailer: "objects were not placed on the players body correctly"). The game's bottom ball (0.225 m in radius) is what sits, and a pose puts its middle BEHIND the sitting point: 0.31 m behind and 0.147 under it for the chair's pose (0), 0.418 and 0.08 for the chairlift's (12, 13). With the point over the seat (the old `Kit.SeatUp` 0.45, set by eye) every rider sat inside the seat's back, a ski lift's behind it, and those of the mantrips and gondola hung 0.2 m over the cushion; the rider never saw it, their eyes being at the body. SeatBody takes the cushion's top over the seat's own point and where the body's middle goes ahead of it, and sets pose and `seatOffset`. Pose 0 lounges (a knee up: armchairs, coaches, planes); 12 and 13 let both legs hang, feet 0.55 m under the body's middle, a hand out to the left or right (lifts, mantrips, seats at tables). The game's train-seat poses (14 to 18) are not used. The mantrips' cushions are 0.12 m higher since then, so feet reach the floor. All kinds were looked at from outside, and the radios still reached from every vehicle's seat.
  - **A seated rider's eyes are over the body's middle** (0.12 m behind it in pose 0), and sitting turns the view to the seat's facing.
  - **Faces under cover take no snow:** `BWM/Snowy` puts none where the vertex colour's alpha is 0; `Kit.Dry(colour)` makes such a colour (coach floors and benches, cabin floors and benches). The mantrips are painted white and already had `_SnowLine` 2: that is paint, not snow.
  - **The pilot** (of the biplanes before 2026-11-29): a player sat down by `Driven` (the game's ground-sit) has the body about 0.5 m below their origin. The pushers seat their pilot in a PuzzleSeat instead.
  - **Skis turn to the way they run** (`SkiDriver`: the worn model's rotation is the velocity's on the slope); they used to hang at the body's own facing.
- **Riding on foot** (`winterwalk\Riders.cs`): our vehicles are set down at a new place every frame, with plain
  colliders; a player standing in one was shoved, not carried, and ended wedged in a wall. Now this PC's player is moved
  by whatever the vehicle under their feet moved (any object straight under "Mine Trips", "Trains", "Gondola Cabins",
  "Ski Lift Chairs", "Summit Lift Chairs"), through jumps too (`Riders.Hold` 1.2 s). Nobody is sat down for them (release
  S, 2026-11-29, the user: no automatic seating; until then anyone standing in a mantrip as it set off was sat in a free
  seat, the tunnels being lower than a standing player: they now have room for one on a deck). Other players see a standing
  rider a little behind the vehicle (ordinary position updates); seated ones are exact. The game's own train does
  this with `PlatformingBody` + `StickyPlatform` + `TrainCar` (a proxy body), which we do not copy. **While the vehicle
  moves, a standing rider is held** (`Riders.Carry` 3, release S): the game's mover is told to ignore the platform
  (`PlayerMover.ignorePlatform`), held off (`Driven`), and the player's body made kinematic, so nothing but Riders places
  them; at a stop all three are given back and they walk off. Riders lets go of a vehicle that moves further in one frame
  than 32 m/s allows (it was a fixed 4 m: at 20 m/s one slow frame let go of every rider). With the mover only told to
  ignore the platform, or only held off, a rider on a mantrip's deck lost it at about 5 m/s, pushed by the deck's collider
  as it was set down each frame, and was run over (`Carry` 0, 1; 2 is the old way). Carry applies on mantrips only
  (`Riders.held`); trains, gondola cabins and lift chairs carry a standing rider the old way, and `Release()` gives
  everything back on any change of vehicle, a seat, leaving, or an error (`tools\record\trainride.py`: standing in a
  coach for a whole run between two stations, at most 0.3 m from where they stood). The companion's `find` takes 0.1 to
  0.3 s over half a million objects: polling it during a ride makes the slow frames.
- **Teleporters** (`winterwalk\Teleporter.cs`, `IsleKit.TeleportBooth` / `TeleportArrival`): an empty named
  "Teleport Pad <name> to <place>" is a pad, "Teleport Arrival <place>" where its travellers land. Standing on a pad
  1.2 s moves this PC's own player. Pads beside the landing's and the plaza's gear stations (Island Gear) go to Cast
  Iron Pizza's door; the one on its terrace (in the Summit Disc Golf pack) goes back to the plaza; one on the floor
  of the spawn building's training hall (-229.5, 32.25, -516, in Island Gear) goes to the covered bridge's mainland
  end. Test: `Teleporter.TestPad` 0..3 (the log lists them). A booth's words are a painted picture
  (`IsleKit.PaintedWords`, `tools\sign_art.py` into `Assets\Textures\Signs\`, run by hand, committed): the SDK's Sign
  shows no text in the game.
- **The sea's sound** (`winterwalk\IsleSound.cs`): on the isle the surf is held to `ShoreLevel` 0.35 at the water's
  edge and fades to nothing by `Inland` 11 m up; it starts only well inside the island's box (weight over 0.9). It
  multiplies each beach source's own volume, read before first touching it, and leaves the shared ocean bus alone
  (`UseBus`). The first version wrote 0..1 over the game's own mix and made every beach "EXTREMELY loud" (the user).
  The level was set without hearing it.
- **Midnight Finale's Firing Room** has no baffle wall inside its door (it left a 0.6 m passage players had to shuffle
  through); the door, shut while the puzzle runs, hides the console.
- **Disc golf and the summit's ski stand** (`winterwalk\DiscGolf.cs`, the Summit Disc Golf pack): baskets nobody holds
  are stood upright and cannot tip; a "Frisbee nn" let go at 3 m/s or more is flown as a disc (lift, drag, and the roll
  that makes a throw turn then fade; the game's throw speed times `Power` 1.5, the thrower's turning as they let go
  tilts it) by whichever PC simulates its body, until it hits something; the host lays discs, "Skis n",
  "Snowboard n", "Jetpack n" and Island Gear's tools (its Vanilla Items named "... Gear n" and "... Gear Post n", not
  the backpacks and belts on hooks) back in their places after `RestSeconds` 30 lying with nobody within 30 m. Every
  throw and landing is logged ("disc golf: ..."): the game's real throw speed is not yet known. Test (host):
  `DiscGolf.TestThrow` m/s with `TestPitch`, `TestBank`, `TestYaw` (-90 throws off the terrace: 20 m/s flew 67 m).
  The summit's crest stands about 4 m up through the terrace's head between the tee and the baskets (seen 2026-11-24).
- **Under the island** (Unstuck): a player with the island's ground ("Island i-j") over their head and no roof of ours
  between is set down on the snow above after `Unstuck.UnderSeconds` 1.5; the log says where they were last in the
  open (a tester stood on the outside of the summit spur's tunnel, 32 m under the snow, after falling from the summit
  airstrip's deck near -2286, -1877; the way in is not found).
- **Planes and mantrips need their towers** (since 2026-12-09, `Unlocks.cs`; from 2026-11-24 until then any plane could be
  boarded and the mantrips always ran). `winterwalk\TowerLog.cs` logs every gourd placed on
  or taken from a plinth, each tower's count, and when the SDK's flag and the slot disagree.
- **Getting unstuck** (`winterwalk\Unstuck.cs`): a player pushing to move or jump for 3 s without moving, on ground
  too steep to use or held up off it, is set down on the game's last safe position or the nearest open spot.
- **Jetpacks** (`winterwalk\JetpackDriver.cs`): six items "Jetpack 1".."6" lie in three opened presents under The
  Tree; picking one up straps it on: it goes straight from the hand into the player's **back pocket**
  (`PlayerRegistry.backpackPocket`, the game's slot for a backpack, through the game's own `PlayerActions.ActionPlaceInHome`;
  every PC adds `PropGroup.Backpack` to the jetpacks' `propGroups`, `GearItems.LetOnBack`, since that pocket takes only
  that group), so the hands stay free; **drop with empty hands** takes it off (`PlayerMisc.EmptyPocket`; the game's own
  drop is on the drop button's release, `PlayerDecisions.willDropOnNextUp`, so the companion's `press?action=drop`
  cannot drop a held thing, but it does reach our take-off). One in the hand (the back taken by a backpack, or a second
  jetpack), a belt or a backpack counts as worn too; drawn on the back, the item itself hidden; it never runs out of fuel.
  **No fall daze while one is worn** (2026-11-30; the user: jetpacks "shouldn't need to recharge"): the game sits a
  player down for `PlayerFaller.sitPauseDuration` 2.75 s after landing more than `fallDistance` 4 m below where they last
  stood, and they drop what they hold; in the walk of 2026-11-29 every such landing threw the jetpack out of the
  flier's hands. JetpackDriver sets `faller.ignoreFalling` while worn and gives it back after. The back pocket is an
  inventory home (`isInventory`), but a jetpack on the back is not carried into the save: quitting with one on and
  hosting again left the pocket empty and the item count unchanged (two "Cannot set the parent ... while it is being
  destroyed" lines at the quit). Tests: `TestPockets` (logs the three pockets and what each says of a jetpack),
  `TestTakeOff`, `OnBack`, `BackState`. Walking up to a present strapped one on until 2026-11-29. Jump, let go, press
  jump again in the air and it fires while held. Jump is read from Rewired (the game's input) by the action named with "jump", else the space bar.
  Firing climbs at up to 8 m/s and pushes the way the camera looks at `Push` 16 m/s squared up to `MaxAcross` 24 m/s
  (seven times a sprint; the user, 2026-11-24: "move the player faster in general (i.e., in the forward direction)");
  with the stick pulled back (or S) it brakes instead (`Brake`), to a hover. **The speed over the ground has to be
  written into the game's mover** (`PlayerCharacter.mover.airbourneVelocity`, world space): in the air the mover sets a
  player's sideways speed every step to what they left the ground with, so until that day the push set on the
  Rigidbody never moved anyone (a flier went up, and across only as fast as they had jumped). The mover keeps the
  speed after the jetpack stops, down to the ground, where the driver clears it. A flier stopped by a wall or a trunk
  keeps only the speed that is left, and inside Calm Air no more than a sprint's 3.5 m/s (`CalmDrift`), or coasting
  in at 24 m/s would carry them over a puzzle's walls. `game 'set?path=WinterWalk.JetpackDriver.Worn&value=true'`
  puts one on, `TestFire` fires it without a controller, `TestStick` (1 or -1) is the stick, `Speed` the flight's
  speed; `Up`, `Back` and `Scale` move the worn model live (OtherGear uses the same three). Flown with these:
  24 m/s in 2.2 s, a stop in 1.5 s with the stick back, 24 m/s kept through the fall, 3.5 m/s on entering the
  Whiteout Maze's Calm Air, an ordinary jump afterwards with no speed left over.
- **Island Gear** (`IslandGearPuzzle.cs`, a scenery pack): five stations of the game's own tools (binoculars,
  walkie-talkies, megaphone, torches, GPS, map, compass, laser, night vision, a backpack and belt on hooks), at
  the landing, the plaza, the summit, the lodge and the mining yard, each with a 7 m striped mast and banner. Items are
  not saved: a reload resets them. **Gear posts** (the user, 2026-11-28: "make items more abundant across the island and
  easier to find"): a crate of a torch, a walkie-talkie, binoculars and a map under a 9 m red and white mast with a green
  banner and a lamp lit at night, by every railway and mine station and the lift's top (none within 60 m of other gear),
  and along the trails wherever a lamp of the island's (`WinterIsle.lamps`: its lanterns stand along every path 38 to
  120 m apart) is more than 150 m from gear (`Cover`): 39 posts on 2026-11-29, 9 lamps in 10 within 121 m of gear, the
  furthest 210 m (three by the south Lookout have no clear ground for one). Posts keep off other puzzles' sites, and
  every Island Gear spot keeps 9 m off the mine's line wherever it runs within 8 m of the surface (`ClearOfMine`: the
  bore audit found release B's "Mine Station Gear Post 13" standing on the track in a station's mouth). The
  build writes `unity\Land\GearStations.txt`, which `tools\islemap.py` draws on the game's map as orange crosses (so:
  build IslandGear, run islemap.py, build IslandGear again). Lying tools come back to their crate after 30 s with nobody
  near (DiscGolf). At the plaza, Very High, uncapped: 126.2 fps with every SDK item, 126.4 with all switched off.
  **Firework stations** (the user, 2026-11-24: "fire-work stations similar to the base game", for a lost player to show the
  others where they are; 2026-12-16: "more firework stations at the various towers, and make them different colors depending on
  the region of the island"): 17, one by each gear station and each railway station out from the plaza, and two before each
  gourd tower (`TowerFireworks` in `IslandGearPuzzle.Fireworks.cs`, from `TheTreePuzzle.Fronts()`: level with the tower's
  front, clear of its plinths, the rails and the mine yard's sign). Five regions, one tower each (`Regions`, `RegionOf`): east
  red, plaza green, north blue, south gold, summit violet; the post's paint, its lantern, the flare and the shell are the
  region's, and the map (`tools\islemap.py`) marks each. Each is the SDK's Firework Launcher (the game's flare) with a Button
  Poke wired to its `Fire()`; tilted back 37 degrees the flare goes straight up; it cools down 40 s, so the button comes back
  after 41 (`ButtonBack`). Posts look for level ground clear of the dressing (`PostSpot`: build WinterIsle first).
  **The shells** (`winterwalk\Fireworks.cs`, `BWM/Firework`): where a launcher's flare bursts (its particle system's count
  falls from 1 to 0, 9 s after the press; `Particle.remainingLifetime`'s getter is stripped, `m_Lifetime` is not) every PC
  opens a shell 85 m across in the launcher's colour: one mesh of 420 sparks, one draw a shell, placed in the shader from its
  age. Six kinds by the place's hash (0 peony, 1 chrysanthemum, 2 willow, 3 ring, 4 crackle, 5 palm). The two strongest
  colours light our own surfaces through globals in `BwmLamps.hlsl` (`SnowLight` 0.15) and the game's by a real light
  (`LightPower` 0.4: at 4 it turned rocks 150 m off red by day). Sounds from `tools\fireworksound.py`, a boom that comes
  as late as it is far. Nothing is sent: the flare is the game's. Tests: `Fireworks.TestBurst k`, `TestShow`
  ("delay,x0,y0,z0,x1,y1,z1,climb,kind,radius,RRGGBB,RRGGBB;..."), `State`, `Last`. 17 shells at once cost nothing
  measurable at Very High (158 fps before, 159 during). Pressed alone at the airport (by day), The Tree and the summit (night).
- **The fog box** (`BWM/FogBox`, built in `Veil`): drawn on the outer faces of a box round the whole island (to 760 m)
  while the camera is outside it (fading over the last 60 m). The eye's ray is stepped through a round field of fog
  (dense to 150 m, thinning by e every `_Ceiling` 180 m above, fading over the outer half of an ellipse in the box) up
  to the scene's depth, and the fog takes the colour of the sky near the horizon behind it: the game renders its sky
  into a live cubemap (`SkyboxToCubemapCamera.Instance.cubemapTexture`), which Winter Walk hands to shaders as
  `_BwmSkyCube` (`Plugin.SkyCube`). Fog of a fixed colour read as an object whatever its shape (a wall, a dome, a
  paper cut-out; 2026-11-22); the night's auto-exposure turns even a faint tint into a slab, so `_Festive` is 0.003.
  The near (east) coast stays visible from the mainland. Judge it from the player's camera (`shot?file=x`, no camera,
  `render?awake=1`). The old veil ribbons are no longer built; the blooms are drawn before the fog box, only at night.
- **The covered bridge** (island step 9): from the end of the training area's exit walkway (stairs down to the beach
  at -378.4, 1.2, -724.8, after its drawbridge) across the shallows to the island's landing: red timber on stone
  piers, a snowy roof, garlands, lights, wreaths and lanterns. `ShorePoint` still guards the coast and picks the
  landing. The world index (`world\world-index.tsv`) lists the walkway's pieces (`Walkway-IntroExit`).
- **The bridge is a two-way moving walkway** (2026-12-21; the user: "the bridge to the island is far too long by foot.
  Have the bridge function as a two-way conveyer belt (like an Airport's accelerators for folks walking around) so
  players can get on the island quicker, and decorate the bridge beautifully for Christmas"). It is 83.7 m: 46 s at a
  walk. Two belts of 78.5 m (`BeltIn` 2.6 m of plain deck inside each portal), each on the right of whoever rides it,
  `BeltSpeed` 7 m/s between ramps of `BeltRamp` 8 m, `BeltSlow` 1 m/s at the combs: standing, 13 s end to end.
  **Nothing moves and nothing new is solid** but the railing between the belts, the portals' columns and the ramp: a
  belt is a strip drawn on the deck (`BWM/Belt`) under an empty box "Moving Walkway <name> <m/s> <ramp> <slow>" straight
  under the island's root (its middle, +z the way it runs, its scale the lane's width, a rider's height and the belt's
  length; its foot 0.1 m under the deck). `winterwalk\Walkway.cs` moves this PC's own player along the box each frame
  on top of the game's own mover (so they walk, sprint and jump as anywhere), as Riders carries someone standing in a
  coach; what it adds never changes faster than `Gain` 15 m/s2 (hopping the railing onto the other belt, or stepping
  off a side, takes half a second, not a frame); feet must be on the deck ("Covered Bridge" underfoot and no more than
  `DeckTo` 0.35 m over it: a sill is the same collider) or off it for less than `Hold` 0.9 s (a jump); a standing rider
  is set down `OffEnd` 0.4 m past the belt's end. Walking into a belt's far end the wrong way, a player is held about a
  metre in. Not carried: seated, on a vehicle, in a plane, pulled by the hookshot, a jetpack firing. Config `[General]
  MovingWalkway`. Tests: `Walkway.State`, `Speed`, `Carried`, `Scale`, `TestBelt` k (sets the player down at belt k's
  start), `Off`.
  **The tread is drawn in time, not distance:** each vertex's uv.y is the seconds a point of the belt takes from the
  belt's start to there (`BeltTime`, integrated from the same speed curve as Walkway.cs's `SpeedAt`: change both), and
  the shader draws its pattern in that time less a clock (`_BwmBeltClock`, Walkway's, taken round each hour), so pallets
  draw apart as the belt gathers speed. **What rides a belt must pass slower than a third of the frame rate**: the first
  tread had ribs across it, twenty a second, which run backwards at 30 fps (found by review, not seen). So grooves run
  along the belt, and seams, a chevron on every second pallet and the candy stripes pass seven a second (`_Period` 0.15).
  **Decorations** (the same step): garlands (`Fir`: a tube made bushy) along both walls, under every tie beam and along
  the railing, with bulbs wound through them; wreaths and little lanterns on the posts by turns; a star or a lantern from
  the ridge every second bay; arches of warm bulbs up the rafters every second bay; scalloped festoons inside the walls
  and along the roof's ridge; icicle lights on the eaves; a star over every pier; at each mouth lights round the arch, a
  candy-striped column each side (solid) and a lit fir each side with baubles, a star and presents. Some 3,200 bulbs,
  all one mesh on `BWM/FairyLight` ("Covered Bridge Ornaments") that **throws no light**: only the two eave strings and
  the ridge string inside are `Kit.LightString`s (33 stretches; IsleGlow lights the nearest 24, so with more the lit part
  of the bridge travelled with the walker), and the six inside lamps hang in lanterns 3 m over the deck at 1.25.
  **The island end stood 0.6 to 1 m over the sand** (measured with the companion's `ground`: 0.55, 0.35, 0.15 m under a
  deck at 1.15): arriving players dropped off it and going back had to jump on; a boarded ramp one in three and a half
  now runs 3.5 m down to the sand (`Footing` likewise stands the portal's lantern, which stood on the sea's floor, on
  stone). Tested alone that day with the game's input: ridden standing both ways (73 m in 12.5 s), a jump while riding
  (lands still riding, no speed counted twice), walked down the ramp and back up it onto the belt, the wrong-way entry;
  looked at by day and at midnight (`shots\br2-*.png`). Not tested: a second player (others see a rider through the
  game's ordinary position updates), a rider's legs as others see them (the test player's stand still).
- **Weather and the fog veil:** `winterwalk\WeatherDriver.cs` works out mist and cloud from the hour and blizzards
  from the network clock and the walk's seed (Poisson, mean `BlizzardMeanMinutes` of real play, default 90; a game day is only 15 real
  minutes); `SkyDriver` blends them into the sky, and a blizzard switches on the pack's "Blizzard Snowfall".
  `game 'set?path=WinterWalk.WeatherDriver.ForceBlizzard&value=1'` holds one (-1 lets go). The island's pack rings
  itself with `BWM/Veil` ribbons (clear near the camera) and hangs `BWM/VeilGlow` blooms over its lit places. The
  game's fog does not draw for a screenshot's own camera: use `shot?file=x` with no camera for the player's view,
  and `walk` first, or the idle player is asleep and the view blurred.
- **The island's lights at night** (the user's design, 2026-11-22): the mountain is strung like a Christmas tree. The
  island's `Garlands` winds one string of bulbs down it from the summit in a spiral (a turn every 42 m of height, a
  bulb every 6 m), except across the ski face, where bulbs line both edges of each of the three runs and the cat
  track instead (the user: strings across the slope looked awkward), and puts bulbs both sides of the open railway, in runs of red, green, red, green,
  gold. All are one mesh drawn by `BWM/TinyLight` (squares turned to the camera, never under a pixel or two, so
  the strings show from across the island); the light they throw is the next point's. The fog veil carries long
  stretches of red and green that swell and fade in turn (`BWM/Veil`: `_Festive`, `_FestiveBand`), and the blooms over
  lit places are a third of their first size (`BloomSize` in `Veil`) and faint (`BWM/VeilGlow` `_Strength` 0.2; it was
  0.55 until 2026-11-24, balls of red and green over the woods that no light of that size could make). All of it is lit by `_BwmNight`, which Winter Walk's `WeatherDriver` sets from the
  hour (up from 17 to 19 h, down from 5.5 to 7.5 h, half in a blizzard); `WeatherDriver.ForceNight` 0..1 holds it for
  tests. It is the same at every quality level (checked at Low and Very High).
- **The light the Christmas lights throw** (the user, 2026-11-24: "a natural amount of illumination"): every bulb is a
  small light with a real light's falloff. Before, each staked bulb's colour was baked onto the snow spread 4 m round
  it at a third of full light (bands of red and green ten metres wide down the pistes and along the railway), and the
  strings between posts at the puzzles (`Kit.LightString`, `BWM/FairyLight`) threw no light at all: black snow under a
  ring of lights. Now `BwmGlow.hlsl` has one rule for both: a bulb is a point (power over distance squared: 0.8 m up
  its stake it lights a pool of snow a metre or two across), a stretch of string a line (power over
  d x sqrt(d x d + (length / 2) squared): an even band under it, a point's falloff from afar), each fading to nothing
  at its range; no shadows. `winterwalk\IsleGlow.cs` hands the 24 nearest the camera (within `Reach` 48 m, or as far
  as the 25th where they are dense: 20 m in the middle of a strung site) to our shaders as global arrays
  (`_BwmGlowA/B/C`, `_BwmGlowCount`): the ground, Snowy, Fir, SnowOverlay and Picture (outdoors) light themselves from
  them. On the nearest 8 stretches it also sets a real point light without shadows for the game's own surfaces
  (players, puzzle parts), all of one odd range (`RealRange` 9.0731 m) by which our shaders know them and leave them
  out (`BwmIsGlowLight`: same brightness with them on, off and unmasked). Beyond the nearest 24 the ground shows the
  same light from the island's baked map (`LightPools.png` rgb: the light times `GlowMapScale` 2; `_BwmGlowReach` says
  where one hands over to the other; with the globals off the ground is as bright from the map alone).
  Where they come from: the staked bulbs from `WinterIsle.glow` beside the plugin (x y z r g b, the island's build
  writes it); the strings from empty objects named `String Glow <hex colour> <bulbs> <length>` that `Kit.LightString`
  leaves under each string at the middle of each stretch, turned along it (a stretch is 8 m at most; a ring under 2 m
  across is one point), found pack by pack, one a frame. A string that is not shown (a lobby group for another number
  of players) throws nothing. Each puzzle's build also lists its stretches in `unity\Land\Strings\<Name>.strings`,
  which the island's build bakes (not those in a group): **after changing a puzzle's light strings, build WinterIsle
  again.** The strengths are the same numbers in `WinterIslePuzzle.cs` (`GlowBulbPower` 0.16 to `GlowBulbRange` 3.6 m,
  `GlowFairyPower` 0.05 a string bulb to `GlowStringRange` 9 m; a lantern is 1.6) and in `IsleGlow` (live:
  `BulbPower`, `BulbRange`, `FairyPower`, `StringRange`, `Count`, `RealLights`, `RealScale`, `NoGlobals`, `Off`,
  `State`). With a bulb counted to 5 m, three red bulbs in a row ran together into a red wash over the railway's bed.
  The night's auto-exposure shows whatever light there is, so judge by what is lit and how far, not by how bright a
  screenshot is. At the bell ringers' site (24 stretches lit), Very High, uncapped: 128 fps with and without.
  `shots\xl-*.png` (a: before, b to e: after).
- **The island's lamps** (the user, 2026-11-24: "some additional, sparse lighting throughout the island now that it is
  sufficiently dark"): every lantern, porch lamp and station lamp throws light at night. The island's build gathers
  them in `WinterIslePuzzle.Lamps` (`Lamp(world, power, seen)`; the mine, the railway and the airport add theirs): 115
  lanterns (`LanternSpot` says where one may stand: along every path and trail 38 to 120 m apart, one where each
  puzzle's path reaches its site, one by each mine station and lift station, six round the plaza), a porch lamp on each
  cabin, the lodge, the terminal and the lamp house (`Kit.AddPorchLamp`), the rail stations' shelter lamps, and lamps
  under the covered bridge's ridge: 161 in all. `Garlands` gives each a warm point in the tiny lights' mesh, bakes its
  pool into the glow map's alpha (`LightPools.png`, 2048 px, RGBA: rgb the strings' pools, alpha the lamps', 2.2 m
  wide) and writes `WinterIsle.lamps` (x y z power) beside the plugin. `winterwalk\IsleLamps.cs` lights the eight
  nearest the camera (within `Reach` 60 m, fading in over `Fade` 14 m, as strong as `WeatherDriver.Night`) twice over:
  a real point light on each (`Power` 1.6, `Range` 9 m, no shadows) for the game's own surfaces, and the same eight as
  shader globals (`_BwmLampPos0..7`, `_BwmLampCol0..7`, `_BwmLampCount`, `_BwmLampReach`) that our own shaders light
  themselves from (`BwmLamps.hlsl`, `BwmLampLight`: the ground, Snowy, Fir and SnowOverlay). **The game allows a
  surface drawn forward four lights** (`maxAdditionalLightsCount` 4, chosen for the whole object), and the ground's
  tiles and the meshes that span the island (cabins, lanterns, platforms) each took some four of the lamps near a
  player: a cabin stood black beside its own porch lamp. The real lights' culling mask leaves out layer 10 (the SDK's
  layer for every pack's objects), so they take none of our meshes' four places from a torch; the game's surfaces are
  lit deferred, where the mask is not asked, and stay lit. The ground shows a lamp's baked pool only where the lamp is
  too far off to be lit for real. Each pack carries its own copy of our shaders, so a pack must be rebuilt to take a
  shader change (all were on 2026-11-24). Tests: `IsleLamps.Off`, `Count`, `Power`, `Range`, `Mask` (-1: every
  layer), `NoGlobals`, `State`. At the plaza at midnight, Very High, uncapped: 157.7 fps with the lamps, 157.1
  without. The gear stations' lamps are RoomLights markers with "Night" in the name (lit as far as it is night).
  For night screenshots set `time?hour=0` right before each one (the clock moves an hour every 37 s: two minutes
  after midnight is first light) and shoot from the player's own camera (the lamps go by `Camera.main`):
  `shots\lamps2-*.png`.
- **Towers:** the SDK supports one tower button list, and shows one plinth per puzzle loaded, first in the list
  first. The Tree's list is the airfield tower's five (the hangar's planes; first since 2026-11-29, the user: "just
  closer to the beginning of the mod"), then its own five plinths (the gondola), the mine tower's five (the mine), the
  train tower's five (the railway), then the summit's twenty; every tower but the tree's has its own hold button wired
  to `HoldToOpen`. So the hangar opens at five gourds, the gondola at ten, the mine at fifteen, the railway at twenty.
  A save stores how many gourds, and fills the list from the first (a save made before the reorder with 5 to 9 gourds
  had the gondola open; it now has the hangar open and the gondola shut until ten). The SDK's
  plinths take only modded gourds, which is how "island gourds only" holds. An idle player falls asleep (red, then
  dark screen): keep that in mind when a test sits still. **Since 2026-11-29 the towers are the base game's height**
  (the user: "convert the towers to be the same size as the ones in the base game"; the lookouts, the base game's gourd
  towers, stand 16.5 m to their roof and 15 m across): the airport, mine and train towers are grown whole to 16.5 m to
  the top of their main body (`TheTreePuzzle.Grown`, about each one's foot: 1.27, 1.55, 1.23 times), their plinth arcs,
  button posts and lights moved out by as much; being slender they are 7 to 10 m across. The summit's pavilion is
  grown 1.25 times (its eave must keep inside 5.4 m of the gondola's top station). The tree is 19 m already.
- **Radios** (`winterwalk\Radios.cs`, 2026-11-29; the user: "permanent radios to planes, mantrips, and [trains] so that
  players can click them during travel and communicate with others ... and near the towers"; and "you don't need to use
  the SDK for anything in particular. It shouldn't even be the first choice if there is a better implementation in the
  original game or you can implement custom"). They are the game's own fixed radio, the set on every lookout's roof (a
  speaker and a microphone on a stand with a 10 m antenna; hold its switch to talk), copied by Winter Walk. The packs
  only mark the places with empty objects "Fixed Radio <where>" (not "Radio ...": Radio Silence has "Radio Hush" boxes): the front of each mantrip (opposite the stop button), a
  cabinet at each coach's front, before each seat of each plane ("Radio Plane N Front", "... Back"), beside each tower's
  button post ("Fixed Radio Tower <name>", whole, with its antenna). **A copy of a game object that talks over the network
  needs network ids of its own** (the game's "tickets": `PeckSwitch` and `TrackedPeckState` are `LobbyNetworking.ITicketed`,
  registered in `TicketOffice.tickets`; a copy carries its original's): before a copy wakes each gets a new one, from
  60000 up in the order of the marks' paths, skipping every id the game's own objects use (the same world and packs on
  every PC give the same ids; the SDK's copies take theirs from 1000 up), with `useTicket` and a `SeaShell.ShellReference`,
  then the office's entries are put right (as the SDK's `PuzzleButton` does). Save and culling parts are taken out.
  Ours are tuned to the walkie-talkies' channel (`RadioVoiceAssigner.roomName`); a vehicle's is trimmed (stand, antenna
  and broadcast light off, the microphone's colliders off since a collider moved with a vehicle shoves riders, half
  size, its speaker on the mark), all turned so the microphone faces the mark's +z. PlaneDriver holds the plane's course
  while its pilot talks on the front radio (they steer by looking). **The SDK's own Intercom Mic copies the ring room's
  radio, loaded only in a lobby of four:** in smaller walks every intercom of other puzzles was missing (Midnight
  Finale's microphones: "isn't loaded in this lobby" in the log); `Radios.Apply` gives the SDK the lookouts' radios as
  its first models. A vehicle's radio's click box is 2.5 times its trimmed switch (half size it was 12 cm: missed from a
  seat). Tests: `Radios.State`, `Last`, `Channel`, `Trim`; `tools\record\radiotest.py` sits the test player in each
  vehicle, aims at the radio, asks the reach, holds use; `towershots.py`. Tested alone on 2026-11-29: 25 radios (6
  mantrips, 4 coaches, 10 plane seats, 5 towers) on the channel `RadioA` (the walkie-talkies'), no id taken by anything
  else; from the front seat of a mantrip, the front row of a coach and both seats of a plane the reach finds the radio and
  holding use sends ("talking") while the other 24 report "hearing"; standing, a tower's radio the same. Not tested: a
  second player hearing it (the voice itself), a walkie-talkie hearing it, PlaneDriver holding course in flight.
- **Seated players reach what is in front of them** (`winterwalk\SeatReach.cs`, 2026-11-29): a seated player's camera is
  just behind their own seat's click box ("trigger", `Kit.SeatClick`) at its height, and the game's reach stopped at it
  8 cm from the eye and found nothing (one's own seat is not a target): from any seat of ours nothing ahead could be
  clicked, the mantrips' stop buttons and the coaches' throttles included (until then only pressed by the companion's
  `use?name=`, which skips the reach). While this PC's player sits in a PuzzleSeat (the game moves the player's body,
  `PlayerCharacter.kernal`, into the seat's "pose") that seat's box is switched off on this PC alone. Tested: from a
  mantrip's front seat the reach found "Mine Stop 1" and a press let the held mantrips go.
- **The railway** (`WinterIsleRail.cs`, built by the island's pack) is a network in `unity\Land\WinterIsle.railnet`
  (`LINE name closed|open`, `P x y z` every 4 m in running order, `S index name`). **Since release S (2026-11-29)** it
  is one double-track open line, "line", 948 m along the north lowland with three stations, Plaza (-856, -865, west of
  the plaza), North Shore and Northwest, and no summit spur (so no summit lift: `WinterIsleRail.HasSummitLine`, a line
  named "summit"; the gondola is the way up). A loop was planned, but the half-size island's lowland is a crescent
  crowded with puzzles: no train climbs round the mountain's south at 5 %, and a loop inside the crescent ran back
  through its own corridor. `tools\railnet\loop\route.py [land]` designs it from a height grid of the ground before
  benching (the trial's `halfR4.land`): platforms placed on level ground near where they are wanted, legs by Dijkstra over
  a 6 m grid, then the whole line faired (`fair`: L-BFGS on bending, even spacing, and penalties for the puzzles' sites
  and deep water; the platforms held straight by a bending limit, not by snapping) to curves of 93 m at the least, grades
  of 5 % at most; it writes the railnet and `Z:\Temp\claude\BigWalkMods\railnet\loop\plan.png`. Until then a
  single-track loop of nine stations round the old island and a double-track summit spur (`tools\railnet\graph\route.py`,
  `tools\railnet\spline\route.py`); without the network file the old single line (`unity\Land\WinterIsle.rail`, from
  `tools\railroute.py`) is built. The build sorts each line into ground (benched: island step 3c), tunnel (stone portals with hoods over the
  cut, `InCut`; wherever the ground over a tunnel is under 2 m above its roof across the whole bore, the ground is cut
  away there too and the stretch roofed as a stone snow gallery, `RailLine.Thin`: 488 m of it, since before that the
  mountain's ground stood in the bore and blocked trains) and trestle, lays the stations, about six trains on the loop and two on the spur (a locomotive and two
  coaches with eight `PuzzleSeat`s each, a throttle lever in every car), and writes `WinterIsle.railline` beside the
  Winter Walk plugin (`LINE`, `P`, `S`, `TRAIN`, `L` lamp lines). `winterwalk\TrainDriver.cs` runs them at 9 m/s (the
  game's train runs at 3), five minutes at each station, once "Train Plinth 1".."5" hold gourds. **Only the host
  decides:** it plans each train's moves (accelerate, run, brake to a stop) and publishes them through the pack's
  `RailControl` script (`unity\Assets\PuzzleScripts\RailControl.cs`, an SDK `SyncedString`); every PC places the cars
  from those plans and the network clock. A train never plans to stop closer than 70 m behind where the train ahead
  will stop (moving block), creeps up when held, and sets off at once when a player pushes a throttle lever (a
  `Button Sim` alone in its group, whose success calls `RailControl.Throttle`, which runs on the host). On the spur the
  locomotive is always downhill. For tests: `TrainDriver.ForceOpen`, `TestThrottle` (a train's number: as if its lever
  were pushed), `State`. The tower (a water tower) stands beside the Plaza station
  (`WinterIsleRail.TowerSpot`). The summit lift (a second `Chairlift` in the island's step 11b, a third
  `GondolaDriver` in Winter Walk) climbed from beyond the spur's buffers to the summit; it is built only with a
  "summit" line.
- **The airfield** (2026-11-29; the user: planes "near the bridge at an airstrip the players can unlock ... closer to
  the beginning of the mod", "a plane with a back propeller ... a two-seat compartment design and it just flies", "you
  can't currently see other players flying around"). `WinterIsleAirport.cs` (the island's pack) levels its ground: a
  190 m strip at (-530, -870) heading 70 degrees, its apron and hangar on the side away from Midnight Finale (60 m
  north), 120 m from the bridge's landing, found by a search of the height grid for little levelling near the
  landing clear of puzzles, rail, mine and water. It also builds the summit's airstrip deck (a place to land; no planes
  there now) and holds the plane's collider (`AddPusher`: an open pod with two seats one behind the other, a low straight
  wing, twin booms, a pusher propeller between them; 9.8 m long, 11 m across; since 2026-12-10 the drawn model is
  `Vehicles.Plane`, see "The vehicles' models"). The **Airfield** scenery pack
  (`AirfieldPuzzle.cs`) builds the strip's marks and lights, a three-bay hangar whose doors ("Airport Gates") open at the
  airport tower's five gourds (The Tree's tower at `TowerSpot`), a windsock, and five planes ("Planes/Plane Stand
  N/Model" with "Propeller", "Seat Front", "Seat Back": the game's own PuzzleSeats): three in the hangar, two on the
  apron from the start. Build order: WinterIsle, then Airfield and TheTree. `winterwalk\PlaneDriver.cs`: whoever sits
  in the front seat flies it from their own PC (forward on the stick is the throttle; a look off the nose turns it that
  way, since the seated view turns with the seat's yaw but not its pitch or roll, found by tilting a seat under a seated
  test player; looking up climbs, and on the strip it lifts off at 17 m/s); the back seat rides; jump stands up (in the
  air: falls). The plane is moved, not the players: the game carries everyone seated in it on every PC. The pilot's PC
  reports the pose ten times a second through the pack's `PlaneControl` script (`unity\Assets\PuzzleScripts\`, a
  `SyncedEvent` to the host, at most 30 a second a player); the host publishes every plane's pose as one `SyncedString`
  and flies the planes nobody flies (one left in the air comes down; one away from its stand with nobody within 30 m
  for 15 min goes back). Other PCs move their copy towards the last pose heard, carried on at its speed. A moving plane
  has no collider (one moved every frame shoves players); rays from its nose and wingtips stop it on what it would
  hit; a plane in the sea floats. Planes' seats are left out of the puzzle sleeper (it caches where each part was).
  Tests: `PlaneDriver.ForceOpen`, `TestBoard` / `TestBack` (sit in the nearest plane), `TestThrottle`, `TestYaw` (a
  heading), `TestPitch`, `TestGhost k` (the host draws plane k again 14 m to its right from the published poses alone,
  as another PC would), `State`, `Last`; `get?path=PlaneControl.Poses`; `tools\record\rec.py plane`. Until 2026-11-29:
  biplanes on the south-east shelf and the summit deck, boarded by walking up to the cockpit, flown by driving the
  pilot's own body with a copy of the plane hung round them that only their PC drew. `game actions` lists the game's
  input actions (Rewired) with their live values.
- **Cast Iron Pizza** (`CastIronPizzaPuzzle.cs`, a scenery pack; **since 2026-12-18 one of the summit's two restaurants**, and left out of builds with `-Restaurant LaCarreta`: see "The summit's restaurants are a build flag"): the user's own restaurant, from their photos and
  logo, on a terrace built out level from the summit over the south-west face (a stone bastion near the summit, a
  braced trestle further out), at about the real shop's proportions (9 x 14 m, one door, two windows). Coordinates in
  the code are the shop's own (x right looking out of the door, z out towards the summit). It is drawn in three room
  zones (dining warm, kitchen and hall cool), each with its own `BWM/Picture` material and renderer, a low room light
  and shading baked into vertex colours (`Occlusion`), plus real lamps: empty objects named
  `Room Light <n> <hex colour> <range> <intensity>` that `winterwalk\RoomLights.cs` turns into point lights within
  70 m of the camera. Pictures and surfaces (brick, oak, beadboard, steel, the signs, cats, chalkboards, ovens...) are
  one 4096 atlas with a normal map and gloss in alpha, `tools\pizzeria_art.py` (layout and each surface's real repeat
  size in `CastIronAtlas.json`); the user's logo (`tools\art\cast-iron-logo.png`) is also a decal centred on its
  lettering, `tools\pizzeria_logo.py`. Those PNGs are not committed: `bwm.ps1 build` regenerates them when a script is
  newer. Glass and the window's logo use `BWM/Picture` with `_AlphaMode` 1 (alpha is opacity, transparent queue).
  The outer walls stop 2 cm short of the rooms' wall planes: coplanar faces z-fight in the game. Seats at the bar,
  booths, tables and on the terrace; three skillet pizzas to carry. "Indoors Pizzeria" (an empty object sized to the
  shop) stops the snowfall inside (MineDriver). Vertex colours are read as linear: for a colour to look as written,
  use `new Color(...).linear` (the pizzeria's `B(r, g, b)` does). **Summit Disc Golf** (`SummitDiscGolfPuzzle.cs`)
  puts two carryable baskets and six frisbees on its terrace.
- **The island's knobs and a build of its ground alone** (release S, 2026-11-29: the user wants half the area). The
  box, ovals, peak, its height, `SteepRadius`, `SkiRadius`, the face's bearing and half-width, and the coast's margin on
  the box's west and south edges (`RimInset`, `RimWobble`, `RimFreq`) are static fields in `WinterIslePuzzle.cs`; the
  mountain's distances scale with them (`SkiK` along the face, except its top 150 m: `FaceAt`; `SteepK` on the steep
  sides; `HalfK` across the face). The knolls, coves and islets are drawn over the old box (`OldX0`..) and dropped
  outside the new one. The fields' defaults are release S's half-size island (`halfR4.json`, approved by the user on
  2026-11-29: "Go ahead :)"); at the old values the island built byte-identical to the old one. With `BWM_ISLE_KNOBS` naming a JSON `KnobFile`,
  `bwm.ps1 build WinterIsle -NoExport -NoPreview` shapes and levels the ground only, writes its height grid to `landOut`
  and stops (35 s). `tools\sites\shrinkplan.py <layout.json>` runs that and reports the area (what goes by region, used
  or not), walking distances from the plaza over 27-degree steps (the summit too) and draws both islands;
  `resite.py` finds sites for displaced puzzles; `shrinkdraw.py` draws the plan with the mine's legs and ride times.
  Layouts live in `Z:\Temp\claude\BigWalkMods\trial\`. The one built is `halfR4.json` (1.80 km2 in the trial, 1.78 as
  built; the artifact "Half-Size Winter Isle", from `shots\shrink-site\`). A smaller mountain loses its way up
  easily: a steep radius under 460 m, a narrower face or a peak moved a little lost it in trials. Its mine sketch was
  not buildable as drawn (the cavern's way down spans 77 m to `MineTarget`, not the 313 m it showed; the plaza's station
  sat in the east lowland, which the mine cannot leave but by the neck), so the mine's stations were set again by hand.
- **Where puzzles go:** `tools\sites\sitecheck.py` checks a layout (`{"sites": {"Name": [x, z]}}`) against
  everything the island has (railway bench and track, pistes, airport, lifts, lake, plaza, coast, other sites 70 m apart,
  how much levelling) with the island's geometry ported exactly (`islegeom.py`); `--current` checks today's sites,
  `--map` draws where free ground is. **Both are the island before release S** (the old box, peak and radii, none of
  the knobs' scaling): on the half-size island use the trial build (`shrinkplan.py`, `resite.py`) or the island's own
  build and its `.land` instead. (`tools\trailer\plan.py`'s fly-over was moved to the new island on 2026-11-29, with its own constants.) A site on a slope is cut in as a terrace (the blend round its flat is
  clamp(1.5 x drop, 10, 36) m; run the checker with `--set cut_fail=18 --set ring_fail=24` for terraces). The puzzles
  were spread out from the plaza on 2026-11-21 (four stay there as the hub); `WinterIslePuzzle.FormerSites` keeps their
  old places as coast guards, so the coast (and the railway beside it) did not move. Every island puzzle has a FixedSite.
- **Dinosaurs** (`DinosaursPuzzle.cs`, a scenery pack; `winterwalk\DinoDriver.cs`; `unity\Assets\PuzzleScripts\DinoControl.cs`):
  eight friendly dinosaurs (long-necks, plated, horned; Christmas hats and scarves) wander round homes (`Homes`) at every
  hour (the user, 2026-11-29: "fix the dinosaurs and make them appear at all times of day"; players could not find
  them: they came out only from 19 h to 6 h, on homes spread over the far shelves and woods). The homes are now on open
  lowland within 900 m of the plaza (above the lake, south of the plaza, the hamlet's meadow, the lodge, the east
  lowland's station), each 45 m or more from water and 70 m from the airfield; a waypoint counts only if the straight walk from it back home stays on land
  (`LandTo`: the first homes stood on the lake's shore and the sea floor, and a long-neck walked 9 m under the sea). All
  eight seen by day on 2026-11-29; at midnight the game's night shows nothing unlit, them included.
  `NightFrom` 0 and `NightTo` 24 keep them out; a narrower window brings the old night-only behaviour back. Each PC
  measures its own player's noise (voice loudness from the game's lips, x3 through a megaphone; sprinting, jumping,
  waving, a cowbell) and reports it to the host through DinoControl; past `Threshold` of heard noise (fading to 40 m,
  settling with time) a dinosaur chases the noisiest player at 95 % of the game's sprint speed (`tunings.forwardSprintSpeed`,
  3.5 m/s). The caught player's own PC drops everything (hand and pockets) and wakes them at the last tower they came near
  (The Tree's, the mine's, airport's, train's or summit's button post); flying, skiing fast, jetpacking or a ghost is out
  of reach. Calm walks come from the network clock and the walk's seed (nothing sent); chases are the host's orders. Tests: `DinoDriver.TestNoise`
  (noise a second), `Peaceful`, `State`, `Last`, `LastReport`, `ChaseSpeed`. Sitting is not
  counted as out of reach: the game reports a teleported test player as sitting.
- **Riding the dinosaurs** (`winterwalk\DinoDriver.Ride.cs`, 2026-12-10; the user: "make the wild dinosaurs rideable by
  players who sneak up to them and use the action button"). **Sneaking:** each PC judges its own player against every calm
  dinosaur (wandering, walking home, or left after a ride) from what every PC knows: its place and heading, and this
  player's crouch (`croucher.localTrueCrouchness`; **the game's crouch is a toggle**: a second `press?action=crouch`
  stands the test player up), speed (from where they are: the body's velocity reads 0 while the game walks it) and noise.
  It notices a player it can see (within `SeeCone` 65 degrees of its heading, `SeeRange` 18 m upright, `SeeCrouched` 5 m
  crouched, half while it grazes; one ray from its head, anything solid hides), footsteps (upright and moving within
  `StepRange` 9 m, running `RunRange` 16), a jump within 20 m and the measured noise; at an alert of 1 it snorts and shies
  away from that player for `ShySeconds` 4 (mode 6, the host's order "startle") and they cannot mount it for `WarySeconds`
  8. At half alert it lifts its head and looks their way (on their PC only). **Mounting:** use (Rewired, `UseHeld` of the
  missiles) looking at it within `MountReach` 3.4 m (the camera's ray against its parts' boxes; the body's box reaches 2.5 m
  below its feet, since from lower ground behind it a crouched camera is below them) sits the player in its "Saddle" (one
  of the game's seats in the carousel pony's pose, a click box of 2 cm inside the body, switched off) by the game's own
  `CmdEnterPose` (`PlaneDriver.EnterPose`); with a light gun or the hookshot in hand too (2026-12-12, the user: "There's no
  way to click on the dinosaurs to ride them currently": until then a held gun or hookshot refused the mount, and in their
  walk every press fired the gun, 13 shots at a long-neck from as near as 2.3 m): use point blank at a calm dinosaur mounts it
  and fires nothing. The host takes a bolt whose first hit is a calm dinosaur within `MountReach` + 0.3 m, or one from a
  rider whose ride is under 1.5 s old (the press often reaches the host as a bolt once the rider sits), as the mount's own
  press (`FireCrossbow`: no shot, no reload); the hookshot does not fire while `DinoDriver.MountAimedNow()`. Not while
  falling (the game does not seat a falling player). **Open from the start, no tower** (the user, 2026-12-10: "Riding the dinosaurs can be
  available by default, ungated"; release 9c2b244 and 5ff95ba had it wait for The Tree's tower).
  The seat is on the long-neck's shoulders behind the neck, ahead of the plated one's plates (it has five, not seven), in
  the horned one's middle (`DinosaursPuzzle.RideSeat`, `RideUp` 0.2: looked at from outside on all three).
  **Riding** (mode 5): the rider's PC walks it, the move stick forward to `Top` (long-neck 5.5 m/s, plated 5, horned
  7.5), back stops it, **A/D (the stick's sideways axis) turns it** at `RideTurn` 75 degrees a second; the rider looks round
  freely (steering by the view, as the planes do, made it circle: a seated view turns with the seat). Rays ahead of its
  body (dinosaurs have no colliders) stop it at trunks, rocks and walls; it steps round them, or along a shore, if one side
  is clear, and stops at water (ground under 1.2 m) and slopes over 40 degrees up or 50 down. The rider's PC reports
  "rpose" ten times a second through DinoControl's reports; the host publishes it in the orders (each entry now carries a
  heading, field 9; `OrdersCheck` "the dinosaurs"); the host also takes whoever sits in a saddle as its rider. The rider is
  out of reach of the other dinosaurs. **Off:** jump; the player is set down beside it (the clear side) with no fall
  daze, and nothing is noticed for 4 s (the dismount jump startled it). **A seated player is not "sitting" to the game**
  (`sitter.isSittingLocal` is false in a pose seat): Unstuck and the debug log's floating check now also ask
  `poser.currentPose` (a rider holding forward against a trunk was otherwise "stuck" and would have been teleported). A stunned (light gun) or knocked-out (monster)
  dinosaur throws its rider; a rider's own light gun passes its dinosaur. After a ride it walks home if its calm path is
  within 80 m and the way is dry; otherwise it stays where it was left, grazing and still rideable (mode 7), until nobody
  is within `LeftNobody` 70 m of it or its home, then it is home again. Sounds: "Dino Sounds" in the pack (the fight
  club's snort and bellow), a snort when one shies, a bellow when one is mounted (measured: ambience -38 dB, bellow -25 at
  its peak, snort -21 at 0.3 so `SnortLevel` 0.2). The sleeper leaves the saddles alone (`PuzzleSleep.OnAPlane`). Tests:
  `DinoDriver.TestRide` k, `TestIdle` k (host: stands where it is; it goes home at once if nobody is within 70 m),
  `TestStun` k, `TestRideStick`, `TestRideYaw`, `RideOff`; `RideState`, `RideLast`, `SneakState`, `Alert`;
  `get?path=DinoControl.Orders`. Tested alone on 2026-12-10: crept up crouched behind a grazing long-neck with the game's
  crouch, move and use and got on (alert 0 all the way); upright it was seen at 12.5 m and heard at 6 m; ridden with the real stick (5.3 m/s, A/D turning, a look
  aside no longer turning it), 120 m through the lowland woods in 24 s stepping round a trunk, stopped by firs; off with
  jump beside it, not dazed; thrown by a stun; left 130 m from home it stayed, and went home once the test player was
  gone; use with a light gun in hand fired it (and stunned the dinosaur) without mounting; a rider stopped at the lake's
  edge holding forward 5 s left Unstuck "watching". Not tested: a second player (a friend riding, as the host and other PCs see it), the snort and bellow heard.
- **Skinned creatures and their rig** (2026-12-10; the user: "significant visual upgrades for all generated models for
  dinosaurs, monsters, planes, buildings, and so forth. Give the animals fluid animations for walking around and
  interacting"). The dinosaurs and the fight club's fighters were rigid blobs turned at pivots; now each is one skinned
  body (`SkinnedMeshRenderer`, proven first with a six-bone column in the Dinosaurs pack: it loads from a pack and bends,
  four bones a vertex on Very High, one on Low). **The kit** (`unity\Assets\Editor\Bwm\Creature.cs`): bones made unturned
  (an eyelid's turned to its eye), shapes as chains of points with an ellipse at each, each point bound to a bone, merged
  into one signed distance field by smooth unions (a neck flows into the shoulders) and taken out by surface nets on a fine
  grid sampled only near the skin (a coarse pass finds it; the field never overstates a distance, so no holes); weights
  from the shapes nearest each vertex (up to four bones), colour from their paint functions, crease shading from the field
  baked into the colour; details (eyes with an upper lid on its own bone, nails, horns, plates, a frill, a hat, a scarf) as
  smooth meshes bound to one bone (`Creature.Ellipsoid`, `Tube`, `Slab` with a `cup`, `SQuad` turns a quad to face its
  normals); hit boxes "Hit ..." (empties whose scale is the box). `Preview.CloseUps` (with `$env:BWM_CLOSEUPS = '1'` for
  the build) renders a model from five sides into `previews\<name>-close-*.png`: iterate shapes there, not in the game.
  **The dinosaurs** (`DinosaursPuzzle.Bodies.cs`, `BuildDino`): the old sizes (seats, fight spacing and walks were tuned
  to them), 19-23 thousand vertices each at grids of 8 cm (long-neck) and 6.5 cm; countershaded only underneath (with the
  change over the flanks they looked washed out), blotches and speckle from `Creature.Noise`; the long-neck a hat and scarf,
  the plated one plates (none over the shoulders where a rider sits, on a wild one) and tail spikes, the three-horned a
  cupped frill with knobs and eye-spots, brows, cheek spikes, horns and a hooked beak (no scarf: it stood over its head like
  a halo). The fighters are the same bodies, 1.2 times, with a cloth of the team's colour over the back (gold at its edge).
  **The rig** (`winterwalk\CreatureRig.cs`, `QuadRig`): System.Numerics maths (every UnityEngine method a plugin calls is a
  call into the game), Unity types only to read and set transforms. A gait whose phase runs with distance, a walk blending
  into a trot with speed, each foot planted while down (it moves back under the body by stride x duty: until a fix the
  whole stride, and the feet slid and splayed), swung forward in an arc; two-bone IK to the ankle, the knee bent the way it
  is at rest, the ground under each foot by one ray (layer 10) within `NearM` 45 m of the camera, every 4th frame beyond
  `FarM` 160; a bob, a sway, the slope's tilt, a rear about the hips, the spine bending into turns, breathing; the neck
  turning to a look target with more towards the head (the head first, the base following) and stooping to graze with most
  at the base (a long neck reaches the ground only from the shoulders); the tail waving with lag; the jaw chewing, a
  bellow; blinks; lying down, a stun's stagger, a shake, out cold. `QuadRig.Off`; `DinoDriver.RigWatch` k and `RigInfo`.
  **What the dinosaurs do** (`DinoDriver.Behave`, Ride.cs): a stop on its walk is a look round, grazing and a look round
  again (one stop in five long enough: lying down; now and then a shake first), chosen by its segment's hash so every PC
  agrees; calm ones look at a player within 11 m (the one creeping up, on that PC, once half noticed) or at another dinosaur
  within 9 m; a chase looks at its prey with the jaw snapping, a startle rears and bellows, a ridden one looks into its
  turns, a left one grazes and after 45 s lies down. The saddle follows the spine. Light guns and a rider's aim test the hit
  boxes: **their scale must go into the ray** (`InverseTransformVector`, and the hit distance back into metres): with the
  direction only rotated the beam missed a lying long-neck it passed through. `FightClub` drives the fighters' rigs from the
  bout's pose (pace from position, rear, swipe, nod, tail; out cold when knocked over). Filming: `tools\record\dinos.py <k>
  [frames] [side|front|back|orbit] [ride] [strip] [stick=] [act=]` (`strip` sets it down on the airfield's strip:
  `DinoDriver.TestPlace` k with `TestPlaceX/Z/Yaw`; `act` forces a behaviour: `TestActDino`, `TestAct`). Tested alone on
  2026-12-10: walk, trot, grazing, lying, a bout filmed (`Z:\Temp\claude\BigWalkMods\fc\fc_rig.mp4`), a crouched sneak-mount,
  a ride, a light-gun hit; 135.9 fps beside a dinosaur at Very High against 135.6 with the rig off.
  **The monster and Mothra** are skinned bodies of the same kit since that evening (`DinosaursPuzzle.Monster.cs`, `.Moth.cs`):
  their bones keep the names, pivots and (unturned) frames of the old rigid parts, so DinoDriver's poses mean what they did, and
  the new joints are moved too (his Tail 4 and 5, forearms, hands and feet kept flat through the stride; her abdomen in four,
  each leg's hip, knee and foot, the antennae, each wing's middle and tip lagging the stroke). Wing membranes are
  `Creature.DetailWeighted` meshes (`WQuad`, `Blend2`: each corner weighted along the wing's bones), so a wing bends as it
  beats. Hit boxes ("Hit ...", "Head" in the name a head) replace the parts' mesh bounds: `CollectBoxes`, `BoxHit` (metres).
  Mothra's lesser eyespot is "Glow 2" on the wing's bone, the great one "Glow" on its middle; her hind wings sit 1 m lower so
  the fore wings lie over them. The kit's field takes a shape's box distance as its distance only beyond the widest blend
  (`farCut`): within it the smooth union dipped below zero in the air (specks under his coat). He is 51k vertices at a 0.32 m
  grid, she 72k at 0.18 (her wings 56 x 22 a side, colours faded across each band: hard steps came out as blocks). Close-ups
  frame tighter and take a "Head" bone for the head shot. Tested alone on 2026-12-10: his walk filmed
  (`videos\monster_walk.mp4`), a fight filmed with her wings bending and catching his fire (`videos\moth_close.mp4`), a test
  missile through the hit boxes into each (him 137 m, her 98 m), his flight (`videos\mon_fly.mp4`) and both defeats (stills
  `shots\mon-die*.png`, `moth-die*.png`); 127.9 fps at Very High with both in view (her whole, him half behind a fir, frozen by
  `TestClockRate`) against 127.9 with both switched off. His paint fades between shapes over `PaintSoft` 0.3 m (a creature's
  paint otherwise fades as wide as its blend: his coat's red ran a metre into the tail); the weights keep the blend's width.
- **The vehicles' models** (2026-12-10, the same request): `unity\Assets\Editor\Puzzles\Vehicles.cs` (the plane) and
  `Vehicles.Island.cs` (the mantrip, the locomotive and coach, the gondola cabin, the lift chair) draw each vehicle in detail
  with `Bwm.Shapes` (`unity\Assets\Editor\Bwm\Shapes.cs`: `Surface` P(u, v) with its own normals, `Bevel` chamfered boxes,
  `Cyl`, `Torus`, `Disc`, `Wheel` with spokes, `Foil` aerofoils with rounded tips; colours keep their alpha, the snow's mask,
  so shade with `Shapes.Shade`, never `Color * k`). **The old blocky model of each stays as its collider** ("Plane Collider
  n", "Train Locomotive Collider", "Train Coach Collider", "Gondola Cabin Collider", "<lift> Chair Collider"; the mantrips
  keep their boxes), so every seat, deck, throttle, stop button and radio mark is where it was: change a vehicle's look in
  Vehicles, its solid parts in the old builders. The plane: an open pod with a bullet nose, padded coaming, instrument panel,
  stick and curved windscreen, the cowling rising to the shaft, tapered wings with a holly roundel and nav lights, twin booms
  to an H tail, spatted wheels, the missile tubes, a two-bladed wooden propeller with brass tips. The locomotive: banded
  boiler, smokebox with a wreath round the star, flared chimney, dome, bell, outside cylinders, spoked driving wheels and
  rods, a cab with windows, a pilot. The coach: panelled sides, brass posts, slatted benches, an arched roof with a
  scalloped valance and a garland. Close-ups: `Preview.CloseUpsAloft` (lifts a vehicle parked in a tunnel or station 400 m
  first). Building the island again for its vehicles left every file it writes beside the plugin byte-identical (so the
  dressing check's cache held). Tested alone that day: each in the game by day, a hangar plane taxied out, off the strip and
  climbing at 34 m/s, a train ridden standing in a coach for 456 m (never off its floor), a mantrip's stop button held and
  released the mantrips.
- **The buildings' models** (2026-12-11, the same request): the cabins (above, "Every house can be walked into") and
  `unity\Assets\Editor\Puzzles\Buildings.cs`: the hangar (ribbed walls on a concrete plinth, high windows, hazard-banded door
  posts, the doors' track, an emblem board under a great wreath, a seamed roof with fascias, a ridge cap, gutters, downpipes
  and icicles; inside three steel portal frames, purlins, high-bay lamps at the night lamps' markers, and along the back wall
  behind the planes' tails a workbench, a tool chest, drums, crates, a spare propeller and a small tree), its doors (ribbed
  panels, a row of windows, wreaths; still "Airport Gates"), the windsock, and the four gourd towers: the airport's (steel
  tube legs X-braced in three storeys, a ladder, a balcony with a railing strung with bulbs, a mullioned cab, a hipped roof,
  a caged beacon, a wreath), the mine's headframe (strapped timber legs, X-braces, a plank deck and railing, the sheave wheel
  on its bearings under a gabled cap, a rope down to a cage, a lantern), the water tower (a tank of staves and hoops, a curved
  ribbed roof with bulbs round its eave, a spout with its counterweight, ladders, tie rods) and the summit's pavilion
  (candy-striped columns with gilded bases and capitals, a curved red roof with gold ribs, a scalloped valance with bulbs);
  The Tree's presents and the jetpacks' opened presents have bows. **The old blocky model of each stays as its collider**
  ("Airfield Hangar Collider", "Airport Gates Collider", "Airfield Windsock Collider", "Airport/Mine/Train Tower Collider",
  "Summit Pavilion Collider", "Jetpack Presents Collider"), grown as the old was; the towers' new bulbs and lamps are their
  own glow pieces ("... Lights", "Mine Tower Lamp"). `Preview.Shot` takes one picture from a given place (with BWM_CLOSEUPS);
  the Airfield's build shoots the hangar lifted 400 m clear of the editor's map. Looked at in the game by day (the hangar
  inside too, with its doors open); not measured for frame rate. **The lifts, the railway's stations, the covered bridge
  and Island Gear** (the same day, second part): `Buildings.Island.cs` (the island's pack: `GondolaStation`,
  `GondolaPylon`, `LiftStation`, `LiftTower`, `Cable`, `RailShelter`, and in `WinterIslePuzzle.cs` / `WinterIsleRail.cs`
  the bridge's boards, lattice, shingles, piers and portals and the platforms' copings, buffers and posts) and
  `Buildings.Gear.cs` (Island Gear: `GearStand` a market stall with a striped awning, `FireworkPostLook`, `GearPostLook`,
  `Star`, `Banner`, `LanternFrame`). Colliders: "Gondola Collider", "Ski Lift Collider", "Rail Platforms Collider",
  "Covered Bridge Collider", "Covered Bridge Roof Collider" (collider only), "<stand or post name> Collider". Every
  file the island writes beside the plugin and every SDK part's place stayed as they were (the island's files compared
  before and after). Looked at in the game by day; the mine's bore audit clean after the moved houses. **Every site's
  shared pieces** (the same day, third part): `Buildings.Site.cs`, through `IsleKit.Drawn` (look plus the old model as
  "<name> Collider"): the start corner's post (footing, red and gold bands; capped where no how-to frame carries it on),
  the how-to frame (posts, boarded backing, a gold frame just outside the picture, a header with a garland, a little tin
  roof with icicles), `BoardOnPosts` and the teleporter booths on it (chamfered posts on stone footings, the face flat
  where it was with battens behind, rails over and under it, a garland, a little roof) and the blindfold's post. **No
  relief is drawn over a face that carries parts** (lamps, displays, buttons, the painted pictures): frames stand outside
  its edges. Every island puzzle was built again for them. **The puzzles' own huts** (begun the same day):
  `Buildings.Huts.cs` (`LogFace`: log courses over an outer face, with gaps for openings; `OpeningFrame`, `Shutters`,
  `Chimney`) drew Santa's List's Long Hall and Stocking Sort's Parlour by hand (pieces "Long Hall Dressing", "Parlour
  Dressing"; Stocking Sort's eaves lights moved out to z -3.84, in front of the logs). **Every other puzzle's buildings
  are drawn by hand** (the user, 2026-12-11: "Craft the buildings by hand"; until then one rule dressed them,
  `Buildings.Dress.cs`, which is kept for its drawing helpers and off: `PuzzleDef.DressBuildings` false). Each puzzle
  overrides `PuzzleDef.DrawBuildings(b, h)` (called by `Cli.BuildOne` after `Build`) and names its faces with
  `Buildings.Hand` (`unity\Assets\Editor\Puzzles\Buildings.Hand.cs`): `h.Frame(origin, yaw)` (a turned frame for a turned
  building), a face by its axis and the plane's coordinate (`'x'`: the plane x = face, looking +x or -x by `sign`; `'z'`
  likewise), its run a0..a1, heights y0..y1 and gaps (from, to, y0, y1) for doorways and windows, in `Logs`, `Boards`,
  `Timbers` (half-timbering), `Stones`, `SnowBlocks`; and `Trim`, `Shutters`, `Wreath`, `Garland`, `Gable`, `Chimney`,
  `Fascia`, `Doors`; `Boxes` / `BoxesByColour` dress the boxes a puzzle laid while `Kit.Recording` was on (mazes, snow
  walls, forts: a style for the puzzle's own walls, not a face-by-face design); `Flush(name, group)` puts a building in a
  lobby group's dressing. All drawn, no colliders ("Buildings Dressing"). **Whatever else of the puzzle's stands within a
  face's depth in front of it** (any other renderer under the root not 7 m across both ways) cuts a gap round itself, and
  a gap that takes over a fifth of a face is logged with its part's name. **Each face is checked for open air behind
  it** (`Behind`: rays from 0.4 m outside it every 0.5 m, inward 0.8 m; a face with over a tenth of its points open is a
  warning naming where): the first version drew every face looking -x or -z on the opposite wall, inside the building,
  and only the +x and +z walls showed (a sign in `Face`). The build's line: "buildings drawn by hand: N faces, gaps, pieces;
  rays behind its faces met nothing". `h.WallDetails(boxes, ...)` gives the walls a puzzle laid as boxes their
  kind's details: snow and ice a rounded coping of packed snow (`coping` false under a roof: Sleigh Run) and bigger blocks
  at their ends, logs a round post at each end and a capping log, boards posts every 1.8 m with caps, a top rail and a
  kick board, stone a capstone course (Sleigh Run, Whiteout Maze, Blizzard Walk, Snow Bridge, Bauble Hunt). **A building
  in a lobby group has its dressing flushed into that group** (`h.Flush(name, group)`): Radio Silence's Lookout cabin is the
  "Four" lobby's and its dressing, drawn with the rest, stood as a log cabin with no walls in it in smaller lobbies; `find?name=Dressing`
  lists every dressing piece with its group and whether it is on. With the drawn buildings switched off the frame rate is
  the same (the plaza's w1, Sleigh Run, Whiteout Maze, Bauble Hunt, Very High). On 2026-12-11 every island puzzle was looked at from four sides by day and two at
  midnight (`tools\review\handshots.py`: contact sheets into `Z:\Temp\claude\BigWalkMods\hand\`), and every one starts, stops and wins.
  **The gear players carry** (`ItemModels.cs`): skis (sidecut, turned tips, a stripe,
  toe and heel pieces, brakes), the snowboard (highbacks, straps), the hookshot (rings, collar, wooden grip, trigger, a
  reel of line, a flared emitter and lens, a three-pronged claw), the disc golf basket (wire tray, chains in links, a
  yellow band) and the discs, each at the old model's size, pivot and facing; the ski stands are trestle tables over
  their old blocks ("Gear Racks Collider"). Locked gear is hidden on the test save: `Unlocks.ForceAll` to look at it.
  Advent Trail's post boxes are red pillar boxes (`Buildings.PostBoxLook`; the old blocks their collider). With all 23
  dressings on or off the plaza's viewpoint w1 read the same (110.7 against 110.6 fps, 108.7 against 108.9).
- **The Dino Fight Club** (release S, reworked 2026-12-10; the user: "re-work the fight club so that the dinosaurs have
  actually combat animations, damage indicators, and interact in a semi-realistic fashion rather than just ramming into each
  other repeatedly. You can make the arena bigger, and make the betting more intuitive with actual rewards i.e. items, and if
  a player wins three times in a row, they get a gourd!"; it is an easter egg, kept out of the trailer). **A puzzle pack of its
  own** (`FightClubPuzzle.cs`, `Underground`, `FixedHeight` the hall's floor; it was part of the Dinosaurs pack until then), so
  that it holds a gourd: one more summit plinth (the summit shows 11 on the test save), which moves the hookshot's half-summit
  and the jetpacks' every-tower gates by one. In the mine's hall on the bearing furthest from where the line comes in (read
  from `WinterIsle.mineline`: **build WinterIsle before FightClub**); the root is the arena's middle (19.8 m from the hall's),
  turned so local +z looks at the hall's middle and +x runs from Red's end to Blue's. An oval ring 24 x 9.6 m (it was 11 m
  round), Red Horn (three-horned) and Blue Plates (plated, spiked tail) at 1.2 times their old size; a bet post beyond each end
  (a podium with a big button, the name board, four pips, a gold lamp, a prize tray); the scoreboard behind the ring (life bars
  and numbers, each fighter's form as one to five pips, twelve clock lamps for the betting time, three gold streak lamps, the
  green and red lamps); the prize wall (13 of the game's tools, "Fight Club Gear n", and six golden "Fight Trophy n"); the start
  corner with the gourd's vice and the rules board (`howto.json`, read on use: no words in the world). The build fails if
  anything comes within 14.2 m of the hall's middle below 3.2 m (the mantrips' ring is at 12 m) or through the hall's wall.
  `winterwalk\FightClub.cs` runs a fight every minute of the network clock, the same on every PC with nothing sent: the whole
  bout is made from the minute's number (`Make`: forms, the winner weighted by them, then exchanges of a circling for position
  and one attack each: Red charges, gores or locks horns and shoves; Blue swipes its tail side-on, spins its tail round or
  butts; each hits, is blocked or dodged, a hit throws the other back (against the fence too) or now and then knocks it down;
  the winner's last blow knocks the loser out by about 52 s). Bets 0-30 s, the bell, the walk out 30-32, the fight, the
  victory and three bells, at 55.5 s the loser gets up and both walk home by 60. Each fighter's pose is segments (position,
  yaw, a kind of move with its own head, tail, leg, roll and rear) blended over 0.18 s; life bars over them turned to the
  camera, a number jumps off every hit (seven-segment digits from the pack, copied), sparks and sand fly, sounds
  (`tools\fightsound.py`: bell, thud, clash, whoosh, bellow, snort, chime, fanfare; levels `FightClub.BellLevel` etc.).
  **Betting:** use on a button while bets are open (the camera's ray against "Fight Bet Red/Blue" within `BetReach` 3.2 m;
  the other button changes the bet); the PC tells the host through the pack's `FightClubControl` ("bet <netId> <minute>
  <side>"), the host publishes "C1|minute|red|blue|streaks|awards|won" (OrdersCheck reads it back), every PC lights the pips,
  its own player's ring and streak lamps. At 54 s every backer of the winner gets a tool (or a trophy if none is left) sent to
  their feet (within `NearPrize` 45 m, else the post's tray) with a chime; three right in a row (a wrong bet ends a streak,
  sitting out does not) wins the puzzle with a fanfare (the gourd's vice opens; `FightClubControl.Award`, the first time in a
  save) and later streaks a golden trophy. Streaks last for the walk. Tests: `FightClub.Shift`, `TestBet` 0/1, `TestStreak` n,
  `TestPrize` 0/1/2 (host), `Upcoming`, `State`, `Last`, `Prizes`, `TestMeter`/`Meter`; `tools\record\fightclub.py bet [lose] |
  gourd | film` (presses the real button, moves the clock to the prize; films a minute at 24 fps of game time with sheets).
  Tested alone on 2026-12-10 (`Z:\Temp\claude\BigWalkMods\fc\fc2.mp4`): a real press on each post, a tool sent beside the
  player, the gourd's vice opened by a third right bet, 161 fps beside a fight. **The "BWM Test" save has the club won since
  then**, so `fightclub.py gourd` there gives a trophy, not the gourd (not a fault). Prizes go back to the wall only once
  nobody is within DiscGolf's 30 m for 30 s, so a crowd at the ring can empty it. The bouts mix in the walk's seed (below):
  without it every walk played the same bouts in the same order, the network clock starting at 0 with each host. Not tested:
  two players betting, a joiner's bet reaching the host, the rules board read with use at this site; the sounds were set by
  meter, not heard.
- **The walk's seed** (`winterwalk\Session.cs`, 2026-12-10; the user: "update it so that all random effects are reseeded
  whenever a host starts a new session"). What every PC works out alike from the network clock, with nothing sent, repeated
  every walk, since that clock starts at 0 with each host: the fight club's bouts, the dinosaurs' calm walks (waypoints and
  each one's phase), the blizzards. The host now picks a seed once the walk's packs are built (The Tree pack's link,
  `SharedIds.cs` in PuzzleScripts: a "session seed" SyncedString and a `Generation` that counts up each time the pack is built,
  so a second walk in one game run gets a new seed) and publishes it; joiners hear it with the puzzles' state during their
  start-up fade (with 0 until then; `Session.Generation` counts up on any change and caches made with the old seed are
  dropped). Drivers mix it in with `Session.Mix(salt)`. Effects one PC decides alone already used unseeded randomness (the
  monster's and Mothra's plans, the crystal cavern's order, visual flicker); the puzzles' deals now use `BwmRandom` (seeded
  from a GUID and the clock at each game start) instead of `UnityEngine.Random`, whose seed is the game's; the hookshot beam's
  flicker lost its fixed seed (2026). Spatial hashes stay fixed (which bough lets go first, the spray's pulses, a track's
  unevenness): they belong to places, not to a walk. Tested on 2026-12-10 over three game starts: three seeds, minute 0's
  bout different each time, two dinosaurs 20 to 50 m apart at the same clock time, the count, lights-out and seek puzzles
  dealing through `BwmRandom`. Not tested: a joiner receiving the seed (it rides the same synced values as the tower gates).
  Tests: `Session.State`, `Seed`, `TestReseed` (host).
- **The monster** (2026-12-07; the user: "a gigantic (~40m tall), Godzilla esque creature that roams the winter isle,
  breathing fire, lighting trees aflame, melting snow ... approach the island from the water on the far side of the
  mountain ... mostly confined to the lowlands. This monster can defeat dinosaurs and damage players similarly to other
  dinosaurs. HE can be defeated, but has significant HP and would take a group of players concentrated effort"). Built
  by the Dinosaurs pack (`DinosaursPuzzle.Monster.cs`: "Monster" with "Plates Glow" and one skinned body on bones, Body >
  Neck > Head > Jaw, Tail 1..5, Leg > Shin > Foot, Arm > Forearm > Hand, Wing > Wing Mid > Wing Tip, no colliders; "Monster Store" holds the "Monster Fire" quad on `BWM/Fire` and the
  "Burnt Tree" snag) and run by `winterwalk\DinoDriver.Monster.cs`. **Only the host decides**, and publishes one line
  of orders through `DinoControl.PublishMonster` (a `SyncedString`: phase, the walk's segment and its start on the
  network clock, the fire's time, target and sweep, life, the last 36 burns); every PC places and animates it from
  that. It comes `MonsterFirstMinutes` 6 into a walk (and `MonsterReturnMinutes` 20 after a defeat), rises from the
  sea at -2700, -1450 west of the mountain, wades round the north-west coast (`Approach`) and comes ashore on the beach at the north
  lowland's west end (-1790, -812; until 2026-12-07 the way in ended at -2010, -820, 200 m out at sea), then walks at 4.5 m/s between random lowland points (`SnowClimate.RandomLand`: under 50 m, never
  over 75 m or on steep ground), or towards a player on the island, and for a while towards whoever shot it last. Every 9 to 22 s it stops, its back plates glow for
  2.4 s and it breathes fire for 3.2 s at a player 12 to 95 m off or the ground ahead. The fire: `MonsterFire.cs`
  (particles in plain arrays drawn instanced, as SnowSpray; see "The fire's look" below), `Dresser.Fire.cs` (firs and trees
  within 13 m burn for 26 s, are swapped for a charred snag after 9 s and grow back after 12 min; trees under its feet
  are flattened), `SnowClimate.Scorch` (the cover textures bare and wet there for 9 min, fading back), footprints by
  `SnowTrails.Pit`. A dinosaur within 11 m of it or in the fire is knocked out (`Dino.mode` 4: lies on its side for
  `KnockSeconds` 60, then walks home). A player in the fire and not under a roof (`MineDriver.Sheltered`), or under
  its feet, is caught as by a dinosaur (drops everything, wakes at the last tower). **Players fight it with the
  crossbows** (by The Tree): a bolt within 150 m takes 1 of `MonsterMaxHP` 600, 3 in the head (the ray against each
  part's bounds, `MonsterBolt`); a life bar hangs over it for 25 s after a hit; unhit for 20 s it heals 2 a second, so
  one player cannot wear it down (a crossbow reloads in 1.25 s: four players firing steadily need about three minutes).
  At 0 it falls on its side, lies 42 s and is gone. Config `Monster` (General) switches it off for a host. Tests (host):
  `DinoDriver.MonsterTestArrive` (from the sea now), `MonsterTestAshore` (on the lowland now), `MonsterTestFire`,
  `MonsterTestHit` n, `MonsterTestGotoX` and `Z` (walks there), `MonsterOff`; `MonsterState`, `MonsterLast`,
  `MonsterHP`; `MonsterFire.State`, `Off`; `Dresser.FireState`. Tested alone on 2026-12-07 (`shots\monster-*.png`):
  rising from the sea, walking, fire by day and at midnight, trees alight then snags, scorched snow, footprints, a
  dinosaur knocked out, the test player caught by the fire three times, a real crossbow bolt (life 599) and the bar,
  a defeat by `MonsterTestHit` and the wait for its return; 145 fps beside it with seven trees alight against 149
  with it off. Not tested: a second player (the orders and burns as a friend sees them, a joiner mid-fight), being
  trodden on, a head shot. Only its fire makes a sound (below): no roar, no footfalls.
- **The fire's look** (2026-12-07; the user, of the first trailer's stills: "the fire effect lacks sufficient detail ...
  it should be a glorious, detailed blaze that looks like a focused bonfire"). Until then every particle was a soft
  round puff of one colour added to what was behind it: by day, over snow, the breath was a white cloud. Now `BWM/Fire`
  cuts each flame as a tongue out of scrolling noise (a 256 px tiling texture Winter Walk makes itself,
  `MonsterFire.MakeNoise`, the global `_BwmFireNoise`: r billows, g filaments, b grain, a a slow field that bends it): a
  teardrop two to three times as long as wide, standing along the way it moves, swaying towards its tip, white and
  yellow low in its heart, orange and red at its edge, breaking up as it ages (a jet's age is sent cubed: with its own
  age the breath faded out half way to its target). **Flames cover what is behind them** (premultiplied, alpha up to
  0.92) instead of adding up: that is what keeps them orange against snow by day. The matrix is the particle: column 0
  (width, heat, a number of its own), column 1 the long axis, column 2 (age, kind, opacity). Smoke, flames and sparks
  are three materials one render queue apart (instanced batches are otherwise sorted by distance, batch by batch, and
  smoke covered flames). `MonsterFire.Bonfire` builds a fire: tongues standing in the ground that lean in to the middle
  (`Foot`: a flame's middle is 0.24 of its length up, so its widest part is at the ground), a hot heart, tongues breaking
  away above, sparks, smoke lit from below. The strike is one, and **each place the breath struck burns on as a bonfire
  for `KLinger` 26 s** (from the orders' burns, so on every PC). A burning tree's flames stand at the outside of its
  crown (inside it the boughs hid them). One real light goes to the nearest fire, a quarter as strong by day (at full
  strength it turned the rocks round a daytime fire orange). At night flames keep `_NightDim` 0.62 of their brightness,
  and `MonsterFire.NightBoost` 0.35 gives some back (0.84). A fire's smoke is 11 big puffs a second, so one plume (at 7
  smaller ones it was a string of puffs).
  Live: `MonsterFire.Bright`, `Heat`, `BreakUp`, `Cover` (`_BwmFireTune`), `TestBonfire` (a fire `TestAhead` 16 m before
  the player; `TestRadius`; `TestDrop`: the camera's height over the ground there). A change to the shader needs the
  Dinosaurs pack rebuilt. `shots\fire-b*.png` (a bonfire by day and at midnight), `fire-c*.png` (the breath). Very High,
  uncapped, 95 m from the breath and three fires: 141 fps with the fire and its sound, 143 with both off.
- **The fire's sounds** (2026-12-07; the user: "accompanying fiery sound effects associated with the fire, burning
  trees, and a firebreath's impact on the ground"). **The game plays ordinary Unity audio** (its own layer,
  `AudioSourceController`, over AudioSources on mixer groups) and has no fire in it, so the sounds are made:
  `tools\firesound.py` writes six mono WAVs into `unity\Assets\Audio\Fire\` (committed; `--preview <dir>` draws their
  spectrograms): noise shaped into a fire's lapping, hiss and crackle (Farnell's analysis). FireBreath (loop: rumble, a
  roar beating eleven times a second, a tearing edge), FireStrike (loop: a duller roar and snow hissing to steam),
  FireBurnA/B (loops of 10 and 8.3 s: lapping, soft roar, crackle, snaps, pops), FireBurst (a thump and a falling
  whoomph), FireCatch (a rush with crackle coming up). The Dinosaurs pack holds each on a switched-off AudioSource
  "Fire Sound <name>" in "Monster Store" (**the SDK's checks fail a pack's sound whose Max Distance is over 500 m**);
  `winterwalk\FireSound.cs` plays copies of them, with distances it sets itself, from what `MonsterFire` draws on this
  PC each frame (so nothing is sent, and `TestBonfire` sounds too): `Charge` (the breath's loop low and rising while the
  plates glow), `Jet` (a burst at the mouth, the loop at the point of the jet nearest the listener), `Hit` (a burst and
  the strike's loop where it lands), `Burning` (five crackling voices for the fires near the listener, fires within
  `Group` 9 m sharing one, the loudest first; a rush once a tree as it catches). **A source with no mixer group does not
  follow the game's volume sliders**; the SDK sets every pack source's volume to its own times Master times Sound
  Effects, so FireSound reads that product off the pack's own source (built at 1) once a second; config
  `MonsterSoundVolume` scales it. Claude cannot hear, and a recorder of the PC's output was refused: `FireSound.TestMeter`
  puts each voice's own output and the listener's whole mix (dB) in `FireSound.Meter`. Measured that way on the isle:
  ambience about -37 dB; a bonfire -27 dB from 16 m, -36 from 40, -42 from 90 (as loud as it gets within 10 m; with 5 m
  it was lost in the ambience from 16 m); the breath -20 to -25 dB from 70 m. Live: `FireSound.Off`, `Volume`,
  `BreathLevel`, `StrikeLevel`, `BurnLevel`, `BurstLevel`, `CatchLevel`, `TestBurst`, `State`, `Last`. Tested alone:
  every voice starts, moves and dies away when it should through a charge, a breath, its strike, 19 fires and the trees
  catching. Not heard by anyone when written (the user was sent `shots\fire-sounds-sampler.m4a`, the clips laid out in
  the game's order); not tested: a second player.
- **Filming the monster** (`tools\record\monster.py [walk fire after night dino defeat sea landfall join]`): frames are
  the companion's shots (about 0.4 s each), so the script sets `DinoDriver.TestClockRate` (the monster's clock:
  `ClockOffset`, which `Dresser.Fire.cs` uses too) and `Time.timeScale` to 1 / (24 x the seconds a frame takes), and the
  clips play at real speed at 24 fps; it hides the player 115 m behind the camera. Clips and `monster_trailer.mp4` go to
  `Z:\Temp\claude\BigWalkMods\videos\`. `MonsterTestHit` set while the monster is away is dropped (left pending, it
  killed the monster the moment it next arrived). The clips are silent (sounds do not slow with the clock). The sea
  shot is from ahead of the monster, low over the water (its head breaks the surface about x -2600, 100 m after it
  sets off, and 20 m of it stands out 15 s later); the landfall's camera has a given height (the companion's `ground`
  behind that beach, at -1720, -806, said 3.2 m where the snow is some 15 m higher: a camera set by it saw no monster).
- **Crossbows** (cb99bd3, `winterwalk\DinoDriver.Crossbow.cs`): items "Crossbow n" on a rack by The Tree under a
  painted board; held, use fires a bolt (host judges; 45 m against players and dinosaurs, which it stuns 5 s). The
  marker "Crossbow 0" is at -696.93, 9.94, -793: the test player picks it up from 1.1 m north of it facing south (yaw
  180), looking about 40 degrees down (`use` says "prop yes"); the board's beam is then in the way of shots under
  about 28 degrees up.
- **Puzzles' far parts:** a `PuzzleDef` can list `ExtraSites` (world x, z, radius) that the island levels and keeps
  clear like its site (`LookoutsPuzzle.cs`, whose four lookouts are kilometres apart). No paths are drawn to sites
  west of x = -2300; the train, the mine and the planes reach them.
- `Kit` (`Assets\Editor\Bwm\Kit.cs`) holds ready-made pieces: `Kit.LightString` / `Kit.LightRing` (Christmas
  lights between posts; every winter site should have some; they throw light at night, see "The light the Christmas
  lights throw"), `Kit.Ball` (snowballs), `Kit.Mound` (drifts), and
  flat-shaded building into a `MeshBuilder`: `Kit.AddBox` (posts, walls, roofs, plinths), `Kit.AddDisc`,
  `Kit.AddPine`, `Kit.AddRock`, `Kit.AddStar`. Build a puzzle's structures into one `MeshBuilder`, add it with
  `b.MeshPiece(name, mb.ToMesh(), b.ShaderMaterial("BWM/Snowy", "Snowy"))` and move it with
  `piece.Transform.position = b.WorldPoint(x, z)`. The Snowy shader takes the mesh's vertex colours and puts
  snow on whatever faces up; a material with `_SnowLine` 2 never takes snow. `LightTheTreePuzzle.cs` and
  `BellRingersPuzzle.cs` are the models for a winter puzzle; prefer this to `b.Box`, which uses the stock
  shader and takes no snow.
- **Snow surface maps** are generated, not painted: `tools\snowtex.py` (Python with numpy, scipy and Pillow) writes
  tileable height fields and the normal, cavity and mask maps made from them into `unity\Assets\Textures\Snow\`
  (PNGs not committed; `bwm.ps1 build` regenerates them when the script is newer). `SnowWind` is the wind-carved
  surface (2048 px over 12 m), `SnowGrain` the crust (2048 px over 3.2 m), `SnowTrack` trodden snow with boot
  prints (2048 px over 6 m). Every texture of ours is 2048 or 4096 in game, as the base game's are (median 2048:
  `game 'textures?filter=Snow,Fir,CastIron'` lists them beside the base game's spread). `Kit.SetSnowMaps(material)` gives them to a material; `BWM/Snow` (ground) and
  `BWM/SnowOverlay` (caps on the game's rocks) use them. Run it with `--preview <dir>` for shaded renders of each
  surface to look at before a build. Change the snow's look there, not with noise in the shader: shader value
  noise gave the blur and the evenly spaced bands the reviews complained of.
- **One snow everywhere:** `unity\Assets\Shaders\BwmSnowCommon.hlsl` holds the snow's shading (colour, blue shade,
  wrapped light, sheen, glints). The ground, `BWM/SnowOverlay`, `BWM/Fir` and `BWM/Snowy` all call it, so change the
  snow's look there and every surface follows. Fir and Snowy read the surface maps as globals (`_BwmWindNormal`,
  `_BwmWindHeight`, `_BwmGrainNormal`, `_BwmSnowMaps`) that Winter Walk sets from the island's materials, so snow
  on trees and props is smooth in the editor and on any pack loaded without the island.
- **Persistent snow** (the plan: `docs\winter-isle-snow-plan.md`; stages 1 to 4 built 2026-11-29 and released at the user's word as a
  playtest, 2026.11.29-bda9b72 then the fix 2026.11.29-6737a66, BEFORE the plan's multiplayer gate: that gate is the friends'
  walk on 6737a66 or later (b64f188 changed only the jetpacks; 2026.11.30-23d2e84 gave the firs their own snow; 2026.11.30-5ae1148 the drifts, props and brushing, and the settled sending of tracks to friends); the plan's own rule was to ship after all four gates. Where each gate stands, with the
  evidence and the friends' checklist: `docs\winter-isle-snow-gates.md`; measurements: `docs\winter-isle-snow-baseline.md`).
  Snow depth is visual only: walking, skiing, items and puzzles use the same colliders as before.
  - **The climate map** (island build, before `WinterIsleSeams`): `WinterIsle.snowclimate` beside the plugin, an 8 m grid
    (238 x 195) of height, slope, aspect, the firs' shelter, exposure, lee/windward to the prevailing north-west wind
    (1, -1), flags (land, waterline, built, cut, piste, path) and per 64 m block a fingerprint of the ground.
    `tools\snow\climatemap.py` checks it and draws `shots\snow-climate.png`.
  - **The snowpack** (`winterwalk\SnowClimate.cs`): 64 bands, 8 heights (`BandEdges` 0, 6, 15, 30, 60, 120, 240,
    400 m: fine at the shore; part of the save's layout) x 4 lies (sheltered under firs, lee, open, windward) x 2 suns
    (north faces over 10 degrees shaded, everything else sunny), each with Base (the authored winter: 60 mm at the
    shore to 600 mm high up), Fresh and Net (fallen less melted since the walk began). Storms deposit `StormMmPerMin` 12
    (x0.45 under firs, x1.4 on lee slopes), the sun melts `MeltMmPerMin` 8 at noon on open ground at the coast (lapse
    to none at 320 m; shade x0.35): open shore bare in about 25 min of clear days, high pistes never. The weather pauses
    between walks. Tests: `Rate` (pace), `ForceSun`, `TestReset`, `State`, `ProbeX/Z` + `ProbeHere`.
  - **Tracks** (`winterwalk\SnowTrails.cs`): every PC records every player it sees on the island's snow, wherever its
    camera is (the first solid thing under the feet, not layers 11 and 15, must be "Island ..." or "Piste Sheet";
    seated players leave none). 2 m blocks in 16 m tiles, made only where pressed: per 6.25 cm texel the relief (2 mm
    steps), the snowpack's Net at the pass and the stroke. What shows is weathered as drawn:
    `relief x clamp01(1 - (Net - net0) / max(|relief|, 20))`, never deeper (or a bank taller) than the cover left, so
    snowfall fills a track, a thaw brings it back. Since 2026-12-13 a walker treads a shallow **trough** (`WalkDepth` 16 mm
    into settled snow; where the fresh snow is deeper than `WalkPlowFrom` 30 mm the legs plow `WalkPlow` 0.7 of the rest:
    86 mm through 125 mm of powder) with walls as wide as it is deep (`WalkWall` 7 cm + `WalkWallPerMm`, a rounded lip) and
    a low bank; slides the old groove with softer walls (`SlideWall`). Before, every walked track was `72-105 mm + 0.8 x
    fresh`, cut to the ground in the lowland, with a wall of half its width. A 64 m window goes to the ground shader
    (`_BwmTrailTex`, R8, 128 untouched), sent in 4 m tiles as they change, the same frame (`TileUpload.cs`: a tile into a
    small texture, `Graphics.CopyTexture` of a region into the big one; `Budget` 16 tiles a frame; it was the whole window
    at most ten times a second, 0.56 ms, so a track showed a tenth of a second late). `tools\snow\snowtest.py [x z] [--rate
    20]` walks, storms, thaws and walks again, probing the track; the walk must be on open sunny ground to see the thaw (a
    north slope under firs barely melts, by design). Since the trough is shallow, 20 mm of fresh snow hides it. **Two old
    bugs found that day:** the speed a press was made at was the distance since the last press over one frame's time, and
    a walker is pressed once it has gone 3 cm, so above about 60 fps (the players' PCs; the tests run at 30) every walk read
    as faster than `SlideSpeed` and pressed a ski's groove, 46 mm with 30 mm banks and the old steep walls (the user's
    "tiered cliffs"; `SnowEffects.Moved` was given the same speed): it is now the time since the last press, and whether
    a walker was put somewhere else (a teleport, woken at a tower: no track between) is judged frame by frame, at most
    `30 x` the frame's time (held to 0.25 s) or 1.5 m (judged by the time since the last press, which grows while a walker
    stands, a set-down after 20 s of standing pressed a track 90 m across the airfield). And the ray
    that tells whether a walker is on the snow is hidden for a frame now and then (a foot or a stick under the body); each
    time a new stroke began and deepened the track by `Deepen` 8 mm, so a walker's own trough grew to 40 mm in one walk: a
    stroke now ends only after half a second off the snow.
  - **Footprints** (`winterwalk\SnowSteps.cs`, `unity\Assets\Shaders\BwmPrints.hlsl`; the user, 2026-12-13, of the tracks up
    close: they "look like tiered cliffs rather than smooth graduations of powder", and "players just step in the snow and
    it will deform at a slight time lag. It should look like players are *actually* walking through real snow"). Winter
    Walk follows the game's own foot placement (a Harmony postfix on `PlayerFeet.UpdateForFoot(Transform)`, every
    character it draws, about 60 calls a second a player): from each foot's speed (down while slower than `DownSlack`
    0.35 + `DownShare` 0.45 of its body's) it tells when a foot is set down and lifted (measured: a walking foot stands
    0.37 s sliding forward at 0.4 m/s, swings 0.3 s at 3 to 6 m/s, 13 cm up; 2.9 steps a second; the feet splay 17 degrees
    and step about 15 cm apart). Set down on the island's snow, a print is pressed in over `PressTime` 0.08 s: a tapered
    capsule as the shoe is (`FootLen` 0.19, `FootWid` 0.095 m, narrower at the heel), `PrintDepth` 38 mm into settled snow
    plus `FreshShare` 0.8 of the fresh snow (never deeper than the snow; `PisteShare` 0.45 on a groomed run; on a trodden
    path `PackedMm` 12 mm below the trough already there, which deepens with each pass), a rounded wall
    (`Wall` 1.6 cm, never over 3/4 of the heel's half-width: wider, a deep print's floor never reached its depth), a
    ragged edge, a rim of pushed-up snow (most ahead of the toe) and, as the foot lifts, a groove where the toe flicks on
    (`Kick`, `KickLen`); longer by as far as the foot slides while it stands, to `MaxSlide` 6 cm (the whole 14 cm slide made
    slots). The foot is drawn sunk into the snow under it (`SinkShare` 0.9 of the depth, eased: the game's leg follows a
    lowered foot), and the snow is kicked (`SnowSpray.Step`; the user, 2026-12-13: "subtly and realistically/dynamically kick
    up small amounts of snow when walking, and a little more when running"): set down, crumbs squeezed out round the foot
    (splashed forward by a running foot); lifted, a flick off the toe, forward and up; running (the body over 2.6 m/s, all of
    it from 3.3), the push-off also throws snow back and up behind the foot, with a faint cloud; a breath of powder in fresh
    snow. How much goes by the snow (fresh powder most, settled snow little, a groomed run half, none on bare ground), the
    pace (`0.6 + 0.4 x` speed / 2: a sprint 1.3 times a walk, and its crumbs fly further) and each step's own luck (0.55 to
    1.5); `SnowSpray.Kick` (live, 1) scales it all. Measured per event (a foot set down or lifted): settled snow 2.4 particles
    walking and 4.1 sprinting, 48 mm of fresh snow 10.5 and 16.3 (a sprint also takes 1.6 times the steps a second).
    `SnowSpray.State` ends with the last lift's and set-down's speed, run share and particles. **The crumbs are the ground's
    own snow** (the user, of the first two looks, lit flat and then as little balls: it "stands out a little much compared to
    the snow on the ground itself. It doesn't feel like the actual snow is being displaced"): `BWM/SnowSpray` lights them by
    the ground's rule and colours (`BwmSnowCommon.hlsl`; the ground material's `_Color` and `_ShadeColor`, which the Dresser
    lends as the globals `_BwmGroundSnow` and `_BwmGroundShade`), their normal mostly up (0.3 of their own ball's: at half,
    the side towards a low sun was a third brighter than the snow and the kicks glittered), with the touch of blue the ground
    has in its hollows and trodden places, a ragged soft outline of their own (a number in the direction of the matrix's
    first column), 0.85 opaque, and the lamps and Christmas lights at night. A foot's crumbs land on the snow's slope (one
    ray at the foot), lie there 2.5 to 5 s and sink away (`Add`'s `lie`; the skis' spray and landing bursts still end where
    they land; `Lying` counts them). One that lands in a print or the trough is set at its floor (`SnowSteps.SurfaceMm`),
    under the ground's mesh, and the ground hides it there: its march draws the floor but writes only the mesh's depth (no
    `SV_Depth`), so such a crumb is gone as it lands.
    Measured frozen just after a walk, the player moved off and no snow falling: crumb pixels 0.97 and 1.03 of the snow
    behind them (most between 0.93 and 1.10), as blue. In flight over the walker's shadow they are sunlit and show, as
    thrown snow does. The skis' spray takes the same shading (not looked at since), and nobody has looked at the kicks by
    night or from a first-person view. `clip\kick3.mp4` (16 h, 48 mm of fresh snow, side-on with the sun behind the
    camera). The old boot crumbs by distance are left out for a walker whose feet are followed. Prints live for
    the walk on this PC only (a list of 65,536, found by 4 m cells; `Clear` with the walk), drawn into a finer window round
    the camera (`_BwmPrintTex`: 2048 texels of 1.56 cm, 32 m, R16 in 0.01 mm steps about 32768; shown within `Reach` 12 m of
    the eye, gone by 14.5; 2 m tiles sent as they change), weathered as the tracks are (filled by snow fallen since, never
    deeper than the cover left). Neither saved nor sent: every PC presses the prints of the players it draws, and the trough
    is what is saved and shared. A walker whose feet are not set here, or who goes 2.5 strides without setting one down
    (the companion's `walk` slides the player), gets prints along its path every `StepLen` 0.6 m. **The hook is made 3 s
    into a walk** (made as the plugin loaded, together with one on `FootstepSound.DoWalkRunLand`, the game crashed in
    Steam's tier0 1.4 s into the first walk; this one alone, made live, runs); do not hook the footstep sounds. Config
    `[General] Footprints` false leaves the hook unmade and the prints out, for a player whose game crashes. **The
    ground shader** (`BWM/Snow`) takes the lower of the trough and the prints (`BwmSnowSurface`; a print's rim only where
    the trough leaves the snow untouched), follows the eye's ray down into it in steps of 1.25 texels of the finer window
    in use (8 to 64; as deep as the snow lies here, from the cover map), then halves the crossing six times: eight fixed
    steps over 0.26 m and one guess drew every steep wall as a stack of slices (the "tiered cliffs"). The walls shade the
    floor from the sun (six steps from the point seen up towards it), a point lower than the snow 6 cm round it is darker
    (a print in a trench's floor), a print's floor is packed (a touch greyer, no glints), and the trodden snow's texture of
    boot prints shows only beyond the prints' reach. `BwmPressed` (what drifts, grass and sticks read) is full at 20 mm
    (it was 30) for the shallower trough. Tracks already in a save keep their stored steep shape; only the march's fix
    reaches them. Tests: `SnowSteps.TestPattern` (14 prints ahead of the camera), `TestList` n (the last n prints and the
    window's depth at each into `Last`), `ProbeX`/`ProbeZ`/`ProbeHere` (the surface, trough and prints there), `TestRecord`
    s (every foot's place into `Z:\Temp\claude\BigWalkMods\snow\feet-n.csv`), `Off`, `NoSink`, `State` and every shape
    number above live. Tested alone on 2026-12-13 on the airfield's strip: prints under each foot as it lands (74 mm of
    snow: prints 68 mm, the trough 16; 255 mm of powder: a 25 cm trench with post-holes in its floor and the legs sunk to
    the shins), the walls smooth in both, sprinting (a print every 0.7 m) and walking crouched (short shuffling steps), a
    drift still cut where the trough crosses it, the sync's round trip (the copy the same as the host's 13,822 blocks), 112
    fps looking along the tracks at Very High with the prints and 111 to 112 without; the twelve viewpoints 144.2 fps with
    the tracks' shader path and 145.0 with `_BwmTrail` 0 (six lowland views facing the mountain, w2, w4, w6, w7, w8, w12,
    were 9 to 13 % under the 2026-12-12 run in both, and with the monster and Mothra away: not this change; cloud differs
    walk to walk since the walk's seed, unproven). Not tested: another player's prints
    (from the feet this PC draws for them), a joiner, a board or skis at walking pace.
  - **The host's save** (`winterwalk\SnowTrails.Sync.cs`): `user_data\WinterWalk\snow-<save uid>.bwsnow` (snowpack, the
    weather's clock, deflated blocks with their ground's fingerprint), every 30 s, on the game's save (Harmony on
    `SaveManager.WriteCurrentSaveData`) and when the walk ends, written on a worker and swapped in (`.prev` kept, read
    when the newest will not). Deleting the game's save deletes it. A changed piece of ground drops only its blocks; a
    file that names another save is refused. The weather's clock is the network clock plus `SnowClimate.WeatherOffset`,
    so the snowpack's weather resumes (since 2026-12-10 the storms themselves are drawn again each walk from the walk's
    seed, `Session.cs`, so a storm blowing as a walk ends does not carry over). `tools\snow\savefixture.py show|cut|moved|other|restore` makes the broken copies the recovery
    tests need (game closed); `tools\snow\persisttest.py make|check <label>|away` notes points along a walk and a ski
    line and compares them after leaving the island, a pack reload and a restart.
  - **Friends** (same file): a joiner whose host's lobby says `bcwsnow` 1 (JoinVersion) says hello on message 0xB5A1
    (never before: the game drops a player sent a message it has no handler for); the host sends the snowpack every
    5 s and every block nearest that friend first (`ChunkBytes` 4096, `CatchUpBytesPerSecond` 32768, held while
    JoinFlood resends puzzles), then a checksum. After that a changed block goes to friends once nobody has changed it
    for `SettleSeconds` 3 (or `MostHold` 20 s after its first change); until 2026-11-30 every change was sent at once,
    and a friend in the walk of 2026-11-29 received 104,818 blocks for 3,459 (`tools\snow\synctest.py`: a test copy
    that stays, `TestPeerStay`, and a walk: 44 sends a changed block before, 1.0 after, the copy's checksum the host's). A friend replaces its block with the host's and presses again what it
    pressed itself in the 2 s before. `TestPeer` streams the host's blocks to itself through Mirror's local connection
    into a copy and compares (`RoundTrip`); `SyncState`, `SaveState`, `TestCheckpoint`.
  - **The cover drawn** (`unity\Assets\Shaders\BwmCover.hlsl`): SnowClimate draws its bands into a 238 x 195 texture every
    2 s (r cover, g fresh, 4 mm a step; b wetness; a the point's canopy band), and a second (`_BwmCover2Tex`, "the snow
    on things": r the surface snow, the crowns' load of the point's canopy band; g the drifts' state / 1.5; b how wet the
    snow is, melting now at any depth). The ground lets heath through where the
    pack is under 50 mm, buries it again under fresh snow and darkens thawing ground; rock caps (`BWM/SnowOverlay`) melt
    back below 30 mm. At the authored winter's depths nothing differs from before.
  - **Snow in the firs' crowns** (2026-11-30; the user: the old random shedding "reads as superficial - snow should melt
    and fall off trees dynamically"). SnowClimate keeps a **canopy** apart from the ground's pack: by height band (8) and
    sunny or shaded ground (2) a load 0..1 (storms fill it in `CrownFillStorm` 150 s, the ordinary snowfall 540, frost
    1500; full sun at the coast empties it in `CrownMelt` 360 s, nothing above 320 m) and a turnover clock that runs
    while snow falls or blows. Saved after the snowpack's blocks and sent after the snowpack (older readers stop before
    it); a host's small correction shifts the shown value and its target alike, so it does not re-time a swing.
    `BwmCanopy.hlsl` (in all five passes of `BWM/Fir`): the island's fir meshes number every bough by a clump (second UV;
    5 sectors x 6 tiers x 4 ranks, `Kit.AddFir` with a spray list), each clump has its own point from the tree's place
    (a hash; the sunny side sooner); until the load falls past it the snow thins in ragged patches, then it lets go, its
    four ranks one after another, the bough springs up and swings to rest (loaded boughs hang low); in a storm clumps
    slide off by turns and fill again. Far trees do the same; birches, trunks and puzzle firs just follow the load.
    Nothing is kept or sent per tree, so every PC sees the same boughs go. `winterwalk\TreeSnow.cs` runs the same rule
    (**change the hash or the point in both places**) for firs within 40 m and drops the snow from the bough: soft crumbly
    clumps (instanced; "Snow Chunk" in the island's "Snow Effects") that may break apart, land, burst and lie 24 s,
    powder with them, and meltwater drips in a thaw. It reads `WinterIsle.boughs` (the sprays, written by the island's
    build) and `WinterIsle.dressing`. About 110 fps in the grove as before (119 while thawing), under 0.1 ms of ours.
    Tests: `TreeSnow.State`, `Last`, `TestDrop` n with `TestX`/`TestZ`, `Off` (the authored winter); weather by
    `SnowClimate.ForceSun`, `Rate`, `ForceBlizzard`; `tools\snow\treesnowtest.py [thaw] [storm] [drop] [video]`
    (`video` films the thaw at a quarter speed; the boughs and lumps follow `Time.timeScale`, the weather does not, so
    set `Rate` to match). Packs other than the island's keep their own copy of the shader until rebuilt (The Tree and
    Hold the Star keep their snow).
  - **Everything else follows the snow too** (2026-11-30; the user, of the thaw film: "mounds of snow that stick out and do
    not change much with the melting cycle, or seem like the player interacts with it at all"):
    - **Drifts** (the scatter's 11,374 teardrops and ridges, merged meshes by district, `BWM/Snowy` with `_Drift`; uv1 =
      the drift's height, this point's height above the ground, the drift's middle) have a state by band in SnowClimate
      (1 as built, 0 melted, up to 1.5 after storms: `DriftMelt` 1500 s of full sun at the coast, `DriftFill` 360 s of
      storm times the band's deposit, lee slopes most; saved and sent after the crowns, "DRFT"). A melting drift slumps
      and sinks into the ground, its edge breaks up raggedly at the ground's own patch sizes (`BwmDriftClip`, in every
      pass) and its snow turns old (greyer, fine grit). **Where a track runs the drift is cut away per pixel** (`BwmDriftClip`: `BwmTrodden` over 0.42, ragged; the drift is drawn two-sided so the trench has walls, shaded by the cut), since 2026-11-30 afternoon: pushing down only the mesh's points the track touched left a notch nobody could see (the user: "walking through the mounds of snow still doesn't disrupt them"), and my shots had never shown a cut through a drift's body; since 62db1a0 the drift also slumps nearly to the ground by a track (`up *= 1 - 0.93 smooth(trodden)`) and is cut along a blurred edge (`BwmTrodSoft`) with crumbling noise, so no wall stands; snow edges everywhere feather (`Feather` in the ground's shader, width 0.07 to 0.15; `BwmSnowBreakup`'s near edge 0.12; the user: "soften the trench walls and the transitions in general between snowy and non-snowy surfaces"); a track's own edge on the ground (ff4aafe): `walked` fades over 25 to 90 mm of depth with noise, and the authored paths' edge terms (`authoredPath`) no longer draw a dark contour on a track's wall; `alivetest.py cut` now walks through the body (0.2 of its length downwind of its listed middle) and shoots along the track and from above. Beside a track the points slump (the track window, `BwmTrodden` in
      `BwmTrail.hlsl`: nine taps, so the trench slopes) its points are pressed under the ground, so the ground's track
      shows through the drift. Drifts are finer since then (rings 7 or 9, 22 round: the pack grew from 140 to 158 MB).
      The build writes them to `WinterIsle.drifts`, and SnowEffects throws snow up where a player wades through one.
      `TreeSnow.Debug` draws drifts red where trodden, green as melted, blue by height.
    - **Grass, sticks and stones** (`_Bury`, instanced scatter): sunk into new snow by its depth, and flattened in tracks.
    - **Roofs, posts, props** (`BWM/Snowy`, every pack) and **rocks' caps and the game's bushes** (`BWM/SnowOverlay`):
      their snow follows the surface snow (the crowns' load) in patches as the firs' does (`BwmSnowBreakup`; rocks hold
      it to a lower load). Not on what is made of snow (a snow line below 0) or `_Surface` 0 (the falling lumps). (A lower
      snow line under fresh snow was tried and taken out: it put snow on faces under cover.)
    - **The snow's surface ages** (`BwmSnowAge`, from the surface snow: old within minutes of sunshine, fresh after any
      snowfall): on the ground the wind's ripples melt down, sun cups open (smooth hollows, sharp rims), it greys and
      gathers grit, glistens instead of sparkling, and under the firs (the build's needle litter) tree wells melt out
      first; props, caps and drifts grey a little too. In the user's thaw film the ground had not changed at all: the
      pack itself takes hours to go, so only its surface can show a thaw of minutes.
    - **Fallen lumps** lie 24 s in cold air, a quarter of that in a thaw, sink under new snow, burst when anyone steps on
      them, and every lump and meltwater drop leaves a pit in the snow where it lands (`SnowTrails.Pit`: kept, weathered
      and shared as tracks are), so the snow under an unloading fir is pocked until the next snowfall smooths it.
    - **Brushing past a fir** (TreeSnow): a bough a body has put `TreeSway.ShedAt` 12 cm aside drops its clump's snow
      (`TreeSnow.Struck`, until 2026-12-16 every clump within a share of the crown's radius at once): it falls round the
      player, with powder at their head (two lumps a rank, not four: every bough pushed past drops some, and the puffs where
      they land hid the player), and those clumps hold none until snowfall loads them again (the shader's `_BwmBrushA/B`:
      the 16 marks nearest the camera; clumps touched within 0.3 s share one). Clumps are chosen by clump whatever ranks they
      have (`clumpsOf`): picked by their top rank's sprays, the lowest tier was left out. Each PC works this out from the
      players it sees, so it is close, not exact, between PCs. Tests: `TestBrush` 1, `TestBrushMask` (an int of clump
      bits), `LastBrush`; `TreeSnow.Debug` draws fir sprays red where they hold no snow. The puffs and powder (`BWM/Snowflake`)
      are lit by the ground's rule since that day; they were cream clouds, as bright in shade as in sun.
    - **Boughs that bend where they are touched, and rest on what is there** (2026-12-16; `winterwalk\BoughSim.cs`,
      `TreeSway.cs`, `BwmCanopy.hlsl`'s `BwmFirBend`; the user, of the three versions of 2026-12-13, which moved whole boughs by a
      formula (up to 34 degrees up, 69 aside) as soon as a body was near: "they currently do not rest up against the
      environment realistically, and fling out of the way cartoonishly when a player approaches branches").
      **The mesh** (`Kit.AddFir`): every spray of the island firs' near meshes has a number (second UV channel's y, from 1) and
      each of its points how far along its stem it is and its way from it (third channel); sprays whose tip is under
      `LowSprays` 3.4 m have twice the points each way (`MeshBuilder.Ribbon`, shared points: about as many vertices in all as
      before). `WinterIsle.boughs` lists each spray's number, bough, part, start, middle and tip. No random number was added:
      every other file the island writes came out byte-identical.
      **The simulation** (`BoughSim`, plain numbers, run in `tools\tests\Boughs.cs` too): a bough is eight rods: the stem in
      two, the lower layer in two, each side spray in two. Each keeps its length and is drawn by a damped spring to where it
      grows on its parent, pulling back on that a little (`Back`: at 0.35 a whole bough rose stiff off a slope, at 0.14 the
      stem stays and the tip curves up it). A body (a capsule from the hips to the head, narrower at the head, and one for the
      legs) puts out a rod that overlaps it **no faster than the body itself moves** (`Push` brings a point up to that pace;
      added to the way the point already went, each step's push rode on the last one's and boughs were flung), rubs it along,
      and once the bough is `RideFrom` 14 cm aside lets it ride up over the shoulder and head (a low one under the feet); by
      the trunk a bough is thick wood and hardly gives (`FirmTo`, `GivesFrom`). Let go, it swings once or twice and hangs still
      within about 3 s. Nothing moves before it is touched (the tests check it at 30, 60 and 144 fps). The head is where the
      game has it (`SnowCoat.HeadOf`), so a crouching player passes under more.
      **At rest** (`TreeSway.Gather`): for every fir within `RestReach` 80 m, nearest first, `RestMs` 1 ms a frame, rays find
      the ground as drawn, rocks, logs, other trunks and built things under each bough's ends and before each rod; a bough
      that meets one is settled against it on a worker (`Settle`: the same simulation, overdamped), and lies there. On snow it
      presses in a share of what it would be under (`Sink` 0.3, at most 0.22 m), so its tips lie half buried, and higher
      boughs lie on lower ones; a thing narrow across its way (a post, a trunk) puts it to the nearer side.
      **The shader:** each fir with a bend has a row of a texture (4096 x 256 half floats, four texels a spray: its stem's
      start, middle and tip moved, and the surface it lies against), found by the trunk's place in a small table; only a live
      fir's changed texels are sent. The spray's points follow the stem's curve and turn with it (normals too), then are laid
      over the surface and folded round the bodies (`BwmOver`), so no needle goes through either. With more bent firs than
      rows (the mountain's forest has 800 in reach) the nearest 256 have them and the bends fade out before the last. Fronds
      thin out in patches within `EyeClip` 0.5 m of this PC's player's eye. A bough lying on something does not sink with
      its load of snow. Every PC works it out from the players it draws; nothing is sent.
      **Cost:** the twelve viewpoints 155.5 fps against 155.4 for release bb4dcfc's island and plugin the same hour (single views 3.5 % slower to 9 % faster), video memory
      6.85 against 6.80 GB; walking in the densest forest (-1011, -1586) 143 and 151 fps against 151 with it off; 0.1 to 0.4 ms
      of CPU a frame with a player in a fir; a walk's first look 3 to 5 ms (9 to 36 until the dressing was asked for
      (`Dresser.Holder`), not searched for by name, and the code compiled behind the start's black screen: `TreeSway.Warm`).
      **Tests:** `tools\record\boughs.py walk|eye|rest <name>` films the test player through a fir, or what they see, or a
      fir's rest with the bends off and on. `TreeSway.Off`, `NoRest`, `TestAgain` (settles them again after a change to
      the live numbers), `State`, `Rest`; `TestPush` sends a body through (`TestX`, `TestZ`, `TestVX`, `TestVZ`,
      `TestSeconds`); `BoughSim`'s numbers are live. Filmed alone that day: walks past and nearly at a trunk, a sprint, first
      person, standing and crouched in a fir, steep and level ground, three rocks, Big Air's mast, the mine yard's stand; a
      second body by `TestPush` at 2 and 15 m/s by its counts only. Not tried: a second real player. Only our firs, spruces and
      pines (8,603): not the birches, the game's own trees, or puzzles' firs (The Tree, Hold the Star); the dinosaurs and the
      monster do not move boughs.
    - Tests: `tools\snow\alivetest.py [cycle] [cut] [roofs] [brush] [film]` (a drift field by -700, -1058, the hamlet;
      `film` records `videos\snow_alive.mp4`: the field by -740, -1215 from the east, a chase camera through a drift,
      a fir found with a clear view of the side walked into). Measured on 2026-11-30: the twelve review viewpoints 151.8
      and 151.4 fps (149 to 150 that morning), and inside two drift fields the same fps with the drifts switched off. A held `SnowClimate.ForceSun` is a clear sky: no light snow meanwhile
      (with it, shaded crowns gained more from the cloud's snow than the forced sun took).
  - **Spray from skis, boards and boots** (`winterwalk\SnowSpray.cs`, `BWM/SnowSpray`; the user, 2026-11-30, of the pooled puff
    played at a skier's feet every 0.14 s: "canned and repetitive. The snow should kick up realistically"). SnowTrails
    tells it where every player on the isle is each frame (`Seen`); from their movement it works out speed, turn rate and
    slowing, and throws particles it simulates itself (plain arrays, 4,000 at most): a low wake behind each ski going
    straight, a sheet fanned off the outside edge in a turn (by the turn's sideways pull, speed x turn rate over 11 m/s2),
    forwards when braking, a burst all round on landing from a jump, small kicks from boots in loose snow; how much and
    how it hangs goes by the snow there (fresh powder most and a cloud behind, old wet snow heavy crumbs, a groomed run
    less, bare ground none) and comes in pulses with the place. Crumbs fall under gravity and drag and die on the slope
    they left; the cloud drifts, spreads and goes down a blizzard's wind. Drawn with `Graphics.DrawMeshInstanced` on the
    pack's "Snow Spray" quad: the instance matrix is the particle (column 3 its place, column 1 its streak along its
    flight, column 0's length its width, column 2's length its opacity). Sizes of 1 to 5 cm: bigger read as confetti,
    finer vanished against the snow. Its colour is the snow's cool white at the light's brightness, unclamped: held to 1 it was dimmer than the sunlit snow, and the game's tone mapping turned it cream and its cloud tan. 117 fps
    carving against 118 with it off. Tests: `SnowSpray.State`, `Amount`, `Off`; `SkiDriver.TestWeave` 30 (degrees either
    side of the fall line, `TestWeavePeriod`) carves turns; `tools\record\rec.py ski`. `rec.py skipowder` films powder after a storm, a landing (`SkiDriver.TestHop` 6 throws the skier up; jump does nothing on skis) and braking (`TestWeave` 100). Not seen: a snowboard,
    another player's spray.
  - **Falling snow, simulated** (`winterwalk\SnowFall.cs`, `unity\Assets\Shaders\BwmSnowSim.shader`, `BwmSnowFall.shader`,
    `BwmFlakes.hlsl`; the user, 2026-12-13: "adding actual simulated particle effects for snow in the players' viewports"; built
    on the branch `snow-particles`, merged into `island-spike` on 2026-12-13 at the user's word). Until then the snow fell as the pack's stock particle systems ("Snowfall", "Blizzard
    Snowfall": 9,000 soft discs of 3 to 7.5 cm, ten times a flake, the same however hard it snowed). Now up to 131,072
    flakes live in a box round the camera (`Half` 12 m each way, from `Below` 3 m under it to `Above` 13 m over it), each a
    texel of two float render textures (512 x 256: place, speed) that `BWM/SnowSim` steps every frame with `Graphics.Blit`
    (which the game's build has): each falls at its own speed (0.5 to 1.35 m/s, clumps faster, storm grains to 2.6), takes
    up the air's speed in its own time (0.04 to 0.13 s), the wind from the north-west (`Wind` 1.2 m/s, `StormWind` 13 more in
    a full blizzard) gusting and veering, and eddies (the curl of crossing waves of 6 m and 2 m: they swirl flakes without
    gathering them anywhere; `Eddies`, `StormEddies`), and flutters at its own rate. One that leaves the box comes in again at
    the other side (out of the floor: at the top, somewhere new), so walking, skiing or teleporting never empties the air.
    `BWM/SnowFall` draws each from the pack's "Snow Fall Sim" (8 meshes of 16,384 quads, a flake's number in uv2, switched
    off until Winter Walk takes it up): its real size (1 to 4 mm, a few clumps to 1 cm) times `Size` 1.8 near the eye growing to
    `SizeFar` 7 by `SizeFrom` 6 m (a flake a few metres off is a fraction of a pixel; at 1.6 throughout the snow could not be
    seen), never under 0.6 px across (what is smaller keeps its share of light as opacity, or it shimmers), the streak it
    makes across the view in `Shutter` 1/60 s against the camera's own speed, out of focus within 0.7 m (`Blur`), faded at the
    box's edges; lit by the sky and the sun (in its shadow too; brighter with the sun behind it; a facet flashing as it
    tumbles), as bright as the light makes it (dimmer than the snow behind, near flakes went tan), and after dark by the lamps
    and Christmas lights (twice their light on the snow); it hides half the light behind it (all of it, and at night flakes
    before the lamps' pools were dark specks). How many: `Ordinary` 0.35 always (it always snows a little on the Winter Isle,
    as before), all of them as `SnowClimate.Snowing` or the blizzard rises; none under a roof or in a tunnel
    (`MineDriver.Sheltered`, faded); a quarter of them at most on the game's Very Low and Low or `SnowEffectsQuality` 1 or 0,
    half on Medium (each flake is four corners lit one by one). The particle systems stay in the pack and are switched on only
    when this cannot run (no float render textures, an error: MineDriver and WeatherDriver ask `SnowFall.Running`). **The
    drivers that found the island's pack through "Snowfall"** (SnowSpray, SnowEffects, TreeSnow, MineDriver, WeatherDriver,
    DiagFlight) **now use `WalkRuntime.PackChild`**, which sees switched-off children: with the particle snowfall off,
    `GameObject.Find` no longer found it, and the spray, the footprints' kicks, puffs and tree drops would bind or not by
    order (found by review the day it was written; checked after a fresh start and a reload). At the plaza (w1, Very High, uncapped): 108 to 109 fps with all
    131,072 flakes, 108 to 110 with the ordinary 47,000, 107 with the old particle snow, 111 with none; 0.03 ms of CPU a
    frame. Tests: `SnowFall.Off` (the particle snow instead), `TestCount`, `State` and every number above live; films of the
    player's own view at real speed: `Z:\Temp\claude\BigWalkMods\snow\filmview.py <name> [frames] [hour] [time scale 0.09]`
    into `videos\fall-*.mp4`. Not tried: a friend's PC, a weaker graphics card, flying or skiing through it.
    **The players are in it** (2026-12-13, afternoon): the nearest eight players (`SnowCoat.Nearest`, capsules from the
    feet, radius 0.27 m, 1.45 m tall, 0.95 seated) go to `BWM/SnowSim` as `_SimBodies` / `_SimBodyVel`: a flake that meets a
    body lands (comes back in at the top), and a moving body pushes the air aside ahead of it (as round a cylinder) and drags
    and stirs it beside and behind (`BodyAir`), so a skier in a snowfall leaves a swirl. This PC's own player pushes no air
    (the camera is in its head: the push aside, a seventh of the player's speed a metre ahead, would bend every flake coming at
    the eye, and nobody has watched it); it still takes the flakes that land on it. `SnowFall.NoBodies` for tests. The wake has
    not been looked at in motion (a shot camera's streaks follow the player's own camera's speed, so stills of a moving player
    from outside show nothing useful).
  - **Snow on the players, and their bodies in the snow** (`winterwalk\SnowCoat.cs`, `unity\Assets\Shaders\BwmSnowCoat.shader`;
    the user, 2026-12-13: "further improving players' interactions with the snow to make it more dynamic and life like").
    The game's player is rigid parts: a head (two submeshes, the second its eyes), a torso and a bottom (balls stacked like
    a snowman's), two hands (small balls) and two feet, each with a LOD0 (33,000 corners a ball) and a LOD1 (2,415; the head
    623); the limbs are a mesh the game bends in its vertex shader (`househouse/PlayerLImb`, `_startPos` / `_middlePos` /
    `_endPos`), so they get no snow. For this PC's own player in first person the head, torso and bottom are drawn as shadows
    only (`ShadowsOnly`) and separate "local" hands and bottom are shown placed for the camera. **The coat:** each part's LOD1
    renderer gets a child of ours ("BWM Snow Coat", the same mesh, one material so the head's first submesh only, not in the
    player's LOD group: so it is hidden beyond where the game culls the player, `lodLast`) drawn with `BWM/SnowCoat` (the
    island pack's "Snow Effects/Snow Coat"), shown where snow lies and the game draws the part (not `ShadowsOnly`, not a
    PropHunt disguise). Every PC keeps for every player it sees, per part, three patches, each a load and a direction in the
    part's own frame (the first-person copies take it through the world): the **top** (snowfall settles on what faces up:
    `FillStorm` 70 s standing in a full storm for a head to reach 63 %, `FillLight` 540 s in the island's ordinary snowfall;
    less under firs, none under a roof; a cap tipped past 63 degrees slides off), the **windward side** (`WindFill` 80 s of a
    full blizzard, from `SnowFall.WindNow`; clumpier edge), the **pressed** patch (a part resting on the snow takes it where it
    touched, `LowMost` 0.55 to 0.6; feet going over 30 mm into fresh powder are caked all over, `SnowSteps` calls `Stepped`,
    and stamp it off on packed snow or a floor; a drift waded through packs on the feet and over the knees on the bottom,
    `SnowEffects` calls `Waded`). A fir brushed past drops its snow on the player (`TreeSnow.Brush` calls `Dumped`: 0.16 a
    clump times the crown's load). It comes off: a jump's take-off throws off `JumpShed` 45 % of a cap, a landing 12 % + 6 % a
    m/s, a sprint `SprintShed` 5 % a second, speed over `Strip` 6 m/s (skis, vehicles, fliers) 0.08 a second a m/s over, a
    hand flung about faster than 2.2 m/s (a wave, a sprint's swing) `WaveShed`; what goes falls as crumbs and powder
    (`SnowSpray.Shed`). It melts under a roof (`MeltIndoors` 35 s; the camera's player by `MineDriver.Sheltered`, others by
    two of three rays up meeting a pack's collider), slowly in sun with no snowfall (`MeltSun` 420 s), off the island
    (`MeltAway` 60 s); the sea washes it off. **It sticks as to a wool sweater** (the user, the same afternoon: "spotty at
    first with fine detail, building up in dynamic clumps over time rather than staged textures"): how much snow has come to
    a point (its patch's load, times 1.45 where the patch faces, less round the side) decides which of a population of
    clumps exist there (`CoatScale`): specks in 1.1 cm cells arriving between 0 and 0.55 of it, clumps in 2.8 cm cells
    between 0.2 and 0.8, lumps in 6 cm cells between 0.5 and 1, each at its own moment (a hash of its cell and the part's
    seed) and growing from nothing over the next 0.14 to 0.3; neighbours' fields add (metaballs), so they run together, and
    over 0.88 the lumps merge into one layer; each is lit as a little ball. Shaken or melting, the last to come (the lumps)
    go first. A part shaken or melted nearly bare after holding over 0.15 starts a new era (`era`, in the seed): the next coat
    gathers in other clumps. Where a scale's cells are under two pixels it fades out (no glitter far off; standing in for it
    with its average coverage was tried and at a few metres laid a pale film over the whole body).
    The surface is pushed out only where the clumps have run together (amount squared times 0.55 of `Thickness`). Shots:
    `shots\wool-0..3.png` (loads 0.12, 0.35, 0.6, 0.9 on the top) and `wool-far.png` (that pale film, before it was taken
    out). **Bodies in the snow:** every 0.05 s each ball of every player on the island's snow is
    tested against the snow under it (a ray from its middle, the parts' real positions, not the first-person copies): one
    within `ContactGap` 4 cm rests on it and presses a round hollow, the ball's own curve with a lip and a rim (`PressMm`: the
    bottom 34 mm, the torso 26, the head 20, a hand 18, plus 0.5 to 0.7 of the fresh snow; half on a piste), into the
    footprints' window (`SnowSteps.Round`, prints of `radius` > 0, dragged into a groove if it slides) and into the kept and
    shared tracks (`SnowTrails.Dent`), with a plop of snow (`SnowSpray.Plop`). A seated player (the bottom resting on the
    snow) treads no trough and lays no path prints (`SnowCoat.Seated`, asked by `SnowTrails.Follow`). A landing (more than
    0.25 s off the ground, falling faster than 2.5 m/s) sets `Impact` for 0.3 s: the feet's prints go in deeper (x 1 + 0.9
    impact), the snow under the feet is dented (`Dent`, 0.18 + 0.025 v m across, 10 + 4 v mm deep) and thrown up
    (`SnowSpray.Burst`: until that day a landing threw snow only when the mover went faster than 0.5 m/s across, so a jump
    straight up and down threw none). Sitting (the game's `sit` action) presses the seat and both hands (they rest on the
    snow) and leaves the bottom white underneath; a fall over 4 m (the daze sits the player) leaves a crater with deep prints,
    the seat and the hands in it. **A seated player neither slides nor scoots** (tried on a 25-degree slope: the stick spins
    them in place, `PlayerMover.applySittingSpin`), so seat grooves come only from a sliding ball. Every PC works all of it
    out alone: nothing is sent. Config `[General] SnowOnPlayers`. Tests: `tools\snow\coattest.py [look] [storm] [shake] [sit]
    [brush] [indoors] [feet] [--at x z]` (shots `shots\coat-*.png`); `SnowCoat.TestSelf` (this PC's own player drawn whole,
    as others see it, for shots from outside: its shadow-only parts shown, its first-person ones hidden), `TestTop` /
    `TestSide` / `TestLow` (0..1 holds every patch of every player; -1 lets go), `Off`, `State` (this player's loads, top /
    side / pressed, by part), `Last`. Tested alone that day: a blizzard building on a standing player (head 0.40 top and
    0.39 windward at 40 s, 0.61 / 0.63 at 80 s), a walk keeping it, a sprint shaking it off the hands, a jump (0.90 to 0.35),
    sitting (seat 0.55, hands 0.6, a hollow and two hand prints left), an 8 m drop (10.9 m/s, dazed: the crater), melting in
    the lodge (0.30 to 0.08 in 45 s), feet caked walking through 161 mm of fresh snow, a walk into a loaded fir (4 clumps:
    the head 0.01 to 0.65 on top, the shoulders and hands white), first person looking down (a snowy belly and mitts), and a
    crouch and a crouched walk (the bottom ball stays 0.19 m over the snow: no hollows, not seated). The test save's snowpack
    was put back to the authored winter after (`SnowClimate.TestReset`): the feet test leaves 161 mm of fresh snow on it. Uncapped at Very High at the airfield: 126.7 / 127.3
    fps with a coat on the test player, 125.6 / 126.9 with `Off`; about 0.02 ms of CPU a frame. Its first look at a player's
    parts takes 8.7 ms (in a walk's first frames, behind the start fade; a later one 3 ms) and goes through `Setup.Turn`. Not tested: a second player (another PC's view of a coat, their
    marks), sitting in a vehicle or on a cabin's seat in snow (the rays meet the seat, not the snow, so nothing should press).
  - **Footsteps in the snow** (`winterwalk\SnowSounds.cs`, `tools\snowstepsound.py`; the user, 2026-12-13: "It should sound
    slightly muddled and bassy, like walking on soft powder"). The game picks every player's footsteps by the physics
    material of the collider underfoot: `FootstepAudioReferences` ("default footstep sound references") holds 47 sets (a
    material, seven `AudioRandomContainer`s walk, run, jump, land, stop, sit, stand, each holding `SoundCue`s on its
    "footstep" `AudioBus`, and a slide), looked up in `_footstepSoundLookup`, a table filled when it loads, and plays
    `DefaultFootstepSounds` (concrete) on a collider with none, which the island's ground had: until that day the Winter
    Isle's snow sounded like concrete. SnowSounds gives the island's snow (every "Island ..." tile, "Piste Sheet" and "Shed
    Lids" collider of every pack: 41) a physics material "audio snow" with Unity's default friction and bounce (0.6, 0.6, 0,
    averaged: the same as a collider with none. Tested: a block of our own, `TestSlide` at `TestSlideX`/`Z`, slid 0.684 m in
    1.5 s down a 50 degree face, -1397, -1183, with the material and 0.684 m without; on gentler faces it stayed put both
    ways. The block must be on the game items' layer 8: on 10, the packs' own, or 0 it fell through the ground), and puts a set for it into the
    game's table and list, made of copies of "audio moss"'s containers and cues (its volume ranges, its bus, attenuation and
    voice limits: the game's sliders and mixing apply) holding our clips. The game then plays them itself with its own step
    timing, for every player on every PC; nothing is sent. The clips: 39 mono 44.1 kHz WAVs in
    `unity\Assets\Audio\SnowSteps\` (walk 10, run 10, jump 4, land 5, stop 4, sit 3, stand 3), carried by the island's pack
    on switched-off AudioSources under "Snow Effects/Snow Steps": the weight going in (a soft whump of low noise), the powder
    giving way (a hush of noise with tiny breaks of snow in it, a few milliseconds each, some dull and some brighter, coming
    thicker as the weight goes in), a breath of powder, the toe leaving; all low-passed at 2 to 2.9 kHz; peaks at -3 dBFS.
    **Nothing in them has a pitch, and only first- and second-order filters** (the user, of the first set: "a bit loud and
    sounds too much like a sheet of metal. It should be quieter and slightly higher frequency generally": its heel was a sine
    falling from 100 to 50 Hz, rounded by tanh, which is how a struck sheet sounds). Centroids: walk 665 Hz (0.65 octave
    over the first set's 423), run 792, land 625, sit 587; under 200 Hz walk 16 % (it was 30); at the same peak about 5 dB
    quieter to the ear (K-weighted loudness of the loudest 100 ms). `python tools\snowstepsound.py [--preview <dir>] [--out
    <dir>]` (`--out` writes them elsewhere, to compare before replacing). Tests:
    Each player's own volume (`[General] SnowStepsVolume`, off, quiet, normal, loud: `Shares` 0, 0.5, 1, 1.6 of `Gain`) is "Snow footsteps" in the mod's row of the game's
    settings (until 2026-12-16 a board beside the plaza's gear stand).
    `SnowSounds.State`, `Last`, `Gain` (live: the containers' volume against the template's; 0.8 by default), `TestStep` 1..7
    (one at the camera), `TestTemplate` 1..7 (the same from "audio moss", to compare levels), `TestMeter` (`Meter`: the listener's level now and the loudest of the last second, in dB, whatever plays), `Off`
    (the colliders back to no material: concrete), `TestSync` (a landing's thump and two white frames in the same frame); the
    companion's `footsteps` command names the set a player is using ("sound sets now: audio snow (snow_walk_random)").
    Config `[General] SnowFootsteps`. The set is made again whenever the island's pack is loaded anew and its clips are gone
    (its cues hold them), every player's footsteps repointed from the old set to the new: `TestRebuild` does it now (tested:
    "made 2 times", the steps still "audio snow" and as loud). A `game reload` left the clips loaded and the set as it was.
    **The level** (2026-12-13): ours and the moss step played in turn at the camera in the Crystal Cavern (the quietest place
    found: -49 dB of background, against -41 at the airfield), recorded from the PC's output and each measured at the time it
    was played: at `Gain` 1 ours were 0.9 dB under the game's own step, at 0.75 3.8 dB under; 0.8 is the default, about 3 dB
    under the game's step and about 7 dB under the first set. **The game frees a clip a minute after it last played**
    (`AudioManager.Instance.AudioReferenceManager`: `UnLoadThreshold` 60 s) and loads it again from its file when it is
    next wanted; a pack's file is shut once the SDK has built the pack, so every snow clip fell silent for good a minute
    after it last played ("Cannot create FMOD::Sound instance for clip "SnowWalk04" (FMOD error: File not found.)", hundreds
    a session in every log since the steps were made: in a walk the steps went quiet one variation after another within
    minutes). A clip a sound bank holds is never freed: `Hold` counts each of ours as held by one
    (`IncreaseClipSoundBankCount`; `Held`). Tested: walk steps 2.5 s apart all at full level before and after 75 s idle, no
    error. Copies made in memory (`AudioClip.Create`, `SetData`) were tried first: the unloading silenced those too, with no
    error. Any other pack sound played through the game's containers, not a plain AudioSource, needs the same. Claude cannot
    hear them: the level is set by measurement, the judging is the user's. Not tested: a second player hearing them (the
    game plays them on every PC from the same table).
  - **Recording a clip in real time, picture and sound** (2026-12-13; the user: "You could just record the system audio"):
    `python tools\record\realtime.py <name> [--seconds 10] [--at x z] [--yaw d] [--storm s] [--hour h] [--cam back up side look]
    [--coat top side] [--keep]` puts the companion's follow camera on the test player (`follow?on=1&back=..&up=..&side=..&look=..
    &fov=..&smooth=..`, a negative `back` ahead of the player looking back; `follow?on=1&cx=..&cy=..&cz=..&tx=..&ty=..&tz=..` stands
    it still, `follow?on=1&eye=1` holds it at the player's own eye; `follow?on=0`; a camera of ours, `Camera.main` left
    alone) with the player drawn whole (`SnowCoat.TestSelf`), and records two things side by side: the picture with the
    companion's `grab?on=1&file=..&w=1280[&h=720]&fps=30` (the follow camera renders into a texture of its own while grabbing, read back
    on the next frame, 30 fps steady, each frame with the wall-clock time it shows; `grab?on=0`), and the sound with
    `tools\record\loopback` (`logs\loopback\Loopback.exe <out.wav> <seconds>`, `dotnet build tools\record\loopback`: WASAPI
    loopback of the default output device, folded to stereo from its 7.1, printing its wall-clock start). They are lined up by
    the clocks; `SnowSounds.TestSync` (a landing's thump at full volume, no mixer, and its Unix time in `Last`) measures how
    late the game's sound reaches the recording: 113 to 146 ms in seven takes (131, 126, 126, 113, 146, 120, 128; the game's own
    containers randomise their volume and the bus can all but hide a test step: three takes with one found nothing). The sound is raised by one gain to peak at -3 dBFS;
    `--encode` (with `--offset s` to set the delay by hand) encodes a take again from its files; `--gain db` raises the
    sound by a fixed amount instead (to compare takes: raised to its own peak, a quieter step came back up to the last one's
    level). The second set of steps' landing starts softly and the detector read it 185 ms late: give `--offset 0.135`. Clips go to
    `Z:\Temp\claude\BigWalkMods\clip\<name>.mp4`. `--storm` runs a storm first at the weather's quick pace (fresh powder) and
    puts the save's snow back after unless `--keep`; `--coat` starts the player's snow at those loads. **A desktop capture
    (ffmpeg `ddagrab`) records whatever window is in front:** tried first, it recorded the user's own screen while they worked
    in another program (deleted at once); the in-game grab needs no window in front. A screen copy (`ScreenCapture.
    CaptureScreenshotIntoRenderTexture`) read in the same frame returns garbage (it is filled at the frame's end). Everything
    the PC plays is in the sound.
  - **Effects** (`winterwalk\SnowEffects.cs`, prototypes in the island pack's "Snow Effects"): spindrift streams low in a
    wind (a blizzard; always a little above 250 m); skis, and boots in deep fresh snow, kick up powder; TreeSnow's powder
    and puffs come from the same pools. The pooled copies have light probes off (probes of the base island lit some puffs
    as dark smudges, others cream). The prototypes scale differently: "Shed Fall" by its shape only; "Snow Puff" whole,
    so a ski's spray is a small copy of a load's landing (in bda9b72 the puff scaled by shape only and every ski puff was
    a cloud of metre-wide particles). Nothing airborne where `MineDriver.Sheltered`, and a teleport restarts the falling
    snow at the new place. Config `SnowEffectsQuality` 0..3 (0 draws the trees' snow but drops nothing). `ForceGust`,
    `State`; `tools\snow\effectstest.py [drift] [cover] [reset]`.
  - The player's origin rides 0.75 m above the ground, the camera 0.6 m above that. Config `SnowTracks` turns the
    tracks' drawing off (they are still recorded).
- **Loose snow** is items: `b.Item(name, mesh, material, x, z, height, mass)` makes something players can pick
  up, carry and throw. A Presence Sensor with `type` 2 (Specific Item), the items in `acceptedCustom` and
  `requiredPlayers` set to how many are needed counts the ones inside it; wire its `onPressed` to
  `PuzzleSDK.Win` or to `GameObject.SetActive` (`piece.On(..., target.Go, "SetActive", true)`). `SnowmanPuzzle.cs`
  is the example. In the game each item's real prop is a root object named `VanillaItem`; the object with the
  item's own name is only a marker.
- **Timer** is the game's countdown board: 3.92 x 1.57 m and 0.21 m deep at scale 1 (the SDK has no preview model, so
  `part-metrics.tsv` has no size for it). `Part` scales it to `PuzzleBuilder.TimerScale` (0.28: 1.1 x 0.44 m); a
  puzzle's own `Scaled(s)` on a timer must be `s * TimerScale`. Before 2026-11-22 they stood out through walls.
- **Glass** is a 10 m plane stood upright by a 90 degree tilt on its prefab's root: `Part` keeps that tilt, and
  `.Pane(width, height)` sizes a pane in metres (4 cm thick). Before 2026-11-22 `Part` kept only the yaw and every
  window lay flat as a sheet across its room (the "thin dark grid lines" on the Glass Booth's pad were its wire).
- Only Glass, Timer and Progress Bar can be scaled. Lamps start off. Ordinary walls do not block voices: put
  them under a parent with `PuzzleSoundProof`.
- A `Puzzle`-type puzzle needs one Gourd Vice (or Box), one Pillow and a Start Switch. The SDK's checks run
  on every build and fail it; they also reject wiring where start and stop do the same thing to a part.
- Custom runtime code goes in `unity\Assets\PuzzleScripts\` (assembly `WinterWalkScripts`); add a class to a
  piece with `b.AddCustomScript(piece, "ClassName")` and set its `[SerializeField]` fields with `Sdk.Set`. The
  SDK exports the folder as `WinterWalkScripts.dll` beside the packs, and the game loads it as a plugin.
  `SnowfallFollow.cs` is the working example. Deal random numbers with `BwmRandom.Range`, not `UnityEngine.Random`
  (the game owns that one's seed). A changed script needs a game restart (`game quit`, then
  `play`), not a reload. Only the host should change shared state (the SDK's `Synced*` variables). No enum-typed
  `const` and no enum-typed default parameter in these scripts: the SDK's DLL writer cannot resolve the enum and
  silently leaves `WinterWalkScripts.dll` out of the export ("Could not write WinterWalkScripts.dll" in the build
  log), so every script is missing in the game. `BlindWatch.cs` keeps players without a blindfold out of a box
  (BlindCarols, BlindSculptor).
- Our own shaders live in `unity\Assets\Shaders\` and are used through `b.ShaderMaterial("BWM/Name", "File")`,
  which resets the material to the shader's defaults on every build. `BwmSnow.shader` (ground) and
  `BwmSnowflake.shader` (particles) are the examples. The lit pass must be tagged
  `"LightMode" = "UniversalForwardOnly"`: the game renders deferred, and a pass tagged `UniversalForward`
  draws nothing there. A build fails on shader compile errors.
- **Our solid shaders also write depth in the GBuffer pass** (a `GBufferDepth` pass: `LightMode` UniversalGBuffer,
  `UniversalMaterialType` Unlit, `ColorMask 0` on all four targets, the same vertex placement as the lit pass). The
  game renders deferred and URP copies the depth buffer right after the GBuffer pass, before UniversalForwardOnly
  passes draw, so without it every depth effect (the game's fog, ambient occlusion, our fog box) saw what lay behind
  our surfaces: trees through cabin walls, a puzzle's inside through its walls, buried rocks through the snow (the
  user's "glassy effect", 2026-11-22). Any new opaque shader of ours needs the same pass.
- **Our objects are lit by the sky, not the game's light probes:** Winter Walk sets `lightProbeUsage` and
  `reflectionProbeUsage` Off on every pack's renderers (`PuzzleSleep.SkyLit`) and on the dressing's copies. The
  game's probes are baked over the base island; out here the nearest is often in shade, and gourds, vices and every
  SDK part were dark under a bright sky. With probes off they take the sky's ambient light, which Enviro updates.
- **Sun shadows in our shaders:** never URP's `_MAIN_LIGHT_SHADOWS*` / `_SHADOWS_SOFT*` multi_compiles. A pack only
  carries the variants our pipeline asset keeps, the game's levels want others (no sun shadows on Very Low and Low,
  soft Low on Medium, soft High on Very High; all Deferred+), and the nearest variant took everything outside the
  shadow map as shade: the snow was blue except for a sunlit cream circle round the player above Low, which players
  read as seeing through it. A lit pass includes `BwmSunShadowKeywords.hlsl` before Lighting.hlsl and
  `BwmSunShadow.hlsl` after it, and takes the sun from `BwmSun(positionWS)`; Winter Walk sets `_BwmSunShadows` from
  the quality level in use. (Unity includes a file once per pass, hence two files.) Sunlight adds to the sky's light
  (`shade + albedo * sun.color * lit`), never replaces it: the user chose bright white snow in sun, blue in shade
  (2026-11-22). Replacing made sunlit snow a dull sandy beige no brighter than shade.
- The first build finds the nearest flat, clear ground to the spawn rooms that is not near another puzzle and
  remembers it in `Assets\Puzzles\<Name>\site.json`; edit that file, or override `FixedSite` / `Near` / `Yaw`.

## The debug log (players' and ours)

`winterwalk\Diag.cs` writes one file per game start to `LocalLow\House House\Big Walk\WinterWalk-logs\session-*.log`
(40 kept since 2026-12-09, 12 before), on every player's PC: all of BepInEx's log with times (written through at once; heartbeats and snapshots
forced to disk for a PC that freezes), a header (PC, versions, every pack with a fingerprint to compare between
friends), what became of the session before (closed normally or not, Windows' crash/hang records and CPU hardware
errors in its time, a crash dump), a heartbeat every 10 s (fps, Winter Walk's own ms per frame by driver, memory, the
player's state), walk events, "<driver> started/stopped moving the player" (drivers call `Diag.Touched` where they
write the player's body; `using var diag = Diag.Time("name")` times a driver), snapshots when the player is off the
ground but not falling for 2 s, or jump/crouch does nothing (the game's movement components, what is below), slow
frames, a count of what is drawn by owner and distance when the fps stays low, memory past each 2 GB step (biggest
textures and meshes), a shader check 25 s into a walk (for "see-through ground"), and the Dresser's check of its
copies (floating, buried, over nothing), and a "start-up:" line when the game's menu comes (seconds since the process
started, and how many GB the game had read by then and how fast: a few tens of MB/s is a hard disk Windows had not
cached, see "Start-up" below). F8 (`MarkKey`) marks a moment with a screenshot and both counts;
`game 'set?path=WinterWalk.DiagDriver.TestMark&value=true'` does it without a keyboard. Players send
`Send-Logs.cmd` (in the zip) output: one zip on their Desktop. Config `[Debug]` in `bwm.winterwalk.cfg`.

## Where the ground clips through things (2026-12-11)

The user: "review the geometry such that there aren't any instances where the mountain clips through any buildings or
other objects". **`bwm.ps1 clipcheck`** (`unity\Assets\Editor\Bwm\ClipCheck.cs`): reads the island's ground as drawn
(`logs\WinterIsle.drawn`, the fine grid of its mesh with its triangles and holes, written by every island build) and opens
every pack's scene; on every collider, and on every drawn mesh that is not its own collider (the detailed looks, the
buildings' dressings), sampled every 0.25 m: an upward face the ground stands over by 4 cm to 4 m (snow through a floor, a
deck, a table, a step), a ceiling or roof's underside more than 1 m over its thing's foot with the ground over it (ground up
through a roof). Deeper is listed apart as wholly buried (unseen). Names buried by design are left out (`Skip`: pads, the
mine, tunnels, sheds, drifts, vehicles placed as they run...). `logs\clipcheck.tsv`. What it found and what was done:
**things placed on the ground stood in it or over it on rough slopes**, by up to a metre: puzzles placed them on the 3 m
height grid (`Land\WinterIsle.land`, bilinear) and the ground is drawn as a smooth curve through it with crags. So
`PuzzleBuilder.Place` (every `onGround` part and mesh) now reads the drawn ground (`ClipCheck.DrawnSurface`) where there is
one; sites and roots keep the grid. **Build WinterIsle before any other pack** (and on a fresh checkout: `logs\` is not in
the repo, and without the file placement falls back to the grid). The ski tables stand on their highest corner with legs to
the lowest; the summit's stone floor is 0.22 m up (the plateau's snow came through its edge). **The ground keeps off the
tops** (WinterIsleSeams L2: the ground coming up through sheds' roofs and lying flush with platforms) **and out of the
openings** (L6): each island build writes the tops it found (`Land\WinterIsle.tops`: 0.5 m cells, and which side the ground
lies on, decided once and kept) and the mouths' openings (`Land\WinterIsle.openings`), and the next build draws each ground
vertex near a top 0.32 m over it or 0.12 m under it, never within 3 m of a cut, and in an opening (0.75 m round it) under
its floor (`KeepOffTops`). So **build the island twice** after its structures move. Seams after all of it: L1 102 (103 before), L2 38 (68), L4 38 facets and 30 spikes (38, 33), L6 0 (1). After the shed lids and the caps (below): L1 14, L2 76 (73 of them within a mouth's cap's footprint, where
the shed roof they meet lies under the cap: looked at from both sides of every mouth), L4 27 facets and 32 spikes, L6 0.
**Inside the mine's mouths** (the sweep, `tools\bugs\sweep.py`, and pictures from just outside each opening): the tube and
its wall begin at the line's last open point, so the 2 m from there to the first tunnel point is inside the tunnel, and
`MarkCuts` skipped it as "in front of the wall": a wedge of ground stood beside the track inside mouths 6 and 8
(-851, -924; -889, -1067). Its cells are now left out where the ground stands in the bore, from 1.1 m behind the face
(a 1.5 m cell reaches 1.06 m from its middle). Cutting wider beside the bore (to 3.3 m) opened holes behind the walls and
was taken back. In a mine opening's inner part `KeepOffTops` puts ground in the bore's height 0.15 m under the tunnel's
floor (the opening's band starts 0.3 m over it, and ground let down to that lay as a slab across the rails in mouth 0); not
in the railway's openings. All twelve mine mouths are clean inside (2026-12-11, pictures), the bore audit clean, the
dressing and its check's cache unchanged. **Then (the same day):** every mine mouth's wall carries a stone cap at its own top, at least 7.5 m back and on until the
bank is higher (to 10 m): MarkCuts takes the ground out over the first two segments behind a mouth wherever it dips into
the bore's height, and the tube's lining is drawn from inside only, so the tunnel showed through a trench behind mouths
8, 9 and 11; where the bank is higher the cap is in it, elsewhere it reads as the shed's stone roof (cutting point by point
instead left a wedge across a rail inside mouth 9 and was taken back). The crags (island step 3a) leave the groomed runs
alone (`Groomed`): a crag 3 m high stood in Downhill's run by its third row and skiers were popped over the lumps; this
re-routed the paths over the changed slopes and moved ground over much of the island (16,000 cells, up to 1.6 m away from
the runs) but not the mine, the lodge or any site, so every pack was built again. The cabins' doorstep ramps run 1.8 m and fall
0.25 m (`Kit.Cabin`; they ran 2.8 m, fell 0.7 and ended 0.4 to 1 m under the snow) and the ground is settled 2.2 m past a
cabin's half-diagonal (it was 1.5), so they end on the snow. **The ground cut out over a shed is drawn as a lid** (island step
7a2, "Shed Lids", a mesh of its own with its collider, 101 cells on 2026-12-11): every cell `MarkCuts` left out over a shed
(`WinterIsleMine.InShedCut`) is drawn on its own at the drawn ground's height, raised to at least 0.35 m over the tunnel's
crown (`FloorNear` + `Crown`), with a side down to the ground wherever a kept neighbour lies lower (30), but no side that
stands in the bore (`InBore`; two at mouths 2 and 11 did). Cells within 2.2 m behind a mouth's wall stay open (`ShedLid`),
so nothing of it shows in an opening (L6 0 of 14). Until then a rim of ground 1 to 2.5 m over the cap's top stood round a trench
behind mouth 9, and at a shallow angle the tunnel showed under it; the seams' uncovered cut edges (L1) went from 99 to 14. (The
first try lifted the ground mesh's own shared vertices: a corner next to an uncut cell just inside a mouth made a slope of snow
through the opening, L6 11 of 14.) **The mouths' caps** are as wide as their wall (overhanging it, they left dark pockets
under their ends where the bank lay lower), and their sides reach 0.5 m under the floor (stopping over the crown, a black slot
showed beside mouth 9's wall from the side), back as far as they stay out of the bore (behind the mouth at -848, -941 the line
turns 90 degrees within 10 m and a side carried straight back stood in it: the build logs how many stop short, 2). The lids
are walked on (a test player set down behind mouths 8 and 9 stood on "Shed Lids"), but they are not "Island ...", so SnowTrails
records no tracks on them. **The ski lift's stations** (`Chairlift`'s `DeckOver`): each deck is as high as the ground under
any of it plus 0.3 m, its stone base down to the lowest ground under it, its step (snow, level with the deck, 3.2 m) down
to the lowest ground under that (2.96 m at the top, where the slope falls 0.7 to 3 m below the deck's uphill end before
rising past it); the chairs' way (the line's markers and the cable) runs level through each station to 0.7 m past its
deck's far edge. The top station stands on a 37 degree face: its deck was 0.5 m over the ground at its middle, so the slope
stood 3 m over the deck's back and 5 m over its step with a canopy post in the snow; it is now 4.6 m higher on a base 10.3 m
deep at its downhill end. (Straight from the station's middle to the first tower, a chair's footrest crossed the top deck's
downhill edge 1.1 m below it, 0.7 m before the deck was raised, and the cable left the bottom station through its roof.)
Walked with the game's input (`walk.ps1`) from the top deck onto its step and up the slope: no drop, stuck three times
where the step meets the 37 degree slope, then on up 7 m (the mountainside's own steepness). **Getting off a lift chair**
(`winterwalk\LiftDismount.cs`): the game stands a rider up where they sat, which on a lift chair is on the chair's own
collider between its bar and its back, on a steep face (grip 0) where neither jump nor walk works, and Riders carried them
round the bullwheel and back down (found riding the lift with the test player on 2026-12-11; so until then nobody could get
off at either station). Now when this PC's player stands up out of a seat on a "<lift> Chair n", they are set down 1.5 m
beside the chair (either side, then ahead or behind) where the nearest thing below is the lift's own collider (its decks)
and there is room to stand, with no fall daze for 1.5 s; out on the line they are left on the chair. `LiftDismount.State`,
`Last`, `SetDowns`, `Aside`, `Off`. Ridden up and down with the game's seat (`sit?path=...Ski Lift Chair n/Seat Left`, from
a few metres off, standing: a teleported player's sit does not take) and jump: set down on the top and the bottom decks. The trail maps stand as high
as the ground under either end of the board, each post down to its own ground (the lift top's board stood 0.8 m in the
slope), and the middle run's gate flags hang 1.2 m over the higher pole's ground. The ground under the lodge's deck (Piste
Furniture, 9.25 to 14.75 m in front of it) is lowered to the lodge's settled level and falls away as `Settle`'s does: it
reached past the lodge's 12.5 m and the snow came up 0.2 m through its middle (this changed the dressing's key; the check's
cache was written again and takes away the same 7 copies).
The ski tables stand on the ground as drawn (`RackGround`: the last build's `logs\WinterIsle.drawn`, as other packs'
parts do; the summit's, inside Summit Shot's flat where the snow is drawn at its pad's level, stood 0.7 m in it). Under the
summit airstrip's deck the ground is drawn as under the pizzeria's terrace (4 cm under its top, 0.45 m from 1.5 m in, easing
down to its level within 1 m outside it): at the plateau's edge the ground's curve rose 0.46 m over the deck's start and lay
over its first marks. The island's build logs each of the middle run's 12 slalom gates (all looked at, eye level). The clip
check's `logs\clipcheck.tsv` also gives each entry's highest buried point and the thing's own top (its highest upward
face): a foundation's highest buried point lies well under its top (the summit's gondola station, airstrip, pizzeria and
warehouse plinth: about the plateau's 600.5 m, under tops 3 to 43 m higher), while ground on a deck or a floor shows as a
highest point at the top's own level. The highest buried point's place is in the tsv too (`hx`, `hz`): at the summit
the gondola's top station, the pizzeria's terrace and the airstrip's deck have theirs at 600.5 m where their edges meet the
plateau's snow, level with it (looked at from three sides each, 2026-12-12); the warehouse's is its plinth's foot, the
ski lift's its base and its step's far end under the slope.
**The buildings at each lobby size** (2026-12-12): hosted at 2, 3 and 4 players (`host?players=N`, the game's own
player-count menu, which the SDK's lobby groups follow; a fresh game start each, since the companion will not host from
inside a walk), `find?name=Dressing` and pictures of the six puzzles with grouped buildings: Light the Tree's ring 2
shelters at 2, ring 3 at 3 and 4; the Lookouts' south post from 3, its summit post at 4; Midnight Finale's north bay, Snow
Globe's second toy shop, Whispering Chimney's blue chimney and Radio Silence's Lookout cabin (-803, -647) at 4 only, each
with its dressing, and nothing standing in their places in smaller lobbies. `play` hosts at 2.
**Left:**
foundations, pylon and gondola feet, the airstrip's stilts, the warehouse's plinth and the pizzeria's bastion going into
slopes; gate posts and stakes sunk 0.1 to 0.3 m on purpose. **Also fixed that day:**
Slalom's start corner stood 1.3 m in the snow (its clearing lies on the run's side slope: the clearing and its corridor
to the Start Board are levelled 20 m apart in height and the corridor's blends pull the clearing up), so the corner goes on
the flattest ground within 6 m of the clearing's middle (the build logs where) and the clearing's lights stand on the
ground; Slalom's and Downhill's gate banners are raised to clear the ground across their width (`BannerLift`, `Lift`:
up to 0.9 m buried at their uphill ends on the runs' side slopes), each post from its own ground; the ski tables stand
on the flattest spot within 12 m out and 8 m aside of their place (by a piste only along its edge), never within 10 m of
a lift's or the gondola's station, each leg to its own ground (the lift top's stood on a crag falling 4 m across it, the
summit's inside the gondola's top station). They keep 2.2 m from every lamp and 1.9 m from
where the runs' marker poles stand (`poleSpots`, the same rule as the piste furniture: one stood at the corner of Big
Air's skis), and by a piste may also go up to 6 m away from the run (Downhill's boards stood over a 2.5 m fall, now 1 m). **Tried and taken back:** "a point inside a flat keeps that flat's level whatever flats come
after" made Slalom a 316 m knob ringed by pits and moved the mine's route and its tower (any change to how flats
overlap moves ground across the island): a change to the flats needs its `.land` diffed against the old one before
anything is built on it.

## Edges where the ground meets what is built (visual bugs)

The players' F8 marks of 2026-11-28 were nearly all one kind of fault: the island's ground meeting something built
into it. The system for them (2026-11-29):
- **Each mark names what it shows:** `Diag.Crosshair` logs every collider on the ray from the screen's middle (any
  layer, triggers too) with its renderer, mesh, material and shader, and every renderer whose box that ray enters within
  60 m (meshes with no collider). `DiagDriver.TestMark` runs it without a keyboard.
- **The ledger:** `tools\bugs\marks.py` collects marks from session logs (ours, or a player's unpacked Send-Logs) into
  `docs\visual-bugs\ledger.json` (pose, hour, probe, screenshot copied small to `shots\bugs\`; category, cause, fix and
  status written by hand). `reshoot.py [keys] --tag day|after [--probe]` shoots each mark again from its logged pose
  (teleporting the player there first: the sky and lamps go by the player's camera); `sheet.py --tag after` lays them
  out; `build.py` writes the page for the artifact "Winter Isle Visual Bugs" (`shots\bugs-site\`).
- **The build's checks** (`WinterIsleSeams`, run at the end of the island's build; every find in `logs\seams.tsv`,
  `tools\bugs\seams.py` matches them to the ledger's marks, `spots.py --check L1 --top 8` shoots the biggest clusters):
  L1 a cut edge of the ground with nothing built beside it reaching its height; L2 ground within the band of a shed's,
  platform's or hood's top (neither clearly over nor under); L3 wedges between boxes laid one per segment (generators
  report through `BoxJoint`); L4 a steep facet of ground on a cut's edge with nothing beside it, a spike, a bad height;
  L5 untextured upright faces by piece; L6 ground standing in a tunnel's opening (`Opening`, registered by each mouth).
  Each was first run on the unfixed island and found its mark (2, 5, 7, 8, 9) before its counts were trusted.
- **The seam sweep:** `tools\bugs\sweep.py [rail] [mine]` shoots every rail and mine mouth from two sides into contact
  sheets (`shots\bugs\sweep-*.jpg`), the mouths read from the line files. Look at them after any change to cuts, portals
  or sheds.
- **The rules that came out of it:** a cut stops inside whatever covers it (a portal's cut by cell middles behind its
  headwall's face, `PortalCut`; sheds swept one point past each end of their cut rows); a rail portal is one arched
  plate (`ArchPlate`) with the lining starting inside it and a level apron at bench height up to and 2.5 m behind it;
  hoods, galleries and sheds are swept in one piece (`Kit.SweepBox`, mitred, no wedges); ground over a shed is heaped up
  to its mouth's wall, never left in the band of its roof (`WinterIsleMine.InFrontOfMouth`); thin rail tunnel whose bank
  would be under 4 m is heaped over rather than galleried (4 of 16 on 2026-11-29); a station mouth's wall is plain dressed
  stone, 4.4 m each side and 2.5 m under the floor; nothing of the dressing within 6 m of a cut (`cutNear`); built stone
  takes `Kit.SetStone` (`small` for a puzzle's pack: 512 px; each pack carries its own copy of every texture, and at 2048 px the plinth added 3.4 MB to each of 28 packs) (BWM/Snowy's `_StoneTex`, `tools\stonetex.py`, triplanar in metres, a neutral shade colour
  `_StoneShade` instead of the snow's lilac); inside a pad puzzle's flat the island draws its ground 4 cm under the pad's
  top (each build writes `padTop` into its `site.json`; `PuzzleBuilder.PadTops`); a
  wall round an opening stands 4 cm inside the tube's end, also from the room's side (the hall's and halt's end walls
  have a 6 cm collar of the tunnel's tube through them; the adit's doorway plate is larger than the hole in the halt's
  wall, with a skirt, since the hole follows the track's grade). Counts on 2026-11-29 after the fixes:
  L3 0, L6 6 of 56; L1 about 560 and L2 about 700, nearly all where a rail tunnel opens onto a trestle over the western
  cliffs (the headwall's skirt cannot reach ground that far down): left for the island's shrink, which rebuilds them.

## Measuring performance

`tools\perf\measure.ps1 [-Island orig|winter|both]` does the whole comparison from the running game: each review
viewpoint in turn (hour set, uncapped, Very High), then the process's memory and video memory (Windows' "GPU Process
Memory" counters); `tools\perf\walk.ps1 -Route "x,z;x,z" [-Sprint] [-Start "x,y,z"]` walks the test player there
with the game's own input and reports distance, pace, frame times and where it got stuck. It teleports only at the
start: a teleported player is seated (`isSittingLocal`) and forward input does nothing until a jump stands them up
(`sit?stand` does not; the first jump does not always take: jump again while `player` says `isSittingLocal=True`). It turns with the look stick (`stickLookX`, about 40 degrees a second at full tilt). It walks
straight at each point, so the dense woods stop it: give it routes over open ground or along paths. Measured
2026-11-22: 1.8 m/s walking, 3.6 m/s sprinting on clear stretches (the game's 2 and 3.5). Both append to
`logs\perf-measure.log`. For the base game alone, move the `.puzzlepack` files out of the profile for one run.
On 2026-11-29 the half-size island (release S): 152.3 fps mean at the twelve viewpoints (1% low 99.3, lowest point w1 at
118.3), 10.43 GB private, 4.22 GB in RAM, 6.07 GB video memory. On 2026-11-22: base game 9.4 GB private, 8.3 GB in RAM, 5.6 GB video memory, 153-158 fps; with the island before
the scatter change 16.1 / 12.0 / 8.5 GB and 147 fps on the island; after it 11.7 / 9.7 / 6.4 GB and 148.5 fps (the
island's pack 221 MB, from 856). The slowest viewpoint (w1, 109-117 fps) looks at the plaza: the dressing is 14 fps
of it, the rest is the plaza's puzzles.

**Start-up** (`tools\perf\startup.ps1 [-Mode vanilla|dev|install] [-Walk]`, 2026-11-23): starts the game from Steam
(vanilla: Doorstop off on the command line; dev: the dev profile; install: a plain start, so a players' install in the
game folder) and samples the physical disks, the game's own reads, its CPU and Defender's every half second, to the
menu, or with `-Walk` (dev) through hosting until the island is dressed; quits after, appends to `logs\perf-measure.log`.
Big Walk reads 1.9 GB of its own before its menu. The game was in G:'s Steam library (USB hard disk, 35 MB/s cold),
so a start Windows had not cached froze for one 42-49 s frame (69 s to the menu, the 08:38 start of 2026-11-23), mods
or not; the mods added the SDK reading and hashing every pack at load (330 MB: 9.5 s from G:, under 1 s from Z:) and
Winter Walk's two lists (4 s on the first frame, now read on threads from `Plugin.Load`). So the game moved to
`Z:\SteamLibrary` that day: from Z:, cold (just copied, unbuffered) the players' install reached its menu 7.6 s after
its process started; warm vanilla 2.9 s, the dev profile 5.7 s, and launch to a dressed island in a walk 26 s (31-40 s
from G:). Joining a walk is the mods' real cost. The SDK builds every puzzle in one frame: 4.2 s warm before, 3.5 s
now (18.6 s from G: cold, where WinterIsle's 306 MB bundle took 9.2 s of it; warm 1.1 s, about 0.8 s of which is cooking
its 176 collision meshes, 3.9 M vertices: Unity's "Prebake Collision Meshes" would move that into the pack at the cost
of its size, not tried). The 0.5 s saved is the SDK's "Circle" lamps (40 in our puzzles), which it found by searching
every lamp in the game: `winterwalk\SdkSpeedups.cs` gives it their place (a Harmony postfix on `GameRefs.Light.ExactPath`;
an SDK update can move it, and the log then says so). In the frame after, every Winter Walk driver found its puzzle at
once (0.73 s of ours in a 0.84 s frame; room lights 145 ms, mine 93, sleeper 77): now one a frame, room lights only
among the packs' objects and the mine's material among the loaded materials, so no frame of ours over about 0.15 s.
The dresser took 7-8 s at about 20 fps (70 us a copy) and ended with a 0.7 s frame; from prototypes it copies in 1.2 s
of the main thread and dresses in 3.4 s, switching on in about ten 60 ms frames. Launch to a dressed island: 21.4 s.
Half floats for normals and colours would shrink the packs only 8-17% after compression (tried on the biggest meshes),
so the pack size is the content's. A players' install
started from G: also cost 14.5 s of Defender's CPU, and 0.5 s from Z:, but the Z: files had just been written (so
probably scanned then): whether Defender scans a friend's 330 MB of packs again after its updates is not known. The
minute from G: cold is inferred (1.9 GB at G:'s measured 35 MB/s, and the 23:11 dev start of 2026-11-22 froze 42 s with
its packs warm on Z:); no cold vanilla start from G: was run.

**The start of a walk** (2026-12-09; the user: about 8 s "before the player can control the character without
hitching"). The debug log traces every frame over 40 ms in a walk's first 40 s (`[start] +t s: ...`, with Winter Walk's
part by driver, which driver had the set-up turn, what the dresser did; `DiagDriver.StartTrace`) and ends with "start-up
settled N s after the walk began (M s after the puzzles' build frame ...)". Read it after any change to a driver's set-up.
Before: the SDK's build frame (2.9 s, two seconds after the player appears), then twenty set-up frames of 30-120 ms
(radios 225-280, dinosaurs, mine, plane, train, gondola, sleeper), then 5 s of every dressing copy drawn while waiting for
the check: settled 8.6 s after the build, 31 frames over 40 ms. Now (`winterwalk\StartFade.cs`) the screen is held black
from the player appearing until the SDK has logged its built puzzles, the dressing is drawn by distance and no frame has
been over 40 ms for 1 s (25 s at most), fading out over 0.6 s; while it holds (`StartFade.Holding`) every driver sets up
when due (`Setup.Turn` gives everyone the turn), the dresser copies 50 ms a frame, the radios look every 0.5 s. With the
cached check: settled 2.1 s after the build, released 8.0 s after the walk began, nothing over 40 ms after it.
`StartFade.State`, `TestHold` (hold again now); config `[General] StartFade`. The map's stamp (MapDriver: every material
in the game, 8-47 ms) looks again every 60 s once stamped, not every 4 s; the radios' rescan (every object of every
puzzle, 36 ms every 20 s) is skipped while every radio made still stands. Left: the SDK's build frame itself (WinterIsle
0.8 s of it, about 0.8 s of that cooking its collision meshes; "Prebake Collision Meshes" in the packs, not tried) and
the 0.9 s of the puzzles' own start-up after it; both are under the fade now. A joiner's start-up has not been traced.

**The puzzle sleeper** (`winterwalk\PuzzleSleep.cs`, 2026-11-22): every one of the SDK's puzzle components runs an
Update every frame wherever the players are, and through Il2CppInterop each call is dear: the 29 redesigned puzzles
carried 2,667 of them and cost about 3 ms a frame from anywhere (base island 118 fps, Winter Isle 111; with the
puzzles switched off 150-163). The sleeper switches a component off (`Behaviour.enabled`: only its Update stops;
it is still drawn, solid, and keeps its state) while no player in the walk is within `PuzzleSleep.Range` (200 m)
and its puzzle is not running. Measured in one session: sleeper on 162.7 / 152.2 fps (base / isle), off 125.6 /
119.5, and the 1% lows 141 / 126 against 58 / 62. Never slept: PuzzleSDK, radio dead and reverb zones, sim-press
switches, terrain holes, gourd vices, plinths, boxes, pillows, tower buttons. `PuzzleSleep.Off` wakes everything
for tests. Found with the companion's `comp` command: `comp?list=1` counts components on the puzzles by type,
`comp?type=T&on=0` switches a type off (`*` all behaviours, `range:A:F` by first letter, `Renderer`/`Collider`,
`go=1` deactivates their objects), `comp?type=x&on=1` puts everything back. Puzzle designs should still keep
their SDK part count down: a running puzzle, and every puzzle near a player, pays in full.

Measuring needs a quiet PC: another game or emulator running (the user's Sonic build, 2026-11-22) took about a
third off every reading, base game included, and readings drifted down while it ran. **And enough free memory**
(2026-12-13): with the commit charge at 52 of 56 GB (the kernel's non-paged pool at 5.3 GB, the PC up for a week) Windows
paged the game out to 1.4 GB resident mid-run (`measure.ps1`'s "GB in RAM") and two readings of one view in one state
differed by 10 fps; check the commit charge before trusting a comparison. The snow's state moves the lowland views too: the
grass and sticks of the scatter cost about 5 % at w7 when not buried; a long session of forced storms and thaws read 6 % under
a fresh start of the same build.

**Winter Walk's own time** (the heartbeat's "Winter Walk x ms/frame") was 0.45 ms and is 0.2: every method of a
game type called from the plugin, even `Vector2.Distance`, `Mathf.Sqrt` or a `Vector3` constructor, is a call into
the game, so loops use plain floats and `System.Math`; stopped trains, cabins and mantrips are placed once, not every
frame; towers are asked four times a second; the weather runs five times a second.

`game 'perf?s=5'` waits s/2 seconds, then measures s seconds of frames (mean fps, 1 % low, worst frame, where the
camera looks). `teleport?x=..&y=..&z=..&yaw=..` faces the player; `active?prefix=Grass%20&on=0` switches every object
whose name starts so (to see what something costs); `Dresser.TestHide` 1/2/3 hides our firs / the game's plants /
rocks. Measure uncapped (`set?path=UnityEngine.Application.targetFrameRate&value=-1`, then back to 30), at Very High
(`render?quality=4`), and **set the hour (`time?hour=13`) before every reading**: a game day is 15 real minutes, and
without it readings drifted by 15 fps as the sun and the night came round. This PC tops out at about 163 fps. The
review viewpoints (`tools\review\review-viewpoints.txt`, twelve on each island) are the comparison set; on
2026-11-22, warmed and in two passes, the base game averaged 153.7 fps and the island 142.9 before the fir LOD change.

## Testing

`tools\review\puzzle-capture.ps1 [-Names A,B]` captures every island puzzle from the running game into
`shots\puzzles\` (the review page's thumbnails are its `-s.png` views at 420 x 199): an aerial and four eye-level views, a view while running, and its start/stop/win results with the
game's log lines from that time. The redesign specs of 2026-11-22 (each puzzle's roles, wiring, anti-cheese table)
are in `Z:\Temp\claude\BigWalkMods\puzzle-specs\<Name>.md` with `<Name>.impl.md` beside them; since the rework of
2026-11-24 they are right only for the five relays that stayed, and each other puzzle's spec is the comment at the
head of its `PuzzleDef`.

1. `bwm.ps1 build <Puzzle>` and Read `previews\<Puzzle>-*.png`.
2. `bwm.ps1 play` (once), then after each rebuild `bwm.ps1 game reload`.
3. `bwm.ps1 game 'shot?file=...'` with a camera and target position, and Read the image in `shots\`. World
   position = site + local offset when yaw is 0. `time?hour=13` first for daylight.
4. `bwm.ps1 game 'puzzle?name=<Puzzle>&do=start'` then `do=win` exercises the start, deal and win paths.
4b. **A puzzle starts only once every one of its start switches has woken** (the SDK's `SetRunning` asks each switch's
   `CanFlip`, which it sets half a second after it first runs, and the puzzle sleeper keeps far puzzles asleep): in a fresh game
   `puzzle?do=start` answers "running False" for every puzzle not yet visited. Teleport to each first; Slalom has three switches
   (the clearing, the Start Board and the finish, 480 m apart) and needs all three visited.
5. Items: `game 'move?name=VanillaItem&nx=..&ny=..&nz=..&x=..&y=..&z=..'` moves the item nearest (nx, ny, nz).
   Put it a few metres above a zone and let it fall in: an item placed directly inside a zone is not counted,
   because the zone only notices things entering.

**Close the game when a test is done** (the user, 2026-12-17: "make sure to exit the game when finished with testing"): `bwm.ps1 game quit`, or the process if it does not answer, and check that no "Big Walk" process is left
before ending a turn, the install's first start from Steam included.

An idle test player falls asleep about 12 s after the walk loads (red screen); asleep it reports no ground and ignores
`press`, so movement tests must start within those seconds of `play`.

**A `get` or `set` sent while a `press?...&ms=` holds is answered only when the press ends** (found 2026-12-13: every reading
"during" a walk was of the player stopping, and a step's speed read 0.2 m/s mid-sprint). Arm a test before the press and read
after it (`SnowSteps.TestTrace` n traces the next n calls of the feet: the speed SnowTrails gives and the body's own), or
compare totals before and after.

A button is pressed by the test player with `press?action=use` when the crosshair is on it within 2 m (aim with
`stickLookY`, about 41 degrees a second; `use` with no name says what the reach sees), or from anywhere with
`use?name=`. What this cannot do: hang things on snap points, or anything with two players. Those go to
the user and friends, who must all have the same packs and SDK version.

## Things that are easy to get wrong

- **This PC's CPU (2026-11-20):** one core of the i9-13900K (logical CPUs 4 and 5) logs machine-check errors, and
  the PC has frozen twice under bursty load (game + teleport-and-screenshot loops + Unity builds). `bwm.local.ps1`
  (not committed) sets `BWM_AFFINITY` so `bwm.ps1` keeps Unity and the game off that core (`play` and `launch`), and
  `CpuAffinity = FFFFFFCF` in the profile's `bwm.winterwalk.cfg` makes Winter Walk do it in the game itself, however
  it starts (a players' install on this PC needs the same line in the game folder's config). On 2026-11-21 the game
  crashed three times on that core (a code address one bit wrong, garbage pointers) a minute or less after Windows
  logged corrected errors on APIC 16. Never run a Unity build
  while the game is up (`game quit` first), keep the frame cap, and leave a few seconds between teleports.
- **Unity licence:** batch mode only finds the licence while Unity Hub is running and signed in. `bwm.ps1`
  starts the Hub if needed. Only editor 6000.3.17f1 (at `Z:\Unity\6000.3.17f1`) is wanted; never let the Hub
  install another version (it defaults to C:, which is nearly full).
- **When Steam will not start the game** (2026-11-25: its launch waited on a "playing on another device" prompt that only the user may answer): start the exe itself with `SteamAppId` and `SteamGameId` set to 1478500 in the environment and the Doorstop arguments of `$SteamGameArgs` (none for the installed copy), then `bwm.ps1 play` hosts as usual. The game then says it is offline, which a solo test does not mind.
- **Steam:** the game launches through Steam. If Steam shows "Refresh Sign In", nothing starts until the
  user signs in.
- **Shader variants:** never turn URP's variant stripping off to "be safe". The stock Lit shader alone becomes
  221,000 variants and the build runs for hours. `Cli.KeepShaderVariants` enables the lighting features in our
  pipeline asset instead, so stripping keeps the variants the game may ask for.
- **A copy of a game object keeps the look of the original as it was, while its states start at 0** (the SDK's copies,
  ours in Radios.cs): a `PeckEffectToggle` switches its models only when its state changes, so a copy of something in a
  non-default state shows that state's models until something changes it (WornGear applies every copy's toggles once a
  walk; see "Worn gear as its wearer sees it"). Check a new copied thing in every state it can be in.
- **Never pipe a `bwm.ps1` command into `Select-Object -First n`:** PowerShell stops the whole script once it has n lines.
  `companion` ends by recording the plugin's stamp (`pipeline.py plugin`) after its two builds, so `companion | Select-String
  'Build succeeded' | Select-Object -First 2` built the plugin and never recorded it, and `package` then refused ("Stale
  build", found 2026-12-13 and confirmed: the piped run left `logs\build-receipt.json` untouched, a plain run updated it).
  Use `Select-Object -Last n`, or no filter. Do not record the stamp by hand: it certifies whatever DLL is in the profile.
- **Do not `Start-Process -Wait` Unity:** it also waits for Unity's compiler server, which lingers for minutes.
- **Stripped engine methods:** the game is IL2CPP, so engine methods it never calls are missing. In the
  companion prefer the generic forms (`FindObjectOfType<T>()`), and test each new call live.
- **Never `game 'inspect?type=...'` an engine component** (a Collider, a Renderer): it reads every property by
  reflection, and on `UnityEngine.CapsuleCollider` the game died at once with nothing in its log (2026-11-29).
- **The tutorial puzzle** (`TutorialPuzzle.cs`, on the mainland) is a smoke test only: its pack is kept out of the
  profile (its gourd would count towards the island's towers). `build-all` re-exports it; delete
  `profile\BepInEx\plugins\BigPuzzleSDK\BwmTutorial.puzzlepack` afterwards.
- **Puzzle ids:** the SDK ties a puzzle's permanent id to its root object in `Assets\Puzzles\<Name>\<Name>.unity`
  and records it in `unity\ProjectSettings\BigWalkPuzzleIds.json`. Builds reuse that root. Deleting the scene
  or that file gives the puzzle a new id, which breaks saves and multiplayer matching for it.
- **Saves:** the companion only ever hosts on the save slot named "BWM Test". Never select another slot.
- **Players' install** (`tools\install\`): `Install.cmd` finds Big Walk through Steam's library list and copies
  `payload\` into the game folder: Doorstop enabled with paths relative to the game, BepInEx's core and .NET, the
  SDK mod, the packs in `plugins\BigChristmasWalk\` (never the SDK's `BigPuzzleSDK` folder: packs there switch on its
  creator keys) and Winter Walk. It records what it copied in `BepInEx\BigChristmasWalk.installed.txt` and backs up
  what it replaced; a newer version updates in place; `Uninstall.cmd` removes it and restores the backup. It refuses
  a game folder whose Doorstop points elsewhere (this PC's dev setup) unless `-Force`. Tested 2026-11-21 on a fake
  folder and on this PC's game (installed with `-Force`, booted through Steam with 35 packs, uninstalled: the dev
  files came back byte-identical). The first start generates BepInEx's interop (needs the internet once).
- **SDK internals:** the framework and companion call the SDK's exporter, checks, map importer and reload by
  reflection. An SDK update can rename them; read the new source and adjust `Sdk.cs`, `Cli.cs`, `Plugin.cs`.
  Winter Walk also patches `GameRefs.Light.ExactPath` (`SdkSpeedups.cs`, Circle lamps' place) with Harmony.
- **Game folder:** `Z:\SteamLibrary\steamapps\common\Big Walk` (moved from G:'s Steam library on 2026-11-23: G: is a
  USB hard disk and a cold start waited a minute on it). A players' install (2026.12.25-0bff464, the default edition with both restaurants, updated in place by each release's own Install.cmd) is in it, so a plain
  Steam start runs that; `play`/`launch` still load the dev profile. Tools find the folder through Steam's library list
  (`Find-Game` in `tools\install\Install-Common.ps1`); `World.GameData` (the Unity side) names it.
- **Disk:** C: is nearly full. Unity, its caches, this repo and the game are on Z:; keep it that way.

## Git

**Work on `main`, the default branch, and only there** (the user, 2026-12-16: "Merge all work into the default branch, and
only work there"): no feature branches. That day `main` was fast-forwarded to `island-spike`, which already held
`snow-particles` and `gondola-wip`; all three were deleted here and on GitHub later that day (the user asked), with every commit in `main`.

The repo is on GitHub (`origin`), public since 2026-11-22 by the user's choice (it was private before). The user has given standing permission to commit and push whenever
the work forms a meaningful commit (a feature working in game, a spike answered, notes updated); do not ask
each time, and do not commit broken or half-built states.

**Releasing and installing are standing too** (the user, 2026-11-24, after the firework posts were released and
installed on this PC at their word: "You can make that a standing rule for this project whenever we make any
improvements/additions"). So once an improvement or addition works in the running game and is committed and pushed,
without asking: `bwm.ps1 package`; check the zip's packs and plugin against the tested build; `bwm.ps1 release
<version> -Notes <file>` with notes written for players (what changed, what is not tested); then update this PC's
installed copy with that release's own `Install.ps1 -Yes` (the game closed), check the `CpuAffinity` line is still in
the game folder's config, and start it once from Steam (`tools\perf\startup.ps1 -Mode install`) to see it reach the
menu. Say afterwards what was released and installed. Claude's reading of its scope: changes players get (packs or
the Winter Walk plugin), not notes-only or test-tool-only commits, and never a broken or half-built state. The user
still copies the zip to Google Drive themselves, and the repo's visibility stays theirs.

## From the players' session of 2026-11-24: built, tested alone on the test save, NOT yet played by a group

Written from the log and F8 marks of a three-player walk. Tested with one player that night (what was seen is in
"Tested" below); everything here still wants a walk with friends before it is trusted, and none of it is released.

**Tested (one player, 23:00):** every pack builds with the new shaders and passes the SDK's checks; the game starts
with no new error; `JoinFlood` applied and a test round sent 2,504 values in shares of 157 with no error (nobody
was there to receive them); the lobby carries `bcwver` and the three join messages read right through
`JoinVersion.TestHost` 0/1/2 and `Preview` (the real popup needs a second PC); the sea's volume is untouched at the
spawn rooms and 0 at the plaza and at Footprints (not listened to); the how-to board reads well from 4 m
(`shots\t-howto.png`); Summit Shot's exit turnstile lets the test player out and not in (the blind turnstiles were
not walked: the test player has no blindfold on); Footprints' Blind Watch put the sighted test player back outside
the gate; the roof check reads 5 rays in the belfry and the Lookouts' hut and 0 outside and under firs, and the
snowfall costs nothing measurable (plaza 140.7 fps with, 139.9 without). **Not shown either way:** the see-through
ground (walls and snow draw as before; the outlines were only ever seen in a walk with other players), the tower
fix (needs a second hosting in one game session and five gourds), anything with two players.

- **Joining players never got the puzzles' state** (`winterwalk\JoinFlood.cs`): the SDK sends every synced value again
  after a join (`SyncedValue.ResendAll`, at 3, 6, 10, 16, 25, 40, 60 s) in one frame, the game makes one message of
  it, 68,000 bytes against a limit of 64,350: the host's log has `ValidatePacketSize: cannot send packet larger than
  64350 bytes` and `GetBatch needs a fresh writer!` seven times a join, and none of it arrived (lamps, doors, lobby
  groups as built, not as they stood). JoinFlood takes `ResendAll` over (Harmony) and sends a sixteenth every 0.15 s
  with the SDK's own `Resend()`. `JoinFlood.State`, `Off`, `TestSend`. Look for those two errors in a host's log.
- **Seeing through our walls and snow** (`unity\Assets\Shaders\BwmGBuffer.hlsl`): our GBufferDepth passes wrote depth
  only, so the GBuffer's normals under our pixels were those of the game's own things behind (players, SDK parts, the
  mine's tunnel material), and the game's ambient occlusion (HBAO) drew their outlines on our surfaces (the user's F8
  marks 10 and 11 at the Lookouts' hut). The pass now writes the normal (target 2) and a plain albedo; Winter Walk
  sets `_BwmGBufferOct` from the renderer's `accurateGbufferNormals`. Every pack needs a rebuild to take it. This is
  the likely cause, not a proven one: if it still shows, look at what else reads the GBuffer.
- **The sea's sound** (`winterwalk\IsleSound.cs`): the game's `AmbiencePlayer` takes the sea from a map of the base
  island, and the isle lies outside it, where all is open sea. On the isle the ocean bus (`SoundData.OceanBus.BusVolume`)
  and the beach sources (`ScriptableVolume`) now follow the listener's height: full below 3 m, silent from 11 m.
  The game's wind is left alone; the isle has no ambience of its own yet.
- **How-to-play boards** (`IsleKit.HowTo`, called by `StartCorner`): `tools\howto_art.py` paints one picture a puzzle
  from `docs\puzzle-variety\howto.json` (name, players, up to five lines) into `unity\Assets\Textures\HowTo\`, hung
  1.8 x 1.2 m over the start switch on `BWM/Picture`. Since 2026-12-07 only the name and the players are painted (see
  "No prompts or helper text in the world"); the lines are kept in the file as each puzzle's rules. Check each puzzle's
  preview: a corner against a wall or under a low roof may put the board through it.
- **Lookouts has no telescopes now.** They stood at the floor (the pivot is 1.1 m above the pillar's foot), level,
  looking into the parapet. Raised and aimed they still saw nothing: the build measured each line of sight and the
  ground between stands 20 m above the line to the North beacon, 18 m above the Summit's and just over the South's.
  Each direction has a pennant in the station's colour with an arrow under it; the beacon masts are 24 m with a banner.
- **The join message names the version** (`winterwalk\JoinVersion.cs`, lobby attribute `bcwver`, `version.txt` beside
  the plugin from `Package.ps1`): "You need Big Christmas Walk <version>", what this PC has, what to do. Only a joiner
  who has this code sees it.
- **It does not snow under a roof** (`MineDriver.Roofed`): five rays up from round the camera; four meeting one of our
  colliders (layer 10, not the dressing) within 16 m switch the snowfall off for that player. `MineDriver.RoofRays`,
  `NoRoofs`, `NoSnow`. Flakes colliding with layer 10 were tried first and worked, at 19 fps at the plaza and 25 in the
  belfry (old pack: 3 and 0), so the island's snowfall has no collision module.
- **One-way turnstiles stood backwards** (the user, at Thin Ice: the blindfolded player could not get in). A one-way
  Gate No items is entered at the side the part faces (local +z) and left at its back; every one here was placed on
  the opposite belief. `IsleKit.OneWay(x, z, yaw)` gives the place and yaw for a gate walked the way `yaw` points;
  `BlindGate` uses it, and so do the plain exits of Blind Carols, Blind Sculptor and Summit Shot (which let in, not
  out). Walk each of the four gates both ways when testing.
- **Footprints is for two or more** (the user: with open gates and the lamp board on the cab's own roof, facing the
  field, a player simply read it and did the puzzle alone, and the guide in the cab could not see it). The field's
  one gap now holds a two-way blind turnstile with a blindfold hook beside it, `BlindWatch` puts anyone inside the
  fence without a blindfold out, and the lamp board stands behind the far fence facing the cab. The review page
  (`build.py`, the artifact) is not rebuilt for it yet.
- **The airport never opened in a second walk** (the user: five gourds on the airport tower, no planes, hangar shut).
  `PlaneDriver` kept its plinths, its parked planes and the hangar doors for the whole game session; the user hosted
  twice (20:11, 20:25), and in the second walk it watched objects of the first ("0 of 5 gourds" to the end). It now
  starts over when its planes are gone, and all four tower drivers (gondola, mine, plane, train) drop plinths that no
  longer exist before counting. Test by hosting, leaving to the menu and hosting again. Not ruled out: that the
  plinths themselves did not take the gourds (the log has no line about a plinth). Two more planes stand on the
  apron (six at the airport, two on the summit).
- Also in that log, not acted on: the players flipped Stocking Sort's start switch nine times before working it out;
  a spike of ground at a rail tunnel's mouth again (marks 1 and 2, -723, -965); snow fell inside Stocking Sort's room.

## From the players' walk of 2026-12-07 (this PC a joiner): fixed, tested alone, NOT yet played by a group

- **No custom item could be picked up** (crossbows, jetpacks, skis, discs, snowballs, trophies: all 122). The SDK makes
  every Grabbable Item as a copy of the big cowbell on the teaching area's shelf, looked up at that exact place; a prop
  somebody carries leaves its place, and a PC that builds its puzzles after that (every joiner; the host's next walk on
  that save) logs "[PuzzleItem] The game object it copies isn't loaded in this lobby ... has nothing to copy" for each.
  `winterwalk\SdkSpeedups.cs` (a Harmony postfix on the SDK's `Templates.Find(string[])`) answers with the game's spare
  cowbell in its SecretZone (`LandmarksNonChallenge/SecretZone/Positioner/PropShelf2/CowBellLargeProp`: never awake, so
  its `Prop.rb` is filled in first or the SDK's "set the mass" fails on every copy), else the cowbell wherever it is
  (the SDK's own `FindMovedProp`). `SdkSpeedups.TestNoShelf` then `game reload` tries it: all items made, a crossbow
  picked up and fired. The 1,262 "Spawn scene object not found" errors in a joiner's log are the host's spawn messages
  arriving before the SDK has built the puzzles, and are there in a good join too.
- **The fixed radios' network ids differed between PCs.** The game's own objects hold ids all through 0..65535 (11,700
  of them, about one in ten of any range, 25 in 60000-60174), and which are loaded differs by lobby: counting up from
  60000 past the ones in use on each PC gave a host who began alone 60000-60174 and a joiner 60000-60175, so most radios'
  switches reached nothing from a joiner's PC. Now the host publishes the ids it passed over ("v1;60007,60020,...")
  through the island pack's `MineControl` script (`RadioIds`, `PublishRadios`: a second SyncedString) and joiners pass
  over exactly those; a joiner waits up to 90 s for it (`Radios.State` "waiting for the host's radio ids"). Not tested
  with a second PC.
- **Snow in Cast Iron Pizza** (F8 marks 1 and 2): since the summit became a plateau the terrace's top and the ground
  were the same plane (they fought for every pixel: the "ground flickering"), and at the plateau's edge, 40 m out, the
  ground's curve stood as a mound on the kitchen's floor. The island now draws its ground under the terrace 4 cm lower
  at its edge and 0.45 m lower from 1.5 m in (`Vertex` in `WinterIslePuzzle.cs`; the height grid is as it was).
- **The fire's lights are calmer**: the bonfires' real light glides between fires and flickers 12 % (it jumped to the
  nearest fire each frame and flickered 35 %), the breath's 12 % at 13 and 7 rad/s (25 % at 31 and 17). A guess at
  "flickering at night"; ask for an F8 mark while it flickers if it is still seen.
- **Only the host saw the puzzles' lamps** (and displays, doors, telescopes: anything of the SDK's that syncs by
  network id). The SDK numbers its parts from 1000 up passing over the ids the game's own objects hold on that PC
  (`Tickets.CollectVanilla`, once a game start), and those differ by lobby size (6,591 ids in a lobby of two, 6,612 of
  three, 6,591 other ones of four; 6,753 together), so numbers inside a puzzle slipped between PCs. Winter Walk now
  ships `winterwalk\WinterIsle.tickets` (copied beside the plugin by its build), the union for one game build, and a
  postfix in `SdkSpeedups.cs` gives the SDK that list instead (`SdkSpeedups.Tickets` says what it did; with another
  game build it is not used and the log warns). **After a game update run `tools\tickets.ps1`** (hosts at 2, 3 and 4
  players, four minutes, game closed) and release. The SDK's summary line ("network ids 1000-X, N skipped") still
  differs between lobby sizes, since other parts get built; in one lobby it must be the same on every PC.
- **Blind Sculptor showed no commission**, for the host too: its tiles were twelve pictures of the "Peg" set, which has
  one picture (a disc). Now nine tiles of Emotes (`imageSet` 2 by the enum's index; the game's sets have nine pictures:
  a Display says "image 10 does not exist (valid: 0 to 9)"). Look at a dealt Display in the game after changing tiles.
- **Blindfolds come back to their hooks** (`DiscGolf.cs`, `blind`): one lying loose over 2 m from its hook for
  `BlindRest` 12 s with nobody within `BlindNobody` 3 m is laid back by the host; all four blind puzzles. Before, all of
  a puzzle's masks could end inside its blind-only ground, where nobody without one may go.
- **Telescopes** (`winterwalk\Telescopes.cs`): the SDK's copy kept the game's 60x zoom (a 3 degree view turning 2
  degrees a second), its head lock and the original's aim (11 degrees aside, 9 up: sky). Ours: `Zoom` 0.2 (12 degree
  view, 8 degrees a second), head free (measured: all round, 37 down to 59 up), opening the way the part faces.
  `tools`-less test: aim at "PillarCastableTarget", `press?action=use`, read `Camera.main.transform.eulerAngles`.
- **The monster's fire hurts when it arrives**: dinosaurs were knocked out when the breath was planned (2.4 s before
  any flame) and players caught 0.35 s into it wherever the aim was; now both wait for the jet's flight (`KFlight`, 62
  m/s) and each burn's own time (`KnockBurnt`). Not filmed yet.
- **When Steam will not launch** (again on 2026-12-07 night): the direct start in "Things that are easy to get wrong"
  works; the game then says it is offline.

## The user's changes of 2026-12-08 (built and tested alone; NOT yet played by a group)

These replace what the older notes above say of the same things.
- **Jetpack.** (1) It is worn in the **belt's slot** (`PlayerRegistry.holsterPocket`, pin group `WearHolster`, which
  every PC adds to the jetpacks' `propGroups` beside `Backpack`: `GearItems.LetOnBack`), so the back pocket stays free
  for a backpack; with a belt on it takes the back pocket, with both taken it stays in the hand. Its model is still
  drawn on the back, `GearItems.OverPack` 0.22 m further out when the back holds a pack. Seen: jetpack in the belt's
  slot and the back pocket free and willing; not seen: a backpack actually on (the test could not lift one off its
  hook). (2) **Firing only lifts.** The stick forward pushes the way the camera looks (to 24 m/s), back brakes, let go
  it slows to a hover (`Coast` 6 m/s2): flown with `TestFire` / `TestStick`: straight up at speed 0, 24 m/s forward, a
  hover 4 s after letting go. (3) **Calm Air is gone**: it fires everywhere (the packs' "Calm Air ..." boxes are
  unread; `InCalmAir` is always false), so players can fly over any puzzle's walls.
- **Skis and boards** (`SkiDriver.cs`). They **hold their line**: the slope pulls a rider along the way they look, with
  `Slip` 0.25 of it straight down the fall line (before, the whole pull was down the fall line and dragged riders off
  any run that crosses the slope: the middle run below its first 90 m lies 20 degrees off it). A rider who leaves the
  "Piste Sheet" moving **glides on over the island's ground** (drag `LooseDrag` 0.3 + 0.009 v2) until under `LooseStop`
  1.5 m/s; nobody starts sliding off a piste. Drag on the sheet is 0.06 + 0.006 v2 (was 0.25 + 0.012 v2). **Jump**
  (Rewired's jump; `TestJump`) throws the rider up at `JumpSpeed` 4.5 m/s with their speed. Held up by a **lump of the
  mountain** (the runs cross crags: one 3.4 m high stands in the Downhill course's red lane below gate 2) they are
  popped over it; anything else stops them. `TestToX` / `TestToZ` steer a test rider at a point; `TestMap` writes where
  the sheet is to `Z:\Temp\claude\BigWalkMods\sheet.txt`. Ridden gate to gate down the Downhill course: 549 m in 49 s
  without stopping. The island's sheet and crags were not changed.
- **The monster** (`DinoDriver.Monster.cs`, orders "K3"): **wings and flight** (a segment's `mode` 1 with heights over
  the ground at its ends; he takes off every minute or two, flies two to five legs at 22 m/s to anywhere over the isle,
  the summit one leg in three, 35 to 120 m over the ground by the height map, breathes fire from the air, and lands on
  lowland); a **Santa suit** (the model); **fifteen minutes on, fifteen off** (`MonsterRoamMinutes`,
  `MonsterReturnMinutes`: he lands, walks to the nearest open sea, 260 m of unbroken water so not the lake, and goes
  under, `mode` 2); **thirty after a defeat** (`MonsterDefeatMinutes`); and he **minds his own business** unless a
  player makes noise within `MonsterHears` 50 m (the dinosaurs' noise reports) or hurts him, then goes for that player
  for `MonsterProvoked` 40 s. A teleported or jumping test player is noisy and provokes him. Tests: `MonsterTestFly`, `MonsterTestLeave`, the live pose numbers (`KLeanFly`,
  `KTailFly` and others). Seen: `shots\santa-*.png`.
- **Light guns** (were crossbows; the items are still named "Crossbow n"): the cavern lance's look, a beam, 4 a hit
  and 12 to the head of his 600 (`MonsterGunHit`, `MonsterGunHead`). **Missiles** (`DinoDriver.Missile.cs`): a short
  press of use while piloting (Rewired action "use"; a long press is the radio's switch) fires one every 8 s; the
  host judges it and it takes `MonsterMissileShare` 0.15 of his whole life. Tested: a gun's hit (596), a test missile
  from the ground (510), a missile fired from a flying plane with the game's own use button (it flew its 540 m).
- Not done from the plan: a lobby attribute with the SDK's id summary; the island's runs left as they are; the film of
  the fire's timing; the monster's arrival is still the wade round the coast, not a flight in.

## The user's changes of 2026-12-09 (built and tested alone; NOT yet played by a group)

- **The hookshot** (`winterwalk\HookshotDriver.cs`, `DinoDriver.Hook.cs`, `IslandGearPuzzle.cs`, `tools\hooksound.py`; the user: "a
  hookshot tool (a la the legend of zelda) ... drag themselves to any point in the world within 100m", then "our hookshot
  should be close to this grapple beam mod": Gogo Gadget Justice's "Grapple Beam Laser", a paid mod on ko-fi that was
  seen only through its page and demo video, never bought or run: "traverse across terrain, reel into walls, and launch
  across distances on a crackling beam ... customizable movement boosts, fall-damage grace protection, and custom SFX
  support"). Items "Hookshot 1".."5" (a barrel with a lens, custom items of ours) lie on the back edge of each Island Gear
  station's table (landing, plaza, summit, lodge, mine); DiscGolf's rest-return takes them back to their tables. **Held,
  a press of use** (read from Rewired by name, `use`, on the press) fires a beam from the eyes along the camera, `Range`
  100 m (config `HookshotRange`); it arrives at once (a thin ice-blue line of 20 points thrown about afresh 22 times a
  second, on the pack's `BWM/Crystal` glow so it reads by night, with a spinning star at the strike: "Hook Models" in the
  Island Gear pack, switched off, holds the star, a speck in the beam's material and the sounds). The first solid thing
  it meets takes it (not props, players, the sea's `FloatFloorCollider`, anything within 2 m); the beam then **draws the
  player there** through their own Rigidbody with the game's mover held off (`Driven.Take "hookshot"`, as the skis and
  the jetpack do): a ramp up to `PullSpeed` 46 m/s (config `HookshotSpeed`; 51 m in 1.5 s, 90 m in about 2.4 s), the last
  few metres slowed to a landing. A floor takes them standing on it; a wall, a ceiling or a slope stops them 0.55 m off
  it, where they hang and fall, **keeping `Keep` 0.35 of the speed along the surface** as a boost (config
  `HookshotBoost`); a wall whose lip is within 3 m above the strike with room over it and nothing overhanging (the lowest
  such top) is **mantled**: the pull goes up the face and over the edge onto the top. **Jump or use again lets go and
  they fly on with all their speed** (the launch). A shot at nothing in reach flashes out and goes. The pull is checked each step by rays
  from the middle and either side of the body and over the head (not underfoot, where a rider skims the ground), and ends
  "blocked" after three steps against something fixed, "no headway" after 0.3 s without progress, or after 5 s. **No fall daze from
  the shot until the player has landed** (`PlayerFaller.ignoreFalling`, at most 8 s; given back as it was, or kept on
  under a worn jetpack): a daze drops what is held, the hookshot itself (hung 6 m up a wall and fallen: not dazed, still
  holding). The jetpack does not fire while a pull runs (`HookshotDriver.Pulling`). **Sounds** (`tools\hooksound.py` makes
  `unity\Assets\Audio\Hook\HookFire / HookReel / HookLand`: a click and a zap that falls from a shriek, a hum with a
  buzz and crackle that rises in pitch with speed, a thump and fizzle): copies of the pack's sources played at the level the
  game's sliders give (read off the pack's own source, as FireSound does) times `HookshotVolume`. Claude cannot hear them. **Levels
  by measurement** (`HookSound.TestMeter`: the listener's whole mix in dB, `Meter`, `PeakDb`): the isle's ambience is -37 to -40 dB; at
  full volume the shooter's zap was -16, the reel -21 and the landing -15 (as loud as the monster's breath from 70 m: far too
  loud for something every player carries), so the sounds' own shares are `FireLevel` 0.55, `ReelLevel` 0.34, `LandLevel` 0.45:
  zap about -25, reel -30 to -33, landing -23. The judging is the user's. **Other players** see the beam, star and sounds
  from their shooter's hand: the shooter's PC reports `hook <netId> <point> <hit> <eye>` and `hookend <netId>` through
  DinoControl's reports, the host republishes them through the bolt channel in the nine words the missile uses (last word
  `H` hit, `h` miss, `e` end), every PC but the shooter's draws them (`ReceiveHook`). Tests (all `game 'set?path=...'`):
  `HookshotDriver.TestFire` (fire from the camera now, held or not), `TestX/Y/Z` (aim there), `TestDry` (say what a shot would take,
  `Last`, and move nobody), `TestEcho` (this PC also draws the host's word of its own shot: the network path alone), `State`,
  `Last`, `Phase`, `Range`, `PullSpeed`, `Keep`, `Off`; the log's "hookshot:" lines. Picking one up: lay the item 1.1 m
  before the test player with the companion's `move?name=VanillaItem&nx..` (its prop, not the marker "Hookshot n"), look
  about 47 degrees down, `use`, `press?action=use`; a long teleport drops what is held; a test player inside a puzzle's walls
  (the lodge's spot is inside StockingSort's stair walls) finds everything "too close" and the log names the collider.
  Tested alone on 2026-12-09: picked up and fired with the game's own use button; pulls of 10 to 81 m over the airstrip, up a
  wooded hillside (arrived), to the hangar's wall and eave (51 m in 1.5 s, then standing on the eave); a hang 6 m up a wall and the
  fall with no daze and the hookshot in hand; letting go mid-pull with jump (flew on); misses; a worn jetpack beside it; the
  network path through `TestEcho` (the second beam and its sounds). Not tested: a second player, hearing it, the claw of
  other PCs' hands (their hand is guessed from their camera), a hookshot let go and found again after 30 s, a pull by a
  player riding or flying (refused: seated, in a plane, on skis moving, or on any vehicle that is moving: `Riders.MovingAt`; tried
  standing on a mantrip at 4.6 m/s, `Last` said "not now"), pulls through dense trees on a joiner. **Known limits:** the beam crosses every
  puzzle's walls (the isolation relays too), as the jetpack does now that Calm Air is gone; the hook, hookend, light-gun bolts and
  missiles share one `SyncedString`, so if the SDK keeps only the latest value a quick pull's `hook`/`hookend` pair can reach a
  joiner as just `e` and draw no beam (damage is host-side; only visuals are at risk; `TestEcho` proves the path, not the coalescing).
- **Mothra** (`DinosaursPuzzle.Moth.cs`, `winterwalk\DinoDriver.Moth.cs`, `DinoDriver.Fight.cs`; the user: "a monster similar to
  Godzilla, aka Mothra, in an elf costume, who comes through at a five minute offset from godzilla and flies similar patterns. If
  it encounters godzilla, they fight to the death with breathtaking animations. Mothra also targets players in the same way as
  godzilla"; and "don't bother filming the fight"). A giant moth in the Dinosaurs pack ("Moth": one skinned body on bones, "Body" > "Head"
  > "Eyes", "Legs" > six legs, "Abdomen 1..4", "Wing FL/FR/BL/BR" > Mid > Tip with switched-off "Glow"s; no colliders; parked under
  the sea at `MothStart` -1250, -2650): about 20 m long, wings 64 m across (gold, red edges, green eyespots), dressed as an
  elf (green tunic, fur collar, belt and gold buttons, a red and white striped abdomen and legs, curled green shoes, pointed ears, a
  floppy hat with a bell). Her own orders ("M1|...") go through a second `SyncedString` in `DinoControl` ("moth orders",
  `PublishMoth`): **a script change, so the Dinosaurs pack's build must export `WinterWalkScripts.dll`** (it did: no "Could not
  write"). **Timetable:** she comes `MothOffsetMinutes` 5 after each of his arrivals (when he goes from away to about), never before
  her own defeat cooldown (`mDefeatedUntil`), from the sea south of the isle; roams `MonsterRoamMinutes`, then flies out 650 m
  beyond the nearest edge of the isle's box and is gone `MonsterReturnMinutes`; defeated she falls burning, lies, sinks and stays
  away `MonsterDefeatMinutes`. **Flight:** always in the air, legs of 120 to 600 m at `MFly` 24 m/s, 40 to 110 m over the ground,
  the summit one in three, toward him one in three while he is about (that is how they meet). **Attack** (every 12 to 25 s, like
  his breath): she hovers, her eyespots light (`MCharge` 1.8 s) and she throws a storm of golden scales (`MStorm` 3 s,
  `MonsterFire.Scales`: Ember particles streaming at 38 m/s) at whoever provoked her (noise within `MonsterHears` 50 m, or a
  hit, through the same reports as his) or the ground ahead: a player there is caught as by his fire, a dinosaur knocked out,
  nothing burns. `MothMaxHP` 520; light guns (checked after him: a beam that strikes him does not reach her) and missiles (15 % of
  her life) hurt her; she heals as he does. **The fight** (`DinoDriver.Fight.cs`, host only): when both are about, he is ashore on
  his feet (his approach done, on ground 2 m and more up, not flying, leaving or breathing fire) and she is not leaving or
  throwing, within `FightRange` 220 m: his planning stops (`MonsterHost` breaks while `FightOn`), she flies to a ring round him
  (`FightRadius` 62 m, `FightHeight` 42 m) and they trade blows, his first: his fire at where she hovers (no burns: in the air),
  her dive at his chest (`MDive` 44 m/s, wings swept, legs forward, a thump) and climb away to the ring's far side, or a turn of
  the ring and her scales at him. Blows land from a pending list when they arrive (never a future `hitAt`); she tumbles and burns
  (`Kindle` on her wings for 4 s from any of his breath within 14 m of her), he staggers, roars, faces her and raises his arms
  when she comes within 34 m (MonsterShow, behind `FightOn`). The winner is drawn at the start weighted by their lives, has the
  last blow (7 or 9 blows if he wins, 8 if she does), the loser's blows sized to end them on it, the winner losing up to 45 %;
  players' shots count too; a watchdog ends a fight past `FightLongest` 150 s. Then the loser dies their usual death, the winner
  goes on, and no new fight for 90 s. Tests (host, `set?path=WinterWalk.DinoDriver.X`): `MothTestArrive`, `MothTestHere` (hangs 25 s
  over -760, -900 at 55 m), `MothTestAttack`, `MothTestHit`, `MothTestLeave`, `MothOff`; `FightTest` (him ashore at the plaza, her
  over him: the fight starts on the next tick), `FightTestWinner` 1 / 2 / 0; `MothState`, `MothLast`, `MothHP`, `FightState`,
  `FightLast`. Tested alone on 2026-12-09: she was found and timed 5 min after him (10.7 against 5.6 min at the start); flown
  over the isle (`shots\moth-*.png`); provoked by `TestNoise` and her storm caught the test player ("Mothra's scales", woke at The
  Tree); a test missile from the camera struck her (520 to 442); sent away (gone out to sea in 42 s) and brought in from the sea;
  a fight won by him (9 blows, she 520 to 0 on the last, he kept 330, then went on) and one won by her (8 blows, he 600 to 0, she kept
  286 and flew on). Not tested: a second player (her orders and the fight as a friend sees them), a real light gun's beam on her
  (the pick-up kept missing; the missile's test of her bounds is the same `MothRay` the guns use), the fight's start in an
  ordinary walk rather than `FightTest`. **No sound of her own:** only his fire's sounds and `FireSound.Hit` for a dive's thump.
- **Monday's walk log (`session-20261207-200841.log`, this PC a joiner) is gone**: the game keeps twelve and that night's
  release tests made twelve more; its F8 marks went with it. What its tally lines still said and was never looked at: 20 Il2CppInterop
  "native->managed trampoline" NullReferenceExceptions in one burst at 20:18:44 (source unknown, no stack kept; seen once, 3 s
  before three "there is already and contact modification for binoculars" warnings, so likely someone using binoculars),
  two "SNAPSHOT: jump pressed but no jump" (20:21, 20:23), six "did not find matching peg tile data for group: NoPropGroup".
  None reproduces in the test sessions since. **Copy a walk's log out of `WinterWalk-logs` the same night** if you want to read it later (forty are kept now, not twelve).

## From the players' walk of 2026-12-09 (this PC a joiner): fixed, tested alone, NOT yet played by a group

These replace what the older notes above say of the same things.
- **Shared network ids are checked, not assumed** (`winterwalk\SharedIds.cs`, the link `unity\Assets\PuzzleScripts\SharedIds.cs`
  on The Tree pack; the user: "generalize the shared state system so that bugs like this do not happen as a rule", after
  Light the Tree's lamps lit for the host alone). After each build every PC lists every ticketed component (PeckSwitch,
  TrackedPeckState, PlayerPose, StickyPlatform, PropHome) under each puzzle's root (not the radios, which Radios puts right
  itself), named by path (with an ordinal among same-named siblings), kind and ordinal; the host publishes a count and a
  hash by puzzle; a joiner whose hash differs asks for that puzzle's list, moves its parts to the host's ids (re-registered
  in the TicketOffice) and asks the host to send the puzzles' state again (`JoinFlood.AskResend`); a puzzle with parts on
  one PC only is settled after one exchange. A game object arriving with an id one of ours holds (a Harmony prefix on
  `TicketOffice.AddTicket`), or already sharing one at the scan, keeps it and ours moves (on the host to a free id from
  63000, on a joiner by telling the host). Config `[General] SharedIds`. Tests: `SharedIds.TestSelf` k (k parts moved to
  wrong ids, then put right through the joiner's path from the host's own lists: 12 of 12 moved back), `TestDump` (every
  part to `Z:\Temp\claude\BigWalkMods\ids-dump.txt`), `TestShift`, `State`, `Last`. What it found: **the SDK's list of
  the game's ids counts three of the five ticketed kinds** (not seats' poses and moving platforms), so `WinterIsle.tickets`
  lacked 192 ids, 17 in the puzzles' range; the joiner's "Duplicate ticket 2583" that night was one of them. The list is
  now made with all five (`SdkSpeedups`' dump; `tools\tickets.ps1` run again: 6,945 ids). And Hold the Star's gourd box kept
  the game's spawn gourd box's id (1478): the SDK copies some game objects without new ids; the check moves such parts.
  Light the Tree's real cause was not proven (both PCs ran the same version; within one lobby size the numbering agrees).
- **Orders texts are read back before they are sent** (`winterwalk\OrdersCheck.cs`): the monster's and Mothra's (decoded with
  the joiners' reader, encoded again, compared). Mothra's reader wanted 20 fields where her writer wrote 19, so no joiner
  ever saw her. Other channels (dinosaurs, trains, planes, the mine's hold, bolts and hooks) are not checked yet.
- **The monster and Mothra hunt whoever they can see** within `DinoDriver.MonsterSees` 150 m (rays from his head, her body;
  players, carried things and triggers do not hide anyone; ground, cabins and rock do), for `MonsterProvoked` 40 s after
  they lose sight; a calm walk or flight turns for the player at once; while hunting he breathes fire every 5-10 s (9-22
  calm) and she throws her scales every 6-12 s (12-25). A player just caught is spared for `SpareSeconds` 45 (they wake at
  a tower on the lowland he roams). Tested: he saw the test player at 105 m and came on, drawing breath.
- **Planes** go back to their stand after `PlaneDriver.RestSeconds` 900 s with nobody within 30 m (it was 30 s).
- **Thin Ice:** the blindfold guard's box stops at 4.5 m over the root (a player on the jetty); it ran to 31 m and put out
  fliers. Five `BlindWatch` boxes in the pits (`requireSighted` false) put anyone who falls in back on the entry landing
  ("Landing Return"); a sighted player in a pit is put out by the guard first. North and south of the pond nobody is put out.
- **Discs** (a straight, stable putter since 2026-12-24: `DiscModel.cs`, "The changes of 2026-12-24" below; the air's numbers here are the old disc's) (`DiscGolf.cs`, from 62 real throws in that walk's log): the game lets a thrown thing go 30 to 46 degrees up; a
  disc now leaves at that angle less `ArcOff` 28 (held to -8..22), at the game's speed times `Power` 1.1 (was 1.5); a let-go
  slower than `MinThrow` 4 m/s, more than `ThrowCone` 70 degrees off the thrower's facing, or steeply down is a drop: no
  flight, at most `KnockMax` 3 m/s. On the snow a disc is damped `SnowDamping` 4 a second (a kick: a metre or two). In the
  first `Grace` 0.3 s a bump that is not the ground is not a landing. Air: CL 0.15 + 1.5 a, CD 0.05 + 1.6 (a + 0.05)2,
  stalling past 0.35 rad; worked out offline (`20 m/s at 5-10 deg: 55 m; 26 m/s: 90 m`); 12 m/s in the game: 16 m.
- **Skiing** (`SkiDriver.cs`): the skis turn towards the look at `SkiTurn` 3.1 rad/s (a board `BoardTurn` 2.4) and at most
  `SquareMax` 95 degrees from the way the rider runs; each step the edges take away up to `Grip` 14 m/s2 (a board 11) of
  the speed across the skis (in line: a carve keeping speed; across: a skid, a hockey stop); friction `Mu` 0.05 (board
  0.06, loose snow 0.09) times the weight, air `AirK` 0.004 v2, a cap of 40 m/s; the worn model shows the skis, not the path.
  `SkiDriver.Speeds` reads slope, speed, the pull across and the skid. At 9 m/s2 a rider at 27 m/s could not hold the runs.
  Tested: 20-28 m/s down the face's steep top carving at about 1.1 g. The rec.py ski start (-1427.5, -1414.9) is off the
  sheet since the summit moved; a point well inside it: -1610, -1460.
- **Jetpack:** taken off by holding drop `JetpackDriver.TakeOffHold` 1 s with empty hands (a tap took it off; drop is the
  right mouse button). Not tested whether the host's accidental drops were ours or the game's. A jetpack in the belt's
  slot leaves the backpack group meanwhile (`OtherGear.Groups`): a joiner's game warned "backpack has no child home" every
  frame, 199,000 times that walk. The debug log writes a line its first 100 times a minute, then counts it.
- **Radios in moving vehicles** (`winterwalk\PhysicsSync.cs`, `Radios.cs`): the mantrips, trains and lift cabins are moved by
  their transforms, so their colliders lagged a physics step (`Physics.SyncTransforms` after placing them now), and a seated
  rider's view trails a moving vehicle (0.9 m at 20 m/s), so a look down at the radio passed under its switch; vehicle radios
  have a second click box reaching down and back towards the seats. Tested at 16-20 m/s: the reach finds Mantrip 1's radio
  and holding use sends.
- **Animal sounds** (`winterwalk\IsleFauna.cs`): the base game's own scatter calls (`AmbiencePlayer.SoundData`, 69 by biome:
  `IsleFauna.TestList`) by a table: woods (woodland chirp, quiet, sing, magpie, kookaburra), shore (gulls), open (heath,
  marsh), high (quiet magpie, heath); no crickets or frogs; at night only the quiet calls at `NightRate` 0.3; by how much of
  each ground lies round the listener (`SnowClimate`), thinned in a blizzard, none indoors or underground, only well onto the
  isle. Played through the game's `AudioRandomContainer.Play` (its buses and sliders) 15-60 m round the camera (the game's
  containers reach 0 m: its positions are baked). Not heard by anyone.

- **Tower gates** (`winterwalk\Unlocks.cs`; the user, 2026-12-09: "proper progression gates for the jetpacks (unlocked after
  completing all of the islands towers) and planes and all other traversal mechanics. None should be usable at all by the
  players until they unlock the appropriate towers"; they chose that the gates follow the towers). Airport tower complete:
  planes (the hangar, and every plane's seats can be clicked; PlaneDriver flies nothing before). The Tree complete: the
  gondola and the ski lift. **Open from the start** (2026-12-12, the user: "ungate the cast iron pizza teleporter", "ungate
  the skis and snowboards"): skis and boards (`Unlocks.Skis`), the pads to Cast Iron Pizza (`Unlocks.Teleports`), riding the
  dinosaurs (2026-12-10). Mine tower complete: the mantrips run; while shut they stand in the stations' open track
  (`MineDriver.ParkTime`: mantrip i at a stop, the six surface stations first, then the hall and the cavern's halt; the user:
  "I could see some of the mantrips but not others": until then they stood where the running timetable put them, most in the
  tunnels). Train tower complete: trains. The summit's shown plinths half full: the hookshot.
  Every shown plinth of every tower full: jetpacks. A tower is complete when every plinth of it shown in this walk holds a
  gourd (`Towers.Filled`; the summit shows what is left after the other four's twenty: 11 on the test save since the Fight Club became a puzzle on 2026-12-10, 10 before). Every PC
  counts once a second; the host publishes the mask ("U1|mask|counts") through The Tree pack's SharedIds link ("unlocks")
  and every PC goes by the host's once heard. **Locked gear is seen** (2026-12-12, the user: "they should be visible to all
  players but unusable until the correct tower is unlocked"; until then it was hidden, colliders off, on every PC): a locked
  hookshot can be carried and does not fire (`HookshotDriver.Fire`), a locked jetpack is a plain thing in the hand
  (`GearItems.JetpackOf` gives none while locked: not strapped on, not drawn on the back, not fired, no fall spared). Tests: `Unlocks.ForceAll`, `ForceMask` (1 planes, 2 the Tree's, 4 mantrips, 8 trains, 16 hookshot, 32
  jetpacks; -1 off), `State`; the drivers' `ForceOpen` still open their own. Tested: each bit opens only its own vehicle;
  the jetpacks' present empty locked, a jetpack in it unlocked (`shots\lock-jet-*.png`). Tested on 2026-12-12 with nothing
  unlocked: skis, boards, a jetpack and a hookshot seen in their places (`shots\gate-*.png`), a pair of skis picked up with
  the game's use and worn, the plaza's pad to the pizzeria, the six mantrips standing at six stations
  (`shots\mantrip-parked.png`). Not tested: real gourds filling a tower to the unlock, a joiner reading the host's mask, a
  locked jetpack held (its present's walls kept the test player's reach off it; the code's one path is `JetpackOf`).

- **Prop hunt since 2026-12-24: a ping, not an outline; low railings; crawl space** ("The changes of 2026-12-24" below; what the next two paragraphs say of outlines, 1.7 m railing colliders and the racks' lower shelf is the way it was).
- **Prop hunt since 2026-12-16** (the user: "hiders should be highlighted after 30s of not moving by default. Once they move more than 5m, they are hidden again for 30s"; "The button to initiate the
  game as the seeker should be in the hut, not clicking on the 'seeker' logo"; "Remove the limit on guesses"): `OutlineAfter` 30 and `OutlineMove` 5; "Seeker Plate" is now a red button on the booth's
  back wall, for players standing in it only ("Seeker Booth Room"; `RayBox` asks nothing of walls), and it gives up from `GiveUpAfter` 5 s into seeking, never while hiding; a wrong guess costs nothing, the
  MISSES switch has nothing or 30 s off the clock, and the n + 1 tries are gone (the lamps over the booth light only when the seeker has won). What the paragraph below says otherwise is the way it was.
- **Prop hunt** (`unity\Assets\Editor\Puzzles\PropHuntPuzzle.cs`, a scenery pack; `winterwalk\PropHunt.cs`;
  `unity\Assets\PuzzleScripts\PropHuntControl.cs`; the user, 2026-12-09: "one player signs up as the seeker (and is blinded
  for 60s) while the other players assume the appearance of common warehouse objects ... in a large warehouse at the
  summit. The hunter gets n + 1 tries to guess, where n is the number of players. If he fails, hiders win"; they chose
  hiders who move as their object and line up when still, a disguise copied from the object looked at, no clock). **The
  summit's third lobe** (`WinterIslePuzzle.PropHuntSpot`, 72 m from the summit at 300 degrees, `PropHuntReach` 30 m) is in
  the mountain's top function and is one of the island's own flats at the summit's level (600.5 m): **the island levels
  no scenery pack's site** (`Cli` leaves `PuzzleType` 2 out of `OtherSites`), so the first build stood the warehouse 50 m
  down the cliff. **The warehouse** (rebuilt 2026-12-10; the user: "much larger, much denser, highly detailed ... The
  ceiling should be higher, there should be some verticality"): 52 x 50 m, 20 m to the eaves, its middle 75 m out
  (`PropHuntPuzzle.Out`), its doorway facing the summit. It stands on the lobe's ground as the island already had it (level
  from 48 to 100 m out, about 52 m across): making the lobe bigger moved the ground across the mountain's whole south
  side, the ski face and five puzzles' sites (the slopes there are at the 58 degree limit, so a wider top widens the whole
  flank), or, with flats alone, left sheer square-edged cliffs, so the island was left alone and a dressed-stone plinth shows
  where the ground falls at the back corners. **The floor is 0.75 m over that ground** (`F`): the island planted its drifts,
  grass and a rock round the first, smaller warehouse only, and through a floor 0.25 m up drifts stood 20 cm and grass 0.8 m
  (`WinterIsle.dressing`, `.drifts` and `.scatter` beside the plugin say what lies where); an electrical cabinet and a
  compressor stand over the two that still would. An apron with a 3 m ramp meets the summit's snow. Over the canopy the name board (11 m, its foot 3 m over the canopy so it shows from the
  summit; on a dark framed backing, warm marquee bulbs round it) and over that a fir wreath 4.3 m across (`Wreath`: 1,500
  tapered needle sprays over a torus core, cones, berries, baubles, a velvet bow with swallow-tail ends, warm lights wound
  through it, snow only on its top's upward sprays: the shell's Snowy material snows on whatever faces up unless the colour
  is `Kit.Dry`). (Its light strings changed
  with it; the island's glow map baked them on 2026-12-10, and the modules' on 2026-12-12.) Four levels: the floor (docks,
  packing, a conveyor, a forklift, the booth, a tree, the equipment bay between the two pick modules (2026-12-10, the user:
  "removing a set of shelves and adding some more warehouse equipment/objects instead": a charging bay with a reach truck and
  an order picker at their chargers, a scissor lift raised under the catwalk's platform, a cardboard baler, a ride-on scrubber,
  a rolling stair, staging lanes); bulk storage, a cage, a break room, lockers and a tool cage under the decks), L1 at 5 m (the
  back mezzanine and the side block's first floor with a glazed office), L2 at 10 m (the back tier and the side block's top),
  L3 at 15 m (catwalks along the right wall and across over the modules, with a platform). **The pick modules** (2026-12-12,
  the user: "Redesign the warehouse to have more of tiered mezzanine structure throughout; players can't easily access the
  tall storage racks, making them somewhat pointless"; they chose pick modules where the racks stood and terraces up the
  side wall): two, where the four rows of 9.6 m pallet racking stood (`ModX` -16 and 5.8), each 13 m across: an outer walkway
  (1.4 m), a double row of racks (2.2), an aisle (1.8), a row, an aisle, a row, an outer walkway; six bays of 2.8 m (z -11.2
  to 5.6) between a back and a front walkway. Grated walkways at F + 2.5, 5, 7.5 and 10 over the aisles, the outer walkways
  and both ends; the top one covers the whole module (its roof, with goods in clusters). Every rack face has two shelves a
  band of 2.5 m, the lower level with the walkway (`ShelfY`), so every shelf is within a hider's reach; what stands on a shelf
  fits under the one above (`Fit`, `ShelfClear`, from the kinds' measured models). Before each module a switchback stair
  tower (four flights of 2.5 m at 20 degrees in two bands, landings at alternate ends; its foot is reached under the first
  landing, from the module's outer side). The west module joins the back mezzanine and the side block at L1 and the side
  block at L2 (a filler deck x -17..-16); the east module the back mezzanine at L1 and the back tier at L2 by a bridge from
  its roof. **The terraces** where the ramp was, between the east module and the right wall, z -14 to 4: three steps of 2.5 m,
  decks on columns with each riser's face over the one below (the first level with the east module's first tier and joined
  to it, the second with L1 and running into it, the third with a balcony at its front); stairs floor → first step, first
  step → L1, second step → balcony; shelving against every riser and the wall; the floor runs on under them. The side fire
  door moved to z 8.5. Other ways up: three straight stairs at 20 degrees (L1 to L2, L2 to L3 up the right wall, L3 to L2
  over the side block); the floor-to-L1 stair by the side block went with the ramp. A stair's steps are drawn only and
  players walk on a smooth hidden slope ("Warehouse Solid", collider only); every edge is railed, the railings' colliders
  1.7 m high ("Hunt Clear Rails", which the seeker's guess looks through). About 1,290 things in 30 kinds (the
  first twelve as before, then Cable Reel, Gas Bottle, Tyres, Toolbox, Bucket, Sacks, Jerry Can, Present, Filing Cabinet,
  Office Chair, Pallet Jack, Wrapped Pallet, then IBC Tank, Roll Cage, Bale, Water Cooler, Floor Fan, Safety Barrier: the
  same list, in the same order, in `PropHuntPuzzle.Kinds` and Winter Walk's `PropHunt.Kinds`, which may only grow at its
  end): each an empty "Hunt Prop <Kind> <n>" with a box collider, what you see of it merged with the others in
  its cell; the kinds' models ("Hunt Kinds") are made from the same triangles, so a disguise looks like the rest. **No
  collider may enclose a thing**: a hider's use and a seeker's guess stop at the first collider, and one closed box round
  each shelving unit hid every thing on its shelves (about 200) until shelves and posts became colliders of their own. The
  build checks it ("N of M things no ray reaches": from four sides and from above, the first collider met must be the
  thing on at least one ray; it names any it finds with its place); things set down in a cluster keep 1.25 m apart.
  **The inside is realistic on purpose** (the user, 2026-12-10: "somewhat incongruous with the rest of the game's
  textures, being detailed and realistic where possible", "some darker corners"). It is drawn with `BWM/Warehouse`
  (`unity\Assets\Shaders\BwmWarehouse.shader`): a texture array of 24 layers (`tools\warehouse_art.py`: concrete floor,
  liner sheet, painted steel, rack uprights with their slots, galvanising, grating, chequer plate, hazard stripes,
  chipboard decking, rubber, plastic, cardboard, pine, stretch film, fabric, brushed metal, carpet, blockwork, GRP,
  wrapping paper, a sheet of decals, sacking; 1024 px a layer, albedo with gloss in alpha and a normal map, BC7; the PNGs
  are not committed and `bwm.ps1 build` paints them again when the script is newer), each face carrying its layer in its
  second UV and its place in metres over the layer's size in its first, worked out in the shape's own frame
  (`TBox`, `FaceQuad`, `Tube`, `Frustum`, `Ring`: so a thing's texture travels with it and a disguise matches); a plain
  colour where a surface is passed is painted steel of that colour (`Sf`). Labels, signs and prints are quads of the decal
  layer (`Decal`, `Pic`; names only: aisle letters, pictograms, barcode labels, "NORTH POLE LOGISTICS"; the aisle boards stand
  on the modules' roofs). **Its light is
  baked** (`BakeLight`, 4 s in the build): every lamp (`Lamp(..., kind, power, range)`: 1 a high-bay aimed down in a cone,
  2 a tube under a deck or ceiling, 0 bare) lights a grid of points every 0.5 m over the inside where a ray reaches it past
  the colliders (decks, racks' shelves and uprights, walls, things), as a real light falls off; a sixth of it blurred is
  the fill, plus a faint floor everywhere (`Floor0`), and daylight from points on the roof lights, the light bands and the
  doorway; points inside solids (a ray that takes back faces stops sooner than one that does not) take their neighbours'.
  Two `Texture3D`s ("Warehouse Light A/B"); the shader looks them up at the pixel's world position 0.3 m off the surface,
  so a disguise (a loose copy of a kind under "Prop Hunt Disguises") is lit exactly as the real things beside it (tested:
  a dummy barrel in the darkest corner by day and at midnight). The lamps' real lights still exist for players: RoomLights
  gives a marker with "baked" in its name a culling mask without our layer 10, so they light the game's own surfaces only,
  at `RoomLights.Baked` 0.25 of the marker's intensity (2026-12-12, the user: "The bloom is too strong on characters,
  washing them out"; their F8 mark: two players glowing white with a halo. From the player's own camera the test player's
  hands glowed white-yellow under the aisles' tubes at full strength, were dark at 0 and looked as they do outdoors at 0.25;
  the room itself, lit by its bake, does not change. Cutting the sky's ambient indoors, `SkyDriver.IndoorSky`, and taking
  players off the light probes were tried first and changed their look by a few per cent); a torch or the monster's fire
  still lights ours. Tubes hang under every tier's walkways in the aisles and over the outer walkways (one in five out), high-
  bays at 13 m over the modules' roofs and the terraces. Dark corners come from where the lamps are and where they are not (some
  fittings are drawn out, `DeadLamp`), not from the light's level: the game's auto-exposure undoes any overall scaling
  (`PropHunt.LightGain`, `FillGain`, `SkyGain` change it live for tests, and show it). Cells of about 13 x 12.5 x 5 m,
  culled beyond about 580 m (`LODGroup`); meshes welded (UVs, layers and tangents kept) and only drawn: about 895k vertices
  (690k before the modules), 104 room lights (79 lit), a pack of about 46 MB (the arrays), 164 fps inside at Very High
  (this PC's ceiling) looking at the modules. Winter
  Walk takes the game's fog away while the camera is inside (`PropHunt.Indoor`, Plugin.cs, as the cavern's `Cave`): the
  hall's far end stood in a blue haze. Judge it from the player's camera (the companion's `shot?file=x` with no camera, after a
  teleport and a jump so the player stands; `Z:\Temp\claude\BigWalkMods\ph\view.py` does this from the room's frame). Walked with the game's input
  (`Z:\Temp\claude\BigWalkMods\ph\climb.py`: 0.5 m steps through the room's frame, the height at each point; `tools\perf\walk.ps1`
  counts a point reached from 4 m and cut across the switchback's rail): the west tower floor to roof, the terraces floor to
  the third step, the east roof over its bridge to L2, L1 into the west module's second tier and out to the side block,
  never stuck, at each level's height (2026-12-12); the old ways (2026-12-10): all the stairs, both catwalks, the doorway. The seeker's booth with
  the board "SEEKER", the plate players press use on ("Seeker Plate", an empty whose scale is its box) and nine lamps
  ("Hunt Lamp k On/Off") are inside to the right of the doorway; "Indoors Warehouse" (the whole shell, to the ridge) stops
  the snowfall and is the round's "inside". Vertex colours are written `.linear` (cardboard came out grey). **The round**
  (the host decides; "P3|phase|t0|seeker|players|found|disguises|winner|seekSeconds|missMode|outline|deadline|
  outlined" through PropHuntControl, checked by OrdersCheck): use on the button inside the
  warehouse signs up (every other player inside then hides; tries = players + 1, the seeker counted); hiding `HideSeconds`
  60: the seeker's own PC holds its screen dark and keeps its player in the
  booth; a hider presses use on a warehouse thing within `DisguiseReach` 2.5 m and every PC hides their model (renderers
  under their PlayerCharacter, kept off) and draws a copy of that kind at their feet, **turned as they look** and bobbing as
  they walk (2026-12-13; the user: "the prop models ... should rotate with the players' viewport, so they can orient
  themselves realistically in the warehouse": a player's character turns with their view, measured live: character, body
  and camera all at 39.4 and then 332.5 degrees after the look stick, and the game sends that turn to every PC, so every PC
  turns the copy alike and nothing is sent; `TurnRate` 900 degrees a second smooths other players' turns, which arrive in
  steps), sitting still after `SnapAfter` 0.6 s and settling square to the warehouse if its player looks within
  `SquareWithin` 8 degrees of it (a box lines up with its shelf; until that day it turned the way they walked and always
  snapped to the nearest quarter turn); seeking: the seeker's use within `GuessReach` 8 m tests the
  disguises' boxes, then decoys' colliders (a wall in the way: nothing): a hider found, or a wrong guess; all found: the
  seeker wins; the plate again: the seeker gives up; a hider leaving the warehouse is out, the seeker leaving ends it for the
  hiders; over for `OverSeconds` 15 (lamps all lit for the seeker, dark for the hiders). **The clock, the switches, the
  outline** (2026-12-12, the user: "Seekers in prop hunt have too little time. Should be ten minute rounds after the blind time
  expires by default, with configurable switches within the warehouse to change how the game works", and "If hiders sit for
  more than 120s, there should be a faint outline around them until they move 10m or more. This is also a toggleable option";
  they chose 30 s off the clock for a wrong guess, switches for seek time, wrong-guess cost and the outline, and an outline
  everyone sees, through walls): seeking ends at `deadline` (the end of hiding plus the seek time, 10 min unless switched);
  the time run out, the hiders win. A wrong guess costs by the misses' rule: nothing, `MissSeconds` 30 off the clock (the
  default) or a try (no tries left: the hiders win; the tries' lamps over the booth light in that rule only). Beside the booth
  a board of three buttons ("Hunt Switch Seek/Miss/Outline", empties whose scale is the box), each named over it (SEEK TIME,
  MISSES, OUTLINE: `tools\sign_art.py`) with lamps under the name ("Hunt Set Seek 1".."4" lit up to the choice of 5, 10, 15,
  20 min; "Miss 0".."2" one of three; "Outline 1"); a press between rounds (use within `PlateReach`, inside) turns that
  setting on, for the walk. **The switches' boxes test the eye's ray with `InverseTransformVector`**: with
  `InverseTransformDirection` (no scale) a look from a step aside pressed the switch 0.95 m to the side (tested both). Over
  the booth the clock (MM:SS, "Hunt Clock d a".."g" seven segments a digit): the time left while seeking, the hiding's while
  hiding, the seek time between rounds. Left of the switches the rules' board ("How To Board"/"How To Rules" read with use,
  BoardReader; its lines in `howto.json`). The camper outline: a hider (dummies too) within `OutlineMove` 10 m of where they
  were for `OutlineAfter` 120 s is outlined until they move 10 m from that place; every PC draws a copy of the disguise's
  mesh grown a few pixels about its middle in the pack's "Hunt Outline" material (`unity\Assets\Shaders\BwmHuntOutline.shader`:
  back faces only, ZTest Always, added: a faint golden edge and haze, seen through racks and walls). Tests
  (host alone): `TestSolo`, `TestSeek`, `TestDummyKind` k with `TestDummyX`/`Z` (a dummy hider in the room's frame),
  `TestSwitch` 0/1/2 (as if that switch were pressed: an int, the companion cannot set a string), `MissSeconds`,
  `OutlineAfter`, `OutlineMove`, `HideSeconds`,
  `TestHider` k (a round with a dummy seeker, this PC's player hiding as kind k), `TestGuess`, `TestReset`, `State`, `Last`;
  `TestDummyY` puts a dummy on a deck (metres over the floor). Tested alone on 2026-12-10 in the new warehouse: dummies tagged
  on the floor from L1 through the railing, on L1 and on the catwalk's platform (the seeker won), a wrong guess at a cable
  reel on the catwalk (a try gone), this PC's player dressed as an office chair on the catwalk still inside, a toolbox
  copied off a cage shelf with the use ray and a box on a cage shelf guessed (a try gone). Tested alone on 2026-12-12: the
  switches pressed with the game's use, square on and from a step aside, the clock counting the seek time down
  (`shots\wh2-clock-seek.png`), a wrong guess taking 30 s, nine misses running the clock out (the hiders won), the tries' rule
  (a miss took a try, two lamps lit: `shots\wh2-tries.png`), "costs nothing", a dummy outlined after `OutlineAfter` (15 s for
  the test) and seen through the racks (`shots\wh2-outline-*.png`), tagged from the first tier's aisle (the seeker won).
  Tested alone on 2026-12-09: sign-up, the dark screen and booth, a dummy hider tagged (the seeker won), three misses (the
  hiders won), this PC's player dressed as a crate and walking (`shots\ph-hider*.png`, `wh-*.png`). Not tested: a real
  second player (their disguise on another PC, voices), the lamps seen lit, sitting through a full 60 s.

## The engineering pass of 2026-12-12 (Codex's plan, finished by Claude; tested alone, NOT yet played by a group)

The user had OpenAI's Codex (its model "Astra") write a plan, "Big Christmas Walk: Professional Polish & Engineering
Roadmap" (`C:\Users\Jake\.codex\plans\...\PLAN.md`; the user's choices: first-load stutter and backend reliability first,
then tooling, skiing ("better carving, weight, jumps and landings while keeping current controls") and the players' install;
"public publication remains a separate decision"). Codex built most of it and stopped at its usage limit; Claude checked it
in the game, committed it and finished it. The regression ledger (`docs\regressions.md`) says what was checked and what is
not; `docs\engineering.md` is Codex's engineering guide.
- **Walk start-up** (Codex): `winterwalk\WalkRuntime.cs` (a walk's generation and phase: Outside, WaitingForPacks,
  SettingUp, Ready, Degraded; `CanDiscover`; `Roots()` the packs' roots; `Find(name)` cached among the roots' children,
  `GameObject.Find` only as a fallback; `Warn` rate-limited), `Setup.Turn` (Plugin.cs) lets drivers set up while the start
  fade holds until `BudgetMs` 12 of a frame is used, `PackTrace.cs` (Harmony timing of the SDK's `OpenBundle` and
  `LoadPrefab` per pack: "[pack]" lines), `Driven.Available(driver)` (who may move the player: a plane, then a ride, then the
  hookshot, then the jetpack over skis). Measured by Codex: the fade released 9.3 s after the walk began (12.9 before).
  **Two hitches of ours after the fade, fixed by Claude:** BoardReader walked every transform of every pack every few
  seconds (67 to 110 ms; it now looks only among the packs' roots' own children for "How To Board"), and the debug log's
  shader check (`Census.Shaders`, every renderer: 83 to 142 ms) ran 25 s into every walk; it now takes a set-up turn while
  the fade holds. The frames over 50 ms in a walk's first 20 s (16 before and after Codex's change) are nearly all behind
  the black screen: the SDK's build frame (3.7 s), the game's own spawning and the drivers' set-up turns (radios 228 ms,
  dinosaurs 83). **The loading screen** is black with a small snowflake pulsing in its lower right corner
  (`StartFade.Snowflake`, drawn into a texture in code; `MarkSize`, `MarkPeriod`; `shots\startfade-flake.png`): Codex wrote
  "Loading puzzles...", "Preparing the island...", "Starting the walk..." there and the user chose a wordless mark.
- **The riding model** (Codex; `winterwalk\RideModel.cs`, `RideProfile.Skis` / `Board`; `SkiDriver.Prototype`, live) is
  **everyone's handling** since release 2026.12.12-ce75ed9 (the user, 2026-12-12: "Switch it on for everyone in the
  next release"); config `[General] OldRiding = true` rides as before. (A new setting: every player's file kept
  `PrototypeRiding = false`, the old opt-in, from the release before, and would have held them on the old handling; it is no
  longer read.) The skis turn towards the look with an edge that
  builds over `Transfer` (95 ms skis, 170 ms board), a grip budget that bends the path or scrubs speed, the stick forward
  poles to 4 m/s and tucks at speed, a landing costs speed by its impact and its alignment (`Land`), deep fresh snow drags.
  It adds no energy anywhere (the old handling's pop over a lump does). **A flight has the air's drag and the top speed too** (`RideModel.Fly`, both handlings, 2026-12-17; the user, of
  jumping again and again down the mountain on a board: "exponentially gaining more air", then "it was not being realistically
  limited (although, don't make it *too* realistic, you should still be able to get some serious air)"): until then a flight had
  gravity alone, so a rider who kept jumping left the snow's drag and its 40 m/s behind. Down the Downhill run with jump
  pressed four times a second (`Z:\Temp\claude\BigWalkMods\air\course.py`, `REAL=1 JUMP=0.25`): 37 to 42 m/s and airs growing
  from 1.2 m to 13 m over the snow before, 27 to 29 m/s after (riding it: 29 to 31), most airs 1 to 1.5 m, 4 to 10 m where the
  slope drops away. The jump itself (`JumpSpeed` 4.5) is as it was. No ride gained energy from nowhere before either (speed and
  height sample by sample). Big Air 12 of 12 after it (lips 10.7 to 12.9 m/s: its 0.7 s flight is 0.1 m shorter). `RideAudio.cs`: a snow-edge loop made in code
  (measured: -33 dB in the mix carving at 20 m/s against the isle's ambience of -37; `RideAudio.Level`); `SkiDriver.Cut`
  feeds the spray and the tracks; the worn skis tilt with the edge. Claude added: **an edge brake** (pulled back, the edges
  brake by `RideModel.BrakeShare` 0.55 of their grip: skis hold a pace on up to 42 degrees, a board on 38, and stop from
  20 m/s on the flat in under 3 s; as friction alone a full brake held nothing over 27 degrees), the worn skis turned
  across while braking (48 degrees, a board 70), a stop at an obstacle only after two steps held back (one short step,
  at a seam, cut a rider's speed to nothing), and poling under 4 m/s at 5 m/s2, which works a skier up a short rise of up
  to about 30 degrees (at 3 a test skier slowed by the edge brake stood for good at the foot of a 0.5 m rise where run 0
  joins run 1). Model tests: `tools\tests\Program.cs` (`bwm.ps1 test offline`). **The courses on the groomed island**
  (`tools\ride\`, the test skier holding 7 to 9 m/s on Slalom and 8 to 11 on Downhill; 2026-12-12): Big Air 12 of 12
  (every lane, gear and handling into its window; lip speeds 10.6 to 11.4 m/s old, 11.7 to 12.3 new); Downhill's middle
  lanes 4 of 4 (before grooming every run stalled), its worst case (the outside lanes in turn) 2 of 4, both boards 3 m short
  of row 6's right lane; Slalom's three seeded deals 11 of 12 (2 of 12 before grooming), the new handling's board 6.9 m
  short of row 4's right lane in one. The new handling turns gently for small corrections (its weight transfer), and the
  test skier's steering is all small corrections: its misses are a question for the A/B playtest, not a bug.
- **The runs are groomed** (along their length here; across too since 2026-12-17: "The slopes checked". The user, 2026-12-12: "Smooth all three runs"; `WinterIslePuzzle.GroomRuns`, steps 2b and 3b3):
  no rise along any run from `GroomFrom` 330 m from the peak to above the finish, and no pitch over `GroomPitch` 38 degrees
  (step 2b, before the sites are levelled) or `GroomPitchAfter` 45 (3b3, after the no-walls sweeps, which erode a run that
  passes the top of a drop: run 2 by its start). The middle run had rises of up to 4.6 m (three of about 3 m at 43 degrees
  between Downhill's second and third rows) and a 17 m drop at 52 to 57 degrees, and test skiers in both handlings stalled in
  front of the rises (the old handling then popped them over). How (GroomRuns' comment): strips 2 m apart across each run, a
  pass down and a pass up averaged, banks easing off over `GroomEdge` 12 m; the runs one after another, the middle first, each
  point by the run whose middle it is nearest, a side run handing its ground over to the middle one as it joins; in 3b3 a
  levelled flat is held and a strip starts again where it leaves one. **Each of those rules was a failure first**, all found
  with per-step height dumps (`BWM_ISLE_STAGES` naming a folder: `DumpStage` writes the grid after each early step, trial or
  full build) and `Z:\Temp\claude\BigWalkMods\groom\runcheck.py`, `stagecheck.py`, `crosscheck.py` (rises, pitches and the slope
  across each run, and across Slalom's and Downhill's rows, against the ungroomed island): faded out round sites, a cut run met
  an uncut site as a 3 m rise; weighted together where runs join, or groomed in turn without territories, the runs' strips
  (crossing the same ground at different angles) left rises or levelled shelves (Slalom's fourth row stood on 27 degrees of
  slope across); after the levelling, at 38 degrees, a pass down from Slalom's start clearing filled the run's side by 6 m for
  100 m (a fill on a 34 degree run dies out by a tenth of a metre a metre), and skipping the clearing's bank left its edge in
  the run. Result on the 3 m grid: no rise over 0.5 m on any run's middle or lines 5 and 10 m either side (up to 6.7 m before),
  0 to 2 m of a run's middle steeper than 45 degrees (3 to 65 before), the slope across Slalom's and Downhill's rows as it
  was (Downhill's fourth 16 degrees, from 36). Cut up to 17 m and filled up to 17 m (the old 17 m drop). The mine, the lodge,
  every site and the seams' counts are as before (L2 77, from 76). **Slalom's rows** may now stand on up to 34 degrees
  (`PitchMax`, from 30; gaps up to 36): the steps it found gentle places between are now long even pitches. **Downhill's
  sight lines** ("too late to steer for" in its build's log) were short before grooming too (rows 2, 3, 4, 6); now row 4 is
  seen from 107 m and rows 2, 3 and 6 from 14, 6 and 14 m: the rows' windows do not consider sight.
- **Course tests** (`tools\ride\`): `bigair.py` (each lane, gear and handling: the lip speed and whether the lane's window
  counted, read from the log), `slalom.py SLOW FAST [worst|random]` and `downhill.py SLOW FAST [worst|middle|random]`
  (through each row's chosen lane, the crossing measured against the lane's middle; the test skier is alone, so Downhill's
  pairs light nothing), `pilot.py` (the test skier aims against where it will cross, as a player allows for drift).
  **Never run two of them at once**: both drive the same player (a chained command left a Slalom run going behind four
  Downhill runs and every number of both was garbage).
- **Buildings catch fire** (the user, 2026-12-12: "Allow buildings to also catch on fire when Godzilla attacks them";
  `winterwalk\BuildingFire.cs`, `MonsterFire.Building`): every burn of the monster's breath (`DinoDriver.ApplyBurns`, the host's
  orders, so the same on every PC and caught up for a joiner) sets alight each building within its reach plus `Reach` 3 m:
  flames over the roof, tall over the ridge, licking out of the walls, sparks, a plume, the fire's real light and FireSound's
  crackle for `FlameSeconds` 60 (the user: "~60s"), then smoke for `SmokeSeconds` 80; charred from `CharAfter` 12 s (its own meshes darkened by a
  property block, `CharTint`, and bare of snow: `_SnowLine` 2) until `RepairSeconds` 720 after the fire, as the trees grow
  back. Buildings are found once a walk among the packs' objects two levels down: the island's houses ("Cabin <name>"
  meshes), every drawn building's solid twin ("<name> Collider", charring the look "<name>" beside it) and the puzzles'
  hand-drawn "... Dressing" meshes, if their box is building-sized (3 to 40 m across, 25 for a dressing, 2.5 m tall; no
  vehicles): 30 on 2026-12-12. Tests: `BuildingFire.TestNearest` (the building nearest this PC's player, on this PC alone),
  `State`, `Last`, `Known`; `MonsterFire.BuildingFierce` (live, how many flames). The whole building is ablaze (the user:
  "The entirety of the cabins should be set ablaze, not just a few spots"): a cabin of 80 m2 throws some 125 tongues a
  second over its roof and 80 up its walls, with more out of its doors and windows (the first version threw 17 from its
  roof: a few candles on the ridge). Tested alone: a cabin set alight by the test switch (`shots\bf2-*.png`, 5 to 90 s:
  ablaze by 4 s, out by 61), and by the monster's own breath aimed at the test player beside hamlet cabin 7 ("Cabin
  Hamlet 7 caught fire ... 1.8 m from the burn", `shots\bf3-monster.png`). Not tested: a friend's PC showing the same.
- **Dismounts** (Claude): off a dinosaur's saddle or a lift chair the game's faller still counted the fall from where the
  player last stood and sat them down for good once the 1.5 s of ignored falls ran out; both dismounts now call
  `PlayerFaller.ClearNextFall()`, and a dinosaur puts its rider on the clear side that has walkable ground.
- **Tooling** (Codex; the Commands table above): `doctor`, `validate`, `build-changed [-DryRun]` (any change to shared
  builder code, such as `WinterIslePuzzle.cs`, makes every pack stale: 38), `test`, `bench`, `compare`, `report`,
  `verify-package`; `build-all` builds WinterIsle first. Python: `tools\pipeline.py`, `checks.py`, `bench.py`, `release.py`,
  one companion client (`tools\record\client.py`), `tools\requirements.txt` for a `.venv`.
- **The players' install** (Codex): `tools\install\Transaction.ps1` stages every file, hashes it, journals what it will
  replace and copies the old files aside first, so an interrupted install or uninstall is put back by the next run of
  either; paths outside the mod's own are refused (`Get-BcwPath`), and the game's exe is held open (locked) meanwhile.
  `runtime.json` pins BepInEx, .NET and the SDK by SHA-256; `release.py` stages only what it lists and writes
  `manifest.json`; Send-Logs asks before adding screenshots and says what the zip may contain. All 283 files the old
  installer recorded on this PC pass the new one's path rules.
- **Measured after it all** (2026-12-12, release 2026.12.12-8a663c4): the fade released 9.5 s into a walk (12.9 before
  Codex's work), no frame over 100 ms in the minute after (`bench startup`); the twelve viewpoints 153.3 fps on average, the
  lowest w1 at 106.8, within 5 % of Codex's run at every point (a first pass flagged w1 and w4 at -6.6 and -5.8 %, a second
  did not: this PC was near its memory limit). The release's own Install.ps1 over this PC's 538d39e: all 283 files as its
  manifest says, `BepInEx.cfg` left as it was, the `CpuAffinity` line kept, the menu 9.6 s after a Steam start; its
  Uninstall.ps1 on a copy of the folder put back the three files from before the first install, kept settings and caches,
  and left empty folders (the old uninstaller removed them; fixed after the release: Uninstall.ps1 removes the mod's own folders
  once empty). The debug log's shader check waits for this walk's puzzles to be built (WalkRuntime's stage), not just for
  CanDiscover, which opens 8 s into a wait and would have caught a slow joiner before its packs.
- **Lighter frames** (the plan's P2, 2026-12-12). Winter Walk's own time a frame (`Diag.AllShares`, every timed driver's
  average over the last heartbeat; there were 35 timed drivers and 24 slots, so the last slot's name took eleven others'
  time: now 64) is 0.9 to 1.2 ms settled at the 30 fps cap (1.1 at the plaza after half an hour): the dinosaurs 0.18, the skis 0.14, the snow tracks 0.07 to 0.12,
  the scatter, disc golf and the dresser 0.05 to 0.09 each. The first heartbeat after a walk begins carries the drivers'
  set-up (the gondola's searches read as 0.34 ms at the plaza, measured first). Cut that day: `PhysicsSync` (the scene-wide
  `Physics.SyncTransforms` after moving vehicles, 0.2 to 0.3 ms) only when a moved vehicle is within `Near` 40 m of the
  camera (each driver passes `NearSq` of its nearest); TowerLog searches the scene for plinths only when one has gone or
  the walk has changed (`WalkRuntime.Generation`), not every 10 s; the gear items' and disc golf's checks for destroyed
  items once a second, not every physics step or 0.2 s.
- **Prebaked collision meshes, evaluated** (the plan's Phase 2, 2026-12-12): with `bakeCollisionMeshes` on, the island's
  pack built in the game in 533 ms instead of 867 (its prefab loaded in 460 ms, not 772) but grew from 164.6 MB to 187.8
  (+14 %), and the fade released 9.3 s into the walk against 9.5. Left off: it is behind the black screen, and a player on a
  hard disk reads the extra 23 MB at a cold start at about 35 MB/s, which costs what the baking saves.
- **Silent failures** (Phase 3): SharedIds' asks and publishes and Riders' holding and giving back of the player now say
  when they fail (`WalkRuntime.Warn`, once a place every 30 s); the other 160 or so empty catches are reads of optional
  values. **The multiplayer audit** is in `docs\engineering.md`: every shared feature, who decides, its channel, how a
  joiner catches up, its weak spot, and what one PC could check (no feature has been tried with two PCs).
- **Release 2026.12.12-ce75ed9** (the same evening): the new handling for everyone, the lighter frames, the README's
  "works with" and known issues. Its own Install.ps1 updated this PC's 8a663c4 in place, kept the `CpuAffinity` line, and
  the first start wrote `OldRiding = false` into the game folder's config (the old `PrototypeRiding = false` stays, unread);
  the menu came 8.6 s after a Steam start. Every game start's log has one "BigPuzzleSDK.dll is not registered in il2cpp"
  (Il2CppInterop, at load) and one or two NullReferenceExceptions while the game shuts its network down: not ours, not new.
- **Glowing circles were NaN pixels from the shed lids** (the user's F8 marks of 2026-12-12 evening: "random circle of
  light eminating from far away on the island", only while moving, "It did feel like a bloom effect"). The flight recorder
  (below) caught them on a test walk at the airfield (-725..-760, -937 heading west, 15.6 h) in 2 walks of 2, at the same
  place each time; switching the tree snow off, hiding our firs or the drifts left them, so it was a fixed place seen at
  certain angles. Aimed at from (-731.0, 14.4, -936.6), yaw -82.8, pitch 2.7 it showed standing still, with a dark
  pixel in its middle; hiding "Shed Lids" (and nothing else) took it away. The lids' sides (island step 7a2, 2026-12-11)
  were drawn both ways round on the same four corners, so `RecalculateNormals` summed opposite faces to a zero normal, the
  ground's shader made NaN of it, and the bloom spread each such pixel (a sliver of side seen far off) into a disc. Each
  way now has corners of its own, any corner left with no normal points up, `BWM/Snow` and `BwmGBuffer.hlsl` take a
  zero-length normal as up, and every build logs drawn meshes with corners of no normal (`Cli.BuildOne`). First taken for
  near snowflakes (3 to 7.5 cm, whole from 0.75 m): a fade by size on the screen was tried and did not change it, and was
  taken back.
- **The mark key's flight recorder** (`winterwalk\DiagFlight.cs`; the user: "the F8 logs should capture enough detail
  *before* and *after* the press ... even if the screenshot itself didn't capture the bug"). Every 0.25 s in a walk the
  screen is copied on the card (`ScreenCapture.CaptureScreenshotIntoRenderTexture`, then a blit) into a ring of 68 frames of
  480 px, and a line noted (camera, speed, snowfall, spray, tree lumps, fire). F8 probes the screen at once and 5 s later
  (`Flight.OnScreen`: the biggest particles in view of every particle system and of our own drawn-by-hand effects, whose
  `Each` / `EachLump` give their places and sizes, with their size in pixels, place on the screen and distance; every light
  in view within 150 m), then writes `<session>-mark<n>-flight.png` (10 s before to 5 s after, 8 across, the press framed
  in red; packed on a worker) and the lines into the log. A mark's probes take most of a second (a frame of 0.8 s, with
  the old crosshair census). Config `[Debug] FlightRecorder`; `Flight.State`. Send-Logs takes up to 20 mark pictures.
- **Memory on this PC:** the game died loading with "Could not allocate memory: System out of memory!" at 7 GB of its own,
  with Windows' commit at 41 of 52 GB (the processes' private bytes came to 20 GB; the kernel's non-paged pool was 5.2 GB).
  Stopping Unity's lingering compiler server (`VBCSCompiler`, 0.8 GB) and `dotnet build-server shutdown` was enough for the
  next start. If it happens again, look at the commit charge before blaming the mod.

## The mod's row in the game's settings (2026-12-16, `winterwalk\ModMenu.cs`)

The user: "incorporate mod management into the game's menus as a new row in settings, matching the game's current style", "Installing the mod adds these menu options; uninstall restores the game", "add an
option in the mod menu for the host to toggle the gating", "remove the boards that control certain functions ... Keep the board for controlling Prop Hunt". "Christmas Walk", last in Settings, in the main
menu and the pause menu: seven settings of the player's own, and "For the host" six gates (By tower / Open), the hint posts and the monsters. Copies of the game's own button, page and rows, made when a `SettingsMenu`
first opens. **Each row has a `SettingsType` of ours (7300 up) and the game's own row code runs it**: a Harmony prefix on `SettingsWardrobe.GetHangerBySettingsType` hands it a `SettingsHanger` of ours whose value is
a config entry. Never put one in the wardrobe's list nor set a row's `saveSelf`: that would write into the game's saved settings (checked: nothing of ours there). What the page needed to know: a
row's heading is its child "Title" (its `title` field is empty) and finds its old words again as it wakes; a copied button keeps its calls to the page it came from (`Click`, `Triggers`); the paper holds seven rows as the game spaces them (an eighth draws them closer, `Closer`); the
game links its list for controllers after the menu opens (`Link`). **To add a setting:** one `Own(...)` or `Gate(...)` line in `Define`, and something else goes or a page is added. Gates: `[Host] OpenGates`, ored into the host's mask in
`Unlocks`, so friends hear it. The snow steps' board by the plaza is gone. Tests: `ModMenu.State`, `Links`, `TestPage`; the companion's `menutree?path=..&depth=..` (objects, texts and button calls) and `click?path=..`. A guest's
view of the host's page (`LockRows`: greyed, "(THE HOST'S)"; the same way ray tracing shows without Direct3D 12) has not been seen: one PC.

**Hint posts** (2026-12-17): `[Host] HintPosts`, false. The host's word goes to friends as bit 64 (`Unlocks.HintsBit`, no gate) of the mask the towers' unlocks are published in; `BoardReader` then shows or takes away
every post whole: "How To Board", "How To Rules", "How To Frame" (all children of a pack's root, Prop Hunt's too), and puts the start post's own cap on ("How To Cap") when the frame that carried it on is gone. "Off" was
read as no post at all, not a name plate without rules. Eight rows on the host's page fit the paper (`Closer`); a ninth has not been tried.

## Snow Bridge, two or more (2026-12-17)

The user: "Rework snow bridge to require at least two players, one that has information regarding how symbol marked (using the game's original set of symbols) blocks need to be placed in the slots before the bridges
come up." How it is played is at the head of `SnowBridgePuzzle.cs`. `winterwalk\IcePuzzles.Bridge.cs` runs it, on the ice island's link (`IceControl`, kind "bridge") though it stands down on the isle; the orders are dealt
by `BridgeOrders` in `IceRules.cs` (tested in `Ice.cs`).
- **What makes it two is the lookout, not a locked door:** the order is shown, and a cradle judged, only while somebody stands in the hut ("Bridge Lookout", a box); left empty `BridgeGrace` 4 s it is dealt anew. Nobody is
  shut in and voices are free. Three wrong blocks go back to their places, so trying them all costs a carry each.
- **The items' props are read and moved by the plugin** (`DiscGolf.PropOf`, `PuzzleItem.SendTo`, then the rotation): a block that has come to rest in a free slot is set square in its middle. Nothing is wired in the SDK any
  more but the start switch, the vice and the returns of strayed blocks.
- **A child of a `b.Item` stays with it in the hand** (the symbols are one mesh under each block). `IceKit.Symbol` takes any picture of the game's sheet by column and row: the bridge uses eight of the nine of one of its
  sets, in one ink.
- Tests (host): `IcePuzzles.TestRead` (as if the lookout were manned), `TestBlock` block * 10 + slot (0 to 5; 9 sends it home), `BridgeState`; `Z:\Temp\claude\BigWalkMods\ice\b*.py` were the scripts.

## Five puzzles reworked from the gallery's comments (2026-12-17)

The user left comments on the gallery page's puzzles (read them with `read_all_comments`: they were not sent to Claude, and `read_comments` shows none); each is quoted at the head of its puzzle's
file with how it plays now. Their answers: in Sleigh Run only the next room hears, a wrong load says how many are right; in Snowball Range a basket each by the group's size, three rounds, harder each
time. Four are played by `winterwalk\IcePuzzles.Isle.cs` on `IceControl` (kinds "snowmen", "range", "maze", "run"), their rules in `IceRules.cs` (tested in `Ice.cs`); Summit Shot by two small scripts
(`FairThrow`, `DoorButton`: any of a door's buttons opens and shuts it).
- **Never change `isKinematic` on a held item:** the game holds a thing in a hand by making its body kinematic itself; set free there it fell through the ground in the player's hand. An item can be fixed in
  the air by making it kinematic and placing it each frame while nobody has it (the snowmen); once it is lifted leave it, and free it only after it has been let go (`lifted`).
- **A player holds an item about 1 m up** (1.1 over the ground, 0.6 ahead), not at eye height: what is to be set on something higher must reach for it (`SnowmanRules.Catch`, and the small ball from below).
- `Things` in that file is a set of items as the host sees them: held or not, where each was last in a hand (`let`), how long still. **Held and let go can be tested alone** with the game's own actions:
  `WornGear.TestHoldX/Y/Z` + `TestHold`, then `TestDrop` (a short teleport keeps it in the hand). A real throw still cannot.
- **Voices:** hidden walls under `PuzzleSoundProof` inside the drawn ones (`BuildSeal`), and `CheckVoices` in the build fires lines from head to head: rooms next to each other have open lines through their
  hatch, any two further apart none, or the build fails. Use the same for any sealed puzzle.
- The gold glow is `Kit.AddGlow` only (its uv says lit): other shapes in `BWM/FairyLight` stay dark.
- Tests (host): `IcePuzzles.IsleState`; `TestSnowman` plot * 10 + size, `TestThrow` lane (4 all, + 10 unfair) with `TestThrowers`, `TestNest` and `TestAlcove`, `TestLoad` (so many right) and `TestCheck`.

## The slopes checked: Downhill, Slalom, Big Air and the park (2026-12-17)

The user: "Verify that all of the puzzles on the slopes can be completed and the ramps function correctly." Ridden with the
test player as the puzzles really play (`tools\ride\gates.py <Slalom|Downhill> <gear>`: every start switch woken, the
puzzle started, each row's lit lamp read with the companion's `parts`, the rider steered at that gate; `kicker.py`;
`bigair.py`). Big Air and Slalom could be won as they stood. What could not, and what was done:
- **Downhill got down 1 run in 5.** Its third row sat astride a ridge (outside lanes 5 m under the middle one), the way to
  it from row 2's right lane went over a 45 degree drop off the run, rows 2, 3 and 6 showed their lamps 14, 6 and 14 m
  above the gates, and the start pad's edge was an upright 15 cm nobody walks up (the pair had to jump onto it). Now:
  `ChooseRow` puts each row where its lanes lie level and its lamps are seen in time (the head of `DownhillPuzzle.cs`'s
  "Where a row stands"), lamps stand on masts where a brow would hide them (rows 1 and 6: 4 and 6 m), and the pad has a
  skirt of snow. 4 runs of 4 to the win on the final ground (4 of 4 on the one before it), skis and board, every gate within
  1.2 m of its lane's middle; the outside lanes in turn 4 of 4. **Only with the pair lowered to one** (`need=1`).
- **The runs are level across** (`WinterIslePuzzle.GroomRuns`' `LevelAcross`, `GroomCross` 10 degrees over `GroomCrossHalf`
  14 m either side of each run's middle): the grooming of 2026-12-12 smoothed each run along its length only. Measured
  square to the runs (`python tools\ride\runs.py new.land old.land`): the middle run 24 degrees across at the worst and a
  bow of 8.3 m (the ridge) before, 10 and 2.6 after; the left run (Slalom) lay on 20 to 26 degrees of side slope from its
  first row to its fourth, 10 to 12 now (25 where it runs into the middle run, about 628 m from the peak). The right run's
  top (to about 470 m) crosses a 58 degree face and is left as it lies. The mine, the railway, the lodge and every seam
  count came out as before; **the island's whole dressing was dealt anew** (25,000 of 26,400 trees and rocks in new
  places, 47 lamps and most gear posts moved a little), as after any change to the ground.
- **A run's "across" in the strips (and in `runcheck.py`) is a circle about the peak, not square to the run.** A run swings
  up to 30 degrees off the line from the peak; the first version levelled along that circle and twisted Slalom's ground to
  20 degrees across (a test rider then drifted 2 m off every lane, 2 runs of 4). `LevelAcross` works on lines square to the
  run; `runs.py`'s `square(run, along, x)` is the same for tools. Slalom now also swings a row to the level side of the
  run where the other falls away (its row 4). 6 runs of 6.
- **The half-pipe is gone.** It was sixty metres long from 1170 m down the old face; on the half-size face its top was 8 m
  below where Big Air's riders land and its lower half lay across the middle run, a 3.6 m wall through Downhill's sixth
  row. It never worked either (an upright 15 cm at its mouth, the ground through its floor: a test boarder was stopped a
  dozen times and never left the floor). The face has no pitch of about 18 degrees, level across, free for one: a proper
  pipe needs ground of its own. **The park's kicker** stood at 985 m unscaled, past the face's foot on the flat by the
  lodge; it is 25 m below the cat track now (962 x `SkiK`). Ridden: 16 m/s at the lip from the cat track, 0.5 to 0.7 s and
  1.9 m of air, down 11 m past the lip; 22 m/s from 90 m above, 0.8 s, 2.5 m, 20 m; skis and board.
- **Big Air** 12 of 12 again on the new ground (lips 11.7 to 12.3 m/s), and its run-out is free (a rider rides on to 15 m/s
  60 m below the lip in all three lanes).
- **A trial build of the island (`BWM_ISLE_KNOBS`) deletes `unity\Land\Strings\WinterIsle.strings`** (it hangs no strings):
  `git checkout` that file before the next full island build, or the island's own strings are left out of its glow map.
- **`tools\islemap.py` changes a shared texture**, so after it every pack is stale to `build-changed` (13 minutes).
- The companion: `parts?puzzle=X[&need=1]`, and `puzzle?name=X&do=unwin` (as not won for this game run: `bigair.py` reads
  the Tally's marks, which stop once a puzzle is won; the test save has Big Air, Slalom and Downhill won since).
- Also after it: the bore audit clean (1150 spans, 24150 rays), `test game` passed, the clip check as before on the slopes
  (gate posts sunk on purpose), the dressing check's cache written again (9 copies off).
- Not done: a second player (Downhill's pairs); a person's hands on the courses; the right run above the cat track
  (nothing stands on it; its top is the cliff's side).

## The ice island (2026-12-16)

The user's brief is quoted at the head of `IceIslandPuzzle.cs`. Four packs, all `Underground` with `FixedHeight` 600 (the Winter Isle's build takes no ground
for them): **IceIsland** (scenery: the disc, 0.06 km2 and 135 m in radius, about (-600, -880), its top at the summit's height over the airfield, a level runway 156 m long along z -952, the
crown, a keel) and the puzzles **BlackIce**, **FrozenFreight**, **SnowballDrop** (each file's head says how it is played). `IceIsle` (in `IceIslandPuzzle.cs`) is its shape
and the flats the puzzles stand on; `IceKit.cs` what they share. Reached by plane or jetpack only.
- **It is a sixth of its first size** (the user, 2026-12-16, night: "far too large for the puzzles it contains; shrink it to 1/6 of its current size"). A sixth of its ground: at a sixth of its width the puzzles
  do not fit. **It was clear as glass for one release** (575cf74, the same message: "mostly see through ... nearly perfect glass"); a whiter, 25 % milky glass was tried on 2026-12-17, and then: "The highly translucent
  ice doesn't play quite the way I was hoping; we can go back to something closer to the original." So it is snow over solid `BWM/Ice` again, the ice whiter than at first ("should read as whiter": the shader's
  `_Deep` and `_Pale`), scoured bare in patches (`IceIsle.Snowed`: never on the flats or the ways), the runway's marks of the old, darker ice. **Do not make it see-through again unless asked.** The glass (`BWM/Glass`,
  `GlassView.cs`, a RenderHooks pass drawing world meshes after the sea, from copies of the picture) is in git at 575cf74.
  A plane low over the ground with the throttle let go settles onto its wheels since 575cf74 (`PlaneDriver.SettleUnder`, `SettleAt`): levelled off a metre up it used to glide on for ever, off the shorter runway's end.
- **Its ground is "Ice Isle Ground ...", never "Island ..."**: that name is the Winter Isle's own ground to the plugin, whose tracks, snow climate, prints and
  rescues go by place on the map alone, and the airfield lies underneath. So no tracks are kept up there; footsteps are the snow's (`SnowSounds.IsSnow`). **A ray from high above the
  airfield now meets the ice island first** (the test helpers' `park` did): start such rays under 400 m.
- **`BWM/Ice`**: opaque, with cracks and milk at two depths, the sky mirrored (`_BwmSkyCube`), sun through it, snow by the vertex colour's alpha; `_Light` its own light at night;
  `_Local` 1 for things that move. Its snow does not follow the weather (the climate below would thaw it).
- **The game of each is played by Winter Walk** (`IcePuzzles.cs`, `.BlackIce.cs`, `.Freight.cs`, `.Drop.cs`), as the fight club is: the host publishes one line a puzzle through
  the pack's `IceControl` script (told apart by `kind`), every PC draws from it. **The rules are plain code in `IceRules.cs`**, tested and tuned in `tools\tests\Ice.cs` (`dotnet run -- ice` there
  prints the snowball's odds): a way over the plates that touches itself nowhere, yards dealt backwards from their solution, and the ball's run (doubles, fixed steps, no sines: the same on every PC).
  The ramp's posts are in `SnowballDropPuzzle.cs` and, the same, in `Ice.cs`. Its first version (five rows of posts, hard knocks, a miss that cost a ball already in) needed 150 balls.
- **The symbols are the base game's own** (the user: "The symbols should also reuse symbols from the base game rather than generating new ones", "map onto the snowballs smoothly rather than
  tacking on squares"): six pictures of its peg tiles' sheet (`pegtileatlas`, 6 x 6; `texture?pegs=1` lists which lies where), handed to `BWM/Symbol` (flat things) and `BWM/SymbolBall` (wrapped
  round the ball by angle, dyed and pressed in) as `_BwmPegAtlas` while the game runs. None of the game's art is in our packs or repo; editor previews show no symbols.
- **No gate asks for its three gourds** (`Unlocks.IceGourds`): the summit shows 14 plinths, and the hookshot and jetpacks want what they did before.
- **A player does not climb an upright edge of 10 cm**: a floor raised that little needs a slope at its door ("Freight Sill"). **A wall under `PuzzleSoundProof` is on the voice-blocking layer**, where
  `MineDriver.Roofed` does not see it: a sealed room needs a lid outside that parent, or it snows inside.
- Tests (host): `IcePuzzles.State`, `Last`, `Way`; `TestPush` (block * 4 + way), `TestSolve` (plays the yard's answer); `TestGo` with `TestU`, `TestAngle`, `TestAuto` (a bot that aims well).
  `Z:\Temp\claude\BigWalkMods\ice\*.py` were the scripts. `texture?name=..&size=..&file=..` (companion) saves a loaded texture as raw RGBA for looking at.
- **What fills it** (2026-12-17; the user: it "looks a bit barren. Add some more geometrical figures, rocks, etc"): `IceIslandPuzzle.Fill.cs` (a partial of the island's definition). Places with a spot of
  their own (`Henge`, `Flake`, two `Causeway`s of six-sided columns, the garden of `Figures` that turn over their plinths, arches over three ways) and the rest set down at random wherever `Open` says
  there is room: off the flats, the ways, the planes' corridor and the rim's fall, and off everything `Take`n before. Rocks are `BWM/Snowy` with `_Surface` 0, or their snow would thaw with the coast 600 m below.
  **The ground is in 64 pieces**: a surface drawn forward takes four lights, and in eight the lanterns' light stopped short at a piece's edge. **A `Room Light` marker's range and power need a decimal point**
  ("30.0 2.4"): until that day the crown's, the lanterns' and the three puzzles' whole-number ranges were skipped and their power read as the range (the crown's glow reached 2.4 m). Midnight Finale and
  Reindeer Count still have such markers ("3 0.35", "12 1.1"): left alone, since those rooms were tuned as they look.
- **The baby T-rex** (`IceIslandPuzzle.Rex.cs` its body, `.Fill.cs` `Den` its den, `winterwalk\BipedRig.cs` its movements, `IcePuzzles.Rex.cs` what it does; kind "rex" of `IceControl`): the den is a hollow mound at
  (-72, 78) from the isle's middle, its way in facing the rim. It sleeps until a player comes to the door (5.6 m), hops, follows the nearest player (to 46 m), sits after 9 s, goes home once alone; use while looking at
  it pets it. The host walks it (`Walk`: whiskers on layer 10, a way round held for a while; `Route`: round the grounds it keeps off, `Shut`, by their corners; `Via`: through the den's door and round the mound) and
  publishes it; nothing of it is solid. `Shut` repeats the flats of `IceIsle` by hand: move one, move the other. Tests (host): `IcePuzzles.TestWake`, `TestPet`, `TestHome`, `TestRexX/Z`, `RexPlace`; `tools\record\rex.py`.

## Santa's sleigh (2026-12-17)

The user's words are at the head of `unity\Assets\Editor\Puzzles\SantaSleighPuzzle.cs` (the pack: sleigh, nine reindeer, straps, lights, what he wears) and `winterwalk\SantaSleigh.cs` (when, where, and all movement).
- **When:** the host counts real minutes of dark (the sky's clock from 20 to 4 h: about five of every fifteen) against a wait drawn from an exponential of `[General] SantaMeanMinutes` 20, so flights come at random,
  one in twenty dark minutes on average: about an hour of play. A flight lasts some two minutes.
- **Where:** the host lays a few places (in from the western sea, the summit, then by a player or two who are about, the plaza, and away) and publishes them ("S1|when|x,z;..."); every PC works out the same curve (`Course`: eased,
  its height from `SnowClimate.ElevAt`, no steeper than `Dive` 0.56 down and 0.34 up) and sets everything on it from the network clock.
- **Santa is the game's own player model** (none of it in our packs): `Puppet` copies the meshes of this PC's player part by part, dyes them by `_Color0`, and copies the game's `LimbSpline`s, which bend the limbs between transforms of
  ours (`RefreshShaderMode` each frame). `TestParts` writes how the player's parts lie into `Parts`.
- **Straps** are skinned meshes whose bones ("Rope n|whose|where") are set on the hitches each frame, all turned alike: each point then lies between its two ends however the team bends. `BWM/TinyLight` works skinned.
- **Sounds:** `tools\santasound.py` (also the T-rex's), by measurement only: nobody who made them can hear. The user of the first bells (2026-12-17): "too low pitched and slow tempo without enough reverb. Cut the 'ho ho ho'". So they ring at
  4.3 to 7.9 kHz now (from 2.3 to 4.3), 206 shakes to the minute (from 125) in time with the gallop, in a wash of two and a half seconds baked into the loop; there is no laugh: **do not put it back.** Levels live: `BellLevel`, `BellNear`.
- Tests (host): `SantaSleigh.TestFly`, `TestHere` (by this PC's player first), `TestAt` s (held there), `TestFrom` s (on from there), `TestStop`, `State`, `Due`; `tools\record\santa.py` (stills), `santaclip.py` (a clip with sound, or `--meter`).

## Optional graphics: bounced light and extra frames (2026-12-16)

The user: "add optional global illumination and frame generation support if possible", then "what about a full hardware RT
option". All are off by default (`[Graphics] ScreenSpaceIllumination` 0..3, `HardwareRayTracing`, `FrameGeneration`), each PC for itself, nothing sent.
- **The way into the renderer** (`winterwalk\RenderHooks.cs`): a plugin cannot define a URP pass (the render graph is generic
  code the game was not built with), so each of ours is an instance of URP's own `CapturePass`, enqueued in
  `beginCameraRendering`, whose `RecordRenderGraph` a Harmony prefix writes instead. A hook says when, whether it wants the GBuffer or
  motion vectors, for which camera, and what to draw. **`TextureHandle` is 13 bytes in the interop's struct and 16 in the game's
  arrays**: an array of them is read by pointer (`At`), or the game dies with nothing in its log. `RenderHooks.Trace` logs the first steps.
- **Bounced light** (`BounceLight.cs`), two options of their own since the user asked for it ("separate screen space illumination and hardware ray tracing as separate options"):
  **screen-space illumination** (`Level` 1 to 3, `BWM/Bounce`) gathers the light of what is on the screen (visibility bitmask, half size, smoothed over time); **hardware ray tracing** (`Tracing`,
  `RayScene.cs`, `BWM/BounceRT`) traces real rays through an acceleration structure of our packs' meshes and the dressing within `Range` 70 m (inline ray queries; what a ray meets on the
  screen is lit as drawn, else by its colour, the sun and a shadow ray). With both on only the rays work: they find what is on the screen too, and the sum would count it twice. **Rays need Direct3D 12**
  (`-force-d3d12` in the game's launch options; for tests `$env:BWM_GAME_ARGS`) and a card that can; otherwise the option does nothing, and its row in the settings is greyed and says why. Instances are added through
  `AddInstanceSubMeshFlagsArray_Injected` (the friendly overload loses its array to the garbage collector). The game's own objects,
  players and trees that bend are not in the rays' scene. **Our shaders tell the GBuffer their real colour since then**
  (`BwmGBuffer(normal, front, albedo)`; every one said 0.8, and dark logs beside snow lit up like snow): a new solid shader must.
  It is a subtle change by design: most of the isle's light is the sky's and is there already.
- **Where the rays' scene holds nothing of ours (`RayScene.Ready`: the mainland, the menu, a walk's first seconds) the screen-space level works**; a new solid shader of ours must be named in `RayScene.Colour` or its things are
  not there for the rays, and a puzzle's own moving thing in `RayScene.Shifts`.
- **Extra frames** (`ExtraFrames.cs`, `BWM/ExtraFrame`): after each real frame one is made from it, seen from where the eyes are now: the last
  picture moved by its depth and the things' motion, never held back, so no added delay. What travels with the player (mitts, a held thing,
  limbs, the vehicle, the dinosaur ridden) and the nearest vehicles are boxes with their true places in both frames
  (`Travellers.cs`): without it a plane's cockpit broke up in flight (`Z:\Temp\claude\BigWalkMods\gi\fly3.jpg`, bottom row). It switches vertical sync on for even
  pacing, and off again on a screen that then holds the game to a few frames a second (this PC's virtual display: 3.9 fps). It is not DLSS or FSR: those need the
  swap chain. A PC held back by its processor gains little.
- **Measured** on this PC, Very High, fps off / screen-space 1 / 2 / 3 / ray traced on Direct3D 12: the plaza 93 / 92 / 90 / 90 / 86, the wood 130 / 124 / 121 / 120 / 114; at four times the
  pixels (4800 x 3200) 69 / 65 / 63 / 60 / 60 and 86 / 78 / 74 / 70 / 71. Extra frames: the plaza 132 to 161 fps, at 4800 x 3200 77 to 105. **Direct3D 12 itself is
  slower here** (the plaza 93 against 132 to 147 on Direct3D 11, not the same hour of play). Not tested: another make of card, pacing by eye, a long walk.

## The summit's restaurants are a build flag: both (the default), La Carreta alone, or Cast Iron Pizza alone (2026-12-18)

The user, first: "For public release, change the restaurant at the summit to La Carreta, specifically the one in the following
link. Use images from Google to build out the space. Make it a build flag whether to have Cast Iron Pizza or La Carreta shown.
The Cast Iron Pizza version will be for me and my friends only." (The link: La Carreta Mexican Restaurant, Seminole Shopping
Center, 131 Lakeview Dr, Madison Heights, Virginia.) Then, the same day: "Add a third option that allows for both restaurants
to exist on the summit, being the version that ships by default on GitHub. We'll make a separate GitHub repository for the
version I plan to share with a wider audience", and: "'default on github' in that sentence means to the current repository
we're shipping to."
- **The flag** is the environment variable `BWM_RESTAURANT`: `Both` (the default), `LaCarreta` or `CastIronPizza`. `bwm.ps1`
  sets it from `-Restaurant <name>` (any command) or from `bwm.local.ps1`; Unity reads it in `SummitTerrace.cs`
  (`unity\Assets\Editor\Puzzles\`), `tools\pipeline.py` in `restaurant()`.
  - **Both:** Cast Iron Pizza on its terrace to the south-west (bearing 235, as ever), La Carreta on a terrace of its own to
    the east (`SummitTerrace.East`: bearing 106, 24.5 to 44 m out), beside the gondola's top station. **This is what
    `bwm.ps1 package` and `bwm.ps1 release` make and ship from this repository.**
  - **LaCarreta:** La Carreta alone, on the south-west terrace. The wider audience's edition, for a repository of its own
    that does not exist yet (the user will make it; nothing here publishes there). Its zip's version ends in `-lc`.
  - **CastIronPizza:** the pizzeria alone, as before the flag. Version ending `-cip`.
  What follows the flag: which restaurant packs exist (`PuzzleDef.InBuild` = `SummitTerrace.Has(Name)`; `bwm.ps1` takes a
  left-out restaurant's pack from the profile before any build), La Carreta's lot (`LotOf`), the board on the teleporter
  booths at the landing and the plaza (`BoothSign`: THE SUMMIT with both, else the restaurant's name; `tools\sign_art.py`),
  whose textures are painted, and the zip. **Switching rebuilds three packs** (both restaurants and Island Gear):
  `bwm.ps1 build-changed -Restaurant LaCarreta`, and a plain `build-changed` to come back. **The island's pack is the same
  for all three**: it lowers its ground under the south-west terrace only, and bakes neither restaurant's light strings.
- **The zips.** `bwm.ps1 release` takes only the default edition (it refuses a version ending `-lc` or `-cip`, and a zip
  that does not hold both packs). Editions cannot join each other's walks (different packs; the join message names the
  version). `verify-package` reads the edition from the zip's manifest (`"restaurant"`). `CHANGELOG.txt` is one file: a
  paragraph between `[only Both]` (or `[only LaCarreta Both]` ...) and `[end]` goes into the zips of the editions named
  (`release.py stage`). An update removes a left-out restaurant's pack from a player's game by itself. Earlier that day the
  default was La Carreta alone: 2026.12.18-337c17f on GitHub is that edition without the `-lc` ending.
- **The code.** Both restaurants are one class, `SummitRestaurant` (abstract, partial): `CastIronPizzaPuzzle.cs` holds the
  shared machinery (the terrace and its furniture, the drawing helpers, the atlas reader, the baked shading) and the pizzeria;
  `LaCarretaPuzzle.cs` holds La Carreta (every member's name starts with C). Two small sealed classes give them their names.
  The shop's own frame is the same on either lot (9 x 14 m, the door at x -2.9..-1.9, its front 28 m out), so nothing inside
  knows where it stands. **Each has its own room box** ("Indoors Pizzeria", "Indoors Carreta": where it does not snow and
  the room's baked light is all the light, `MineDriver.Indoors` and `Plugin.InPizzeria`): until 2026-12-19 both packs named
  theirs "Indoors Pizzeria", the plugin found one object of that name, and with both standing (release f3ee2f8) one of the
  two restaurants was outdoors to it.
- **The east terrace** (`Terrace()` with a lot that starts further out; `lift`). Its forecourt is 3.5 m deep, so the front
  patio, its tables, the big tree and the snowman are left out (`forecourt`) and a clay chiminea with a fire stands at the
  side patio's corner. **Its deck stands over the ground** (0.59 m: the build samples the ground as drawn under the whole
  terrace and adds 0.14 m), because the plateau's edge runs under the building there and the ground swells 0.45 m above the
  summit's level before it falls away; the island lowers its ground only under the south-west terrace, and was left alone
  so that it does not depend on the flag. So: a railing along the head too, and a ramp one in five up to the path (drawn
  paving over a hidden collider, "Carreta Terrace Ramp"); `Foundation`'s heights are measured from the deck. La Carreta has
  its own pad back to the plaza there ("Teleport Pad Carreta to Plaza"; the pads up still arrive before the pizzeria's door).
  **What decided the place** (seen from above, `shots\both-top.png`): the airstrip closes the north-west, the Prop Hunt
  warehouse the south-east to south (its lobe is at compass bearing 150: `PropHuntSpot` is written with cos and sin of 300,
  a mathematical angle), the gondola's top station stands 12 m out at bearing 58 with the island's ski table at 22 m and its
  trail map 22.8 m out at bearing 100: at 22 m the terrace's head railing ran through that board.
- **La Carreta is a round hall since 2026-12-19** (the user, with eight photographs of the real room: "Its a circular
  building with a conical roof, update the design in the game to be more accurate to the photos"; `LaCarretaPuzzle.cs`, its
  head lists it all; textures `tools\carreta_art.py`, which imports `pizzeria_art.py` for its helpers and plain materials,
  into `unity\Assets\Textures\Carreta\`, PNGs not committed). Nothing in the pack is a photograph: the user's photos (and,
  before them, the restaurant's public ones) were looked at and everything drawn in code. **The shape:** sixteen bays about
  a middle 0.6 m right of and 7.3 m behind the door's line (`RX`, `RZ`), 12.6 m across inside, walls 0.3 m thick, under a
  cone of clay tiles (27 degrees, eaves at 3.05 m, the stone chimney through its peak at 7.7 m). **The door has not
  moved** (x -2.9..-1.9 at z 0, on the path): it is in a gabled porch 2 m wide whose passage runs square into the hall's
  wall at bay 0 (`CPorch`, `CPlan`'s `ent...` numbers), so the path, the ramp, the teleporters and the terrace's furniture
  serve as before; the side patio starts 1.9 m further out (`patioIn` in `Terrace()`), the bench and the bins stand against
  the round wall (`CarretaFrame`). **Inside, as photographed:** a black padded ceiling rising from 3.05 m at the wall to
  4.4 m at the middle, a rosette where each lamp hangs; pine posts between the bays, slatted blinds down over every window
  (one in four part raised), a dark header beam with a line of green light on it (red by the bar); the column of stacked
  fieldstone in the middle with its timber collar and iron bull, in a round island walled in stone under a bark-edged cap,
  heaped with snow: a lit village, presents, a paper tree, the tall flocked Christmas tree against the stone; 24 lamps at
  all heights (`CHung`: tin stars in gold with coloured glass, silver and amber, rattan globes, copper tassel lamps);
  serape-backed booths with black seats in bays 2 to 6, two orange ones and a waiting bench on the left; five small
  tables on black pedestals with ladder-back chairs; two rails of lashed logs wound with red tinsel; the host stand; the
  bar on the left of the back wall (plank front, stools, taps, two slush machines, two televisions, a slatted screen at
  its end); the kitchen in bays 8 to 11 behind a straight partition from corner to corner, with a doorway and a pass.
  Both: 22 lamps, 51 seats; alone on the south-west lot: 21 lamps, 58 seats. Carried off: "Fajita Skillet 1/2",
  "Chip Basket 1". The first building (2026-12-18, a 9 x 14 m box under a hip roof, with arched windows, papel picado and
  a raised tiled corner) is in git at f3ee2f8.
- **Drawing turned things: `Push(x, y, z, turn)` / `Pop()`** (LaCarretaPuzzle.cs) move the shop's frame (`o3`, `rgt`,
  `fwd`, `shopYaw`), so every helper written for the shop's axes (`S`, `TBox`, `Box`, `Glow`, a seat's yaw, `CChair`)
  draws turned; the baked shading still goes by the shop's own frame (`ToShop` uses `baseO/R/F` while `turned`).
  `Hall(bearing)` is a bay's frame (origin the hall's middle, +z out through the bay, +x to the right looking out;
  bearings run clockwise from straight out of the front; bay k is at `Bay0 + k * Bay`, the entrance is bay 0 at -28.3);
  `Hall(BackBearing)` is the partition's (x along it, to the room's left; z out to it at `PartD`). A face seen from a
  level normal n has its right along cross(n, up): inside faces of a bay `rgt`, outside `-rgt`. `TiledWhere` tiles a
  level surface inside any outline (the round floor: cells cut finer along the edge, hidden under the wall's thickness),
  `Cone` a cone or a level ring (the roof, the ceiling), `Drum` a round wall (the column, the island, the chimney).
  **`H` is taken** (the pizzeria's height): a point of the hall is `HP(r, bearing, y)`.
- **Tested alone on 2026-12-19** (the round hall; shots `shots\rc-*.jpg`; frames for tests `east.py` and `mainlot.py` in
  `Z:\Temp\claude\BigWalkMods\carreta\`): by day and at midnight, outside and in, on both lots; walked in and out of the
  door, round the island, into the kitchen and behind the bar; stopped by the island, the partition, a post and the
  outside wall; sat with the game's own click on a serape booth's seat from either side, an orange one, the waiting
  bench, a table's chair and a bar stool; the player's own view inside each restaurant shows no falling snow
  (`SnowFall.State`: 0 flakes shown); the pizzeria looked at outside and in, as before; `test game` (45 packs), `validate`
  and `test offline` passed. Not tried: a second player, carrying the skillets, the frame rate inside, the pizzeria
  alone since the terrace's code changed (its numbers are the same when `carreta` is false).
  **Released as 2026.12.19-ac70e27 (both restaurants) and installed on this PC** (60 pack and plugin files byte for byte
  the tested ones, `CpuAffinity` kept, the menu 7.2 s after a Steam start). The La Carreta-alone zip in `dist\`
  (f3ee2f8-lc) still holds the first building: package it again when the wider audience's repository exists.
- **Found while building it:** a moulding run across the whole front at knee height also ran across the doorway and stopped
  every player at the door (walk in and out with `press?action=moveY` after any change to a front). **A picture that must be
  lit at night needs a mesh of its own** ("Carreta Mural", "Carreta Sign"): as part of the building's one outside mesh the
  path's lanterns took its four light places and the mural was black beside its own lamps. The look stick's pitch stays
  across teleports: a seat test that presses "down" each time ends up staring at the floor (read
  `Camera.main.transform.eulerAngles` and aim to about 10 degrees down). `walk.ps1` counts a point reached from 4 m: useless
  for a room; stand the player with `teleport?...&yaw=`, press `moveY`, read `player`. Shop coordinates to the world and
  back: `Z:\Temp\claude\BigWalkMods\carreta\look.py` (`W(x, y, z)`; shop +x is world yaw 145, +z 55).
- **Tested alone on 2026-12-18** (the first, box-shaped building; shots `shots\car*.png`): by day and at midnight, outside and in; walked in
  and out of the door, up and down the tiled steps (+0.34 m and back), through the kitchen's doorway; sat with the game's own
  click on a bar stool, a table chair, a left and a right booth, the corner bench and the waiting bench; the plaza's pad
  took the player to the door, its board reading LA CARRETA. Not tried: a second player, carrying the skillets, the frame
  rate inside (the pizzeria's was never measured either). The pizzeria was built with the flag and looked at outside and
  in (`shots\cip-sheet.jpg`): as before. `bwm.ps1 test game` and `test offline` passed with La Carreta loaded.

- **Both, tested alone on 2026-12-18** (`shots\both-sheet2.jpg`; the east terrace's frame for tests is
  `Z:\Temp\claude\BigWalkMods\carreta\east.py`): the two seen from above and from the snow, by day and at midnight; walked
  from the snow up the ramp and in through La Carreta's door (601.26 to 601.89 m) and back down; its pad took the player to
  the plaza and the plaza's pad to the pizzeria's door; `bwm.ps1 test game` passed with 45 of 45 packs; `validate` and
  `test offline` passed. Not tried: a second player, the frame rate at the summit with both.
- **Released that day, in order:** 2026.12.18-337c17f on GitHub while La Carreta alone was the default (no file or text in
  that zip names the pizzeria) and 2026.12.18-edfbed3-cip installed here; then, with both the default,
  **2026.12.18-f3ee2f8 on GitHub (both restaurants) and installed on this PC** over the -cip one (60 pack and plugin files
  byte for byte the tested ones, `CpuAffinity` kept, the menu 11.3 s after a Steam start). Also packaged, not released:
  `BigChristmasWalk-2026.12.18-f3ee2f8-lc.zip` in `Z:\Temp\claude\BigWalkMods\dist\`, La Carreta alone, for the wider
  audience's repository when the user has made it (built with the flag, looked at in the game, walked into; no file or text
  in it names the pizzeria; its manifest says "dirty" because `Land\Strings\LaCarreta.strings`, a build output, differs by
  lot). The dev profile is left on Both. This repository itself, being public, still shows the pizzeria's code and the
  user's logo (`tools\art\cast-iron-logo.png`) to anyone who reads it: a wider audience's repository made from it would too.

## The effects rework (2026-12-21; built, tuned and tested alone; NOT yet played by a group)

The user: "Perform a final review of all the graphical effects and shaders implemented for this mod and make improve them
as much as you think they can be within Unity (the ray-tracing/global illumination didn't make much of a difference). In
particular, I think the snow and fire effects can be made much more striking and believable." Eight families were reviewed
by agents, each review checked by a second agent told to refute it, and the surviving proposals written in five git
worktrees (snow on the ground then on things; fire then the screen passes; the snow in the air; lights; the other
materials) and merged into `main`. The before-and-after page is the artifact "Winter Isle effects before and after"
(`python tools\review\effectspage.py` from `shots\effects\page-before` / `page-after`, into `shots\effects-site\`).
**What follows replaces what older notes say of the same things** (the snowfall's count and sizes, "no snow under a
roof", the one fire light, the lake drawn as snow, bulbs, lanterns).
- **Two materials of one shader must keep what the plugin sets on them in `UnityPerMaterial`, declared in Properties.**
  `BWM/SnowFall` had its `_Flake...` vectors outside the block; with a second material (the far snow's) the game's batcher
  took them for values shared by both and drew every flake with the far set's: nothing fell near the eye, and none in a
  lamp's light. Seen only by switching the far set off (`SnowFall.FarOff`). `Graphics.Blit` and instanced draws are not
  batched that way.
- **Snow on the ground** (`BwmSnowCommon.hlsl`, `BwmSnow.shader`, `BwmSnowLights.hlsl`, `winterwalk\SnowLook.cs`,
  `FarShadow.cs`; `tools\snowtex.py` also writes `SnowWind_O.png`, the wind map's horizons, and `SnowMacro.png`, drifts
  over 96 m): glints as pixel points under the sun, the lamps, the strings, the fireworks and real lights
  (`SnowLook.GlintDensity` 3.5, `GlintSize` 1.6: at 1 and 1 they could not be seen in a picture); soft sun shadows for
  every shader of ours (`#define _SHADOWS_SOFT` in `BwmSunShadowKeywords.hlsl`; `BWM_SUN_SHADOW_PLAIN` before the include
  for one tap); relief that reads in shade; ridges that throw shadows under a low sun; a mirror of sun and sky at grazing
  angles; powder after snowfall (`SnowClimate`'s "newness", drawn only); the mountain's far shadow from a horizon atlas
  made at game start (`FarShadow.Strength` 0.5: at 1 the east lowland lost every sunlit slope for the last hour and a half
  of each day while the game's own rocks stayed sunlit). Texture reads are gated in `[branch]` blocks with explicit
  gradients. `SnowLook.State`; every part has a live number there.
- **Snow on things** (`BwmSnowy`, `BwmFir`, `BwmSnowOverlay`, `BwmSnowCoat`, `winterwalk\SnowThings.cs`): cabin roofs
  carry a blanket in the cabin's own mesh (`Kit.AddRoofSnow`, marked in UV0 x -555), icicles are ice (`Shapes.Icicle`, UV0
  x -777), the snow's edge is rounded with a shadow beside it, rock caps are a crust with a wall, needles take light
  through them, far firs take the lights' pools from the island's map, players get a heap from load 0.55. `_Local` 1 on
  the Train, Cabin (gondola, chairs) and Plane materials carries the snow's pattern with the vehicle.
  `SnowThings.Skirt` (snow at a trunk's foot) is 0: it drew with holes in it.
- **Snow in the air** (`SnowFall.cs`, `SnowRoof.cs`, `Breath.cs`, `WeatherDriver.cs`'s "the air", `BwmSnowFall`,
  `BwmSnowSim`, `BwmSnowHaze`, `BwmAirLight.hlsl`, `BwmDriftSnow.hlsl`): a second, wider box of 65,536 far flakes by day;
  2,048 flakes in each lit lamp's light (off since 2026-12-24, `SnowFall.HaloOff`: see "The changes of 2026-12-24"); a roof grid (32 x 32 heights round the camera, rays budgeted by time) so it snows
  outside while a player stands under a roof (off in the mine, tunnels and "Indoors" rooms as before; `SnowRoof.Off` is
  the old rule); one wind for everything, down the prevailing (1, -1) (`WeatherDriver.WindBearing`); the hour's weather
  on the fall (`Fall`, `Kind`, `Calm`: 0.14 always, 0.5 more in the evening, showers on the walk's seed; `NoMoods`);
  spindrift grains and their streams painted on the ground; a storm's haze. Flakes take the lamps', strings', fires' and
  real lights' light. `SizeFar` 5.5. **This PC's own breath is not drawn before its own eyes** (`Breath.NoSelf` true: it
  was a white puff in the middle of the picture); others' is.
- **Fire** (`FireLights.cs` with `FireDriver`, `MonsterFire.cs`, `BwmFire`, `BwmBurn.hlsl`, `BwmJetFlame`): up to six fire
  lights as globals in `BwmLamps.hlsl` (`BwmFireLight`, called at the end of `BwmLampLight`) and six real lights of one odd
  range for the game's surfaces; `FireLights.Power` 3, `RealShare` 0.3, `DayShare` 0.25; a building's power goes by its
  size squared. Rooted, forked tongues with a soft meeting of the scene's depth; grey lit smoke, steam over snow; the
  ground charred with coals and a melt that runs outward (`_BwmScorchA/B`, 16 marks); firs char behind a climbing front
  (`_Burn` by property block); buildings char over 25 s (`_Char`); cabin hearths, candles and chimneys (`Kit.FitCabinFire`,
  markers "Chimney Smoke <name>", lamps named Hearth flicker). **The fire's quad, sounds and snag are in the Dinosaurs
  pack**: without it no fire particle is drawn, chimney smoke included (`FireDriver.State` says so).
- **The screen passes** (`Atmosphere.cs`, `RenderHooks.cs`'s `PassGuard`, shaders in `WinterWalk.graphics`: run `bwm.ps1
  graphics` after changing them): heat shimmer over fires, a fire's glow in thick air, the hour's colour grade as a Volume
  (`IsleGrade`), all on (`[Graphics] Atmosphere` 0..2). **Sun shafts are built and off** (`[Graphics] SunShafts` false):
  looked at, the pass laid a pale veil over every low-sun view from 7 to 9.5 h and 16 to 18.5 h and washed the far firs
  tan. Frost at the screen's edge is built and off. A pass that faults is switched off and remembered in
  `BepInEx\config\bwm.winterwalk.passes.txt`.
- **Lights** (`BwmBulb.hlsl`, `BwmTinyLight`, `BwmFairyLight` kinds 2 to 5, `BwmFirework`, `BwmAurora`, `NightSky.cs`,
  `IsleGlow.cs`, `IsleLamps.cs`): bulbs with a heart and a halo, never under a pixel; strings' programmes by seed; the
  dusk order (lamps, then strings from the shore up, then the stars); window and lantern panes (`Kit.AddPanes`,
  `Kit.AddFineLantern` for the island's trail lanterns; lantern glass is unlit by day); The Tree's and the summit's stars
  glow with a flare; fireworks kinds 6 to 8, smoke, a bouquet of two or three shells a press; clear spells with an aurora
  (`NightSky.ForceClear`, `ForceAurora`); players' shadows in lamp light on the ground.
- **Other materials**: `BWM/Ice` rewritten (flaws from a map the build draws, `IceIsle.Flaws`; glitter path; lamps
  mirrored, `BwmIceShine.hlsl`) and **the lake and the creek are drawn with it** ("Lake Ice"; `Looks.IceDust` 0.35 of its
  wind-laid snow, or 87 mm of fresh snow hid the ice whole); the Crystal Cavern's rock lit live by the seven great crystals
  and the heart (`_Live`, `CrystalDriver` says how lit each is); the restaurants' rooms lit by all their lamps as globals
  (`BwmRooms.hlsl`, `_Lamps` 1, markers ending " indoor"; `RoomLights.NoGlobals` is the old look); the warehouse's contact
  shade; the prop hunt outline of even width. `winterwalk\Looks.cs` holds their live numbers.
- **Tools made for it.** `bwm.ps1 shaders [filter]`: every pass of every shader in `Assets\Shaders` compiled in five
  keyword sets (two minutes; the streams could not compile HLSL, and all 36 passed first time after the merge).
  `tools\review\effectshots.ps1` and `pageshots.ps1 -Tag x [-Only ...] [-GameRepo <lane>]`: matched scenes;
  `effectsheet.py a b` lays two tags side by side. The companion's `ground?below=<height>` starts its ray under the ice
  island. Builds repair corners with no normal (they were only logged).
- **What testing it taught.** The look stick turns 200 degrees a second on the laptop and its pitch is kept across
  teleports: read `Camera.main.transform.eulerAngles` and step (`Look` in pageshots.ps1). A shot camera (`shot?cx=...`)
  does not show the hearths' flames nor always the flakes: use the player's own view. A blizzard takes a minute to die
  away after `ForceBlizzard` -1: shoot it last. `DinoDriver.NightFrom` 3 with `NightTo` 3.01 keeps the dinosaurs in, and
  `Peaceful` stops one catching the test player by a fire. **After any change under `Assets\Shaders` every pack is stale to
  `build-changed`** (20 minutes), though only the packs that use the shader change.
- **Measured on the laptop** (RTX 5070 Laptop, 2560 x 1600, Very High, twelve viewpoints): 52.2 fps before (1% low 42.0),
  50.3 and 53.0 after (45.3, 46.6); one viewpoint's reading moved 8 fps between passes of one build, and no feature
  switched off at the slowest one gave back more than 4. Memory +0.15 GB, video memory +0.25 GB. The files the island
  writes beside the plugin came out byte-identical. `test game` and `test offline` pass.
- **Released as 2026.12.24-6d2ac51 and installed on this PC** (2026-12-24, at the user's word: "Get up to date with the
  latest big christmas walk changes and make a new release"; that ended the hold of 2026-12-21, "No need to publish yet").
  It was rebuilt on the first PC from the same sources; the laptop's own package 2026.12.21-50d1ecd (`C:\BwmScratch\dist\`
  there) was never released: do not hand it out. The laptop's game folder still held 2026.12.16-033d983 when last seen.
- **A first build after pulling onto another PC:** make the generated snow maps before any Unity command
  (`tools\snowtex.py`): `bwm.ps1 shaders` opened the project without the two new ones and Unity deleted their `.meta`
  files (put back from git). Three lanes built the 44 packs in six minutes (365 s the longest). The packs' builds then
  moved ten puzzles' `.strings` by up to 0.23 m, which the island bakes and every pack's stamp counts: rebuild WinterIsle
  last, check that `unity\Land` did not change, then `pipeline.py record`.
- **Not tested:** a second player (nothing new is sent: every PC works the effects out from what it already shares);
  a graphics card other than the laptop's RTX 5070 and the first PC's RTX 4090; hours of play; the effects in motion beyond short looks (glints with frame generation, the far
  shadow's edge, the spindrift); the sun shafts and the frost as anything but off.
## The changes of 2026-12-24 (from the user's own evening of play; tested alone)

Asked for while they played the installed 6d2ac51 with two friends; their log is `session-20261224-204811.log`, its marks 1 to 4.
- **Prop hunt pings** ("Change the prop hunt outline to a 'ping' sound every 60s if a player hasn't moved 10m"). The outline is gone (its shader and
  material too). While seeking, a hider within `PropHunt.PingMove` 10 m of one place gives a ping every `PingEvery` 60 s; the host publishes them ("P4|...|ping|deadline|id:time,...",
  the time on the network clock) and every PC inside plays each once, from the hider's place (`Hunt Sounds/Hunt Sound Ping`, `tools\huntsound.py`). Two due
  at once come `PingGap` 1.5 s apart, so the seeker can place each. The switch that was OUTLINE is PING. `PingLevel`, `PingsHeard`, `TestPing`.
- **Railings** in the warehouse are `RailH` 0.6 m, drawn and solid alike (1.1 m drawn under an unseen 1.7 m wall before): a jump lifts 1.03 m.
  **Crawling:** the racks' lower shelf is at `ShelfUp` 1.4 m (1.27 m clear; a crouched player is 1.15) and `CrawlBay` leaves two bays in six of every row bare
  at every level. The 2 m `Shelving` units are as they were.
- **Getting out of the gondola** (`LiftDismount.cs`, until then the ski lift's chairs only): 1.33 m between a cabin's bench and roof, a standing player 1.5. Standing up in a
  station sets them on its deck; out on the line on the cabin's floor before the bench; whoever is aboard on foot is let out at a station by jump (the lift's chairs too).
  **Whoever stands in a cabin is held in it** (`Riders.Board`, `HeldIn`: kinematic, as on a mantrip) until they jump out: merely carried, a rider who stood up at 19 m/s was
  left in the air behind it, and one let go as it slowed was shoved up its side by its own floor. After a set-down Riders keeps off for half a second (the game still names the
  cabin's floor as the ground). `tools\record\gondolatest.py [before] [bottom] [line]`.
- **Nothing knocks a rider off skis or a board** (`SkiDriver.Riding`): no fall counts while gear is worn, and stuns, the monsters and the dinosaurs pass a rider by. The
  log: off the board at 573 m, still seated in the air at 461 m ten seconds later, each bounce a new fall.
- **`Falls` (in `Driven.cs`) is the one owner of `PlayerFaller.ignoreFalling`**: jetpack, hookshot, skis, lifts and dinosaurs ask it (`Falls.Spare(pc, who, on, clear)`). Never write that field
  elsewhere: two savers let go in the wrong order leave it on.
- **Discs** (`DiscModel.cs`, plain code, thrown offline by `tools\tests\Discs.cs`: `dotnet run --project tools\tests\Models.csproj -- disc`): straight for three quarters of a throw, 1 to 4 m left at the
  end, 80 m at full power. The old numbers in the same model gave the log's own misses (197 m left in 233 m), which is why it can be tuned there. A turn under `BankFrom` 40 degrees a second no longer tilts it.
  A flight past 5 s sinks and slows as the disc tires (`LongDrag`, `LongLift`): without that, one off the summit floated 700 m in a minute.
- **Summit Shot has one place to spot from** ("you can also spot from outside by the scoreboard"): the gallery, behind its door; its walls are timber, the deck and the board outside are gone. **`CallShot`**
  (PuzzleScripts) lights one basket at a time, only while somebody is in the watching place, and only that one counts. A place that answers whoever walks in is how a role is shown here without a word of
  instruction (Snow Bridge's lookout is the same idea).
- **Megaphones** (`Megaphones.cs`; "the megaphone does not work for all players (only the local player)"). The game has three, each with its own channel and mixer; every SDK copy is of the first. From the game's code:
  all radios on a channel play its talker (none if two talk), and a megaphone's speaker sets its mixer's levels each frame from its own distance, in use or not, so idle copies far off turned down the one in use.
  Each now has its own channel, and a mixer only while it is heard. A copied game thing may share more than network ids: look at what its original has one of.
- **The hookshot in its holder's own view** (`HookshotDriver.AimMine`): low on the right, along the look or the beam; the first-person hands are `pc.arms.localRightHand` / `localLeftHand`.
- **The lamps' balls of snow are off** ("a strange blizzard like effect with the snow around lamposts"): on with the lamps from 17 to 7.5 h, so in daylight at dusk and dawn.
- **Reading the game's own code:** `BepInEx\core` holds Cpp2IL and Iced: a small program can load `GameAssembly.dll` with `global-metadata.dat` (5 s) and disassemble one method with its callees' names; that is how
  the megaphones were found. The interop DLL has signatures only.
- **Lanes:** the packs were built in three lanes (see "Build lanes") after `WinterIsle` in the main checkout, then `pipeline.py record`.
  A comment line naming another definition no longer counts as a use of it in `pipeline.py` (one on Summit Shot's place made every pack stale).

## Known open problems

- **Snow in two station mouths** (seams L6, 2026-11-29): at -1454, -841 and -850, -925 the ground stands 0.2 to 0.4 m
  over the floor 1.5 m inside the mouth, with single ground points 1.9 m off their neighbours beside them (L4). It is
  the 3 m grid's step from the level apron to the hill behind the wall (a mouth with rock over it keeps the hill 0.3 m
  behind the wall). Not the crags: switching them off at changed ground and near mouths left both counts as they were.
  Cutting the cells in the bore just inside the wall would leave a hole showing above the wall from in front (whole
  1.5 m cells reach above its top).
- **The summit** (fixed 2026-11-29, after release S). In release S the summit's flat was 431 m in a hollow, the ski
  face's crest 90 m off at 490 m and the north arm at 525 m: the peak was about 365 m from the west and south coasts and
  the mountain sinks into the sea over a width equal to its height (`RawHeight`), so the summit kept 0.74 of its height
  and the ground inland nearly all; the gondola's last span climbed 46 degrees over the crest. Now (the user: "It's fine
  to move the peak inland"; "You can redesign the summit and peak location however you need ... I'll even accept a very
  flat summit"; chose "a broad summit plateau" for Summit Shot):
  - `Peak` 90 m north (-1800, -1490); the ski face turned and shortened (`SkiRadius` 975.4, `SkiBearing` 0.2323) so its
    foot (the Downhill finish, the lift's foot, the lodge) stays put; 90 m keeps the ground at the cavern's mouth within
    a metre (60 m left it 12 m lower, 100 m buried it 6 m).
  - `FalloffCap` 300: the mountain's coast falloff no wider than 300 m (knob `falloffCap`).
  - The steep sides no steeper than 56 degrees (`h = max(profile, top - 1.48 d)`): the profile is steepest at the top, 61
    degrees on the half-size mountain, and the no-walls sweeps (3b, 58) cut the summit's flat back 30 m across it.
  - A plateau: `SummitRadius` 40 (21 before) plus Summit Shot's lobe (`SummitShotSpot`, 40 m north, `SummitShotReach` 26)
    are the mountain function's own top (`dTop`), and every flat whose middle is on the summit's takes the summit's level.
    600.5 m, level, nothing within 120 m over 601 m; Summit Shot, the pizzeria, disc golf, the pavilion, the gondola's top,
    the Lookouts' post and the airstrip's deck (from 34 m out) all on it.
  - 3b2: any flat the sweeps still cut into is put back and the ground round it filled up to 58 degrees from its edge, no
    further than 40 m (a 600 m plateau's cone with no limit raised half the mountain by 20 to 170 m).
  Within 150 m of the summit the ground is 15 to 28 m higher than the plain move made it, beyond 200 m about 5. On the
  north foot Bauble Hunt is 20 m higher than in release S, Blizzard Walk 18, the Lookouts' north post 18, Blind Carols 10,
  the Lookouts' south post 24 lower. Trials: `Z:\Temp\claude\BigWalkMods\trial\` (`flatcheck.py`, `summitcheck.py` with
  `PEAK=x,z`, `displace.py`, `mouth.py`). The gondola's last span climbs 25 degrees, 6.5 m clear at least. The airstrip's
  deck now stands on stilts over 100 m tall down the north-west flank. Still no way up to the summit on foot by the walk
  graph's 27-degree rule; the gondola and the pizzeria's teleporters reach it.
- **The Crystal Cavern's mouth can't be walked up to from outside**: it is 70 m over the north lowland on a 43 to 48
  degree slope (37 in release S), with a shelf at its own level along the hillside to the west-south-west that a test
  player slid off. Players reach the cavern from the mine (the halt and the way down) or by jetpack; a walkable approach
  would be a switchback lane of some 260 m.
- (Probably fixed 2026-11-22: the flat Glass sheet, see Glass above.) Flat-colour materials on the Glass Booth's pad and walls show thin dark grid lines in the game. The same
  material on the test island and causeway does not. Cause unknown.
- `ClearGround` leaves dark flat patches where some boulders were.
- Releases (user, 2026-11-21): each players' zip becomes a release on the GitHub repo (`bwm.ps1 release`); the user
  copies it to their Google Drive and shares it by link as they see fit. The user made the repo public on 2026-11-22;
  leave its visibility alone unless they ask.
- Nothing has been tested with two players. In particular: a standing rider as other players see them (`Riders`
  moves only this PC's player), and seats clicked by a player who is not the host.
- **Sitting down** (the game's own click; the user, 2026-11-25: "players still can't sit in seats"; 2026-11-28: remove
  the auto-seating): a PuzzleSeat is clicked on an unseen box (`clickCenter`, `clickSize`). Ours were 0.6 m cubes about
  the seat's top, half inside its collider, and the game's reach found them only in a narrow band of steep looks down.
  `Kit.SeatClick` now stands the box clear over the seat, 0.1 to 1.0 m above its top and 0.6 to 0.8 m across, at every
  seat (cabins, the pizzeria, coaches, gondola cabins, lift chairs, mantrips). Players' eyes are about level with it, so
  a level look or one 30 degrees down sits them. `tools\record\seattest.py` (Winter Walk's SeatAssist off; it was
  deleted on 2026-11-29) tried a pizzeria chair, a cabin seat and a coach seat with the game's input from 0.9, 1.3 and
  1.8 m in front, level, 30 and 60 degrees down, and from the other three sides at 1.3 m: 12, 11 and 10 of 15 sat;
  every level or 30-degree look from 0.9 or 1.3 m in front sat, only 60 degrees down (the floor short of the seat) and
  some looks from 1.8 m missed. SeatAssist (a use near a seat with nothing under the crosshair sat the player) is gone.
  An F8 mark looking down at a red shape between two arms is the player's own body, not a seat.
- A seat is clicked from within about 2 m (the game's reach): from 2.6 m the test player's `use` did nothing, from
  1.4 m it sat. Beside a mantrip that means standing right at its side.
- Sea cliffs carry big smooth white sheets where the ground shader's "gully" snow lies on 58 degree faces (seen from
  the sea at -1041, -2420); the edges are closed, but the faces could use more rock.
- **Fixed 2026-11-23: physics queries finding nothing** (players "falling" on solid ground in the training room for some
  seconds after joining, the tester's "OFF THE GROUND" round the plaza, dressing checks with thousands "over nothing").
  The island's build had written 24 rocks with no height (NaN: a rock of a cluster off the island's edge), and one
  collider at a NaN position makes every ray and ground check in the whole world find nothing while it is switched on
  (so it came and went with the dressing's culling; some lay near the landing and the plaza). The build no longer writes
  them and `Dresser.Load` leaves out any entry that is not finite. Found by switching every cell on (`Dresser.NearAll`
  etc. = 99999), then `TestHide` by kind. A normal dressing check now finds 8 copies over nothing, not 1,100 to 1,800.
- **The lane up from the landing** (island step 4a, 2026-11-23; players could not climb the bank behind the landing
  beach, 10 m at 35 to 45 degrees): the route from the landing to the plaza is cut down to one in five, 5 m wide, never
  filled, sparing the railway's bed and levelled flats. Walked with `tools\perf\walk.ps1` (beach to 12.7 m, never stuck).
  The other paths are still only searched at up to 27 degrees between grid points and not graded.
- **"Can still faintly see through the ground"** (players, 2026-11-23, on the release with the bridge): not reproduced on
  this PC at any of the six quality levels, day or night, on the mainland, the bridge, the beach or the island. From
  below (inside a mine shed or cut) the ground is not drawn, being one-sided. Needs a player's F8 mark (screenshot and
  place in the debug log).
- A tester's log (2026-11-22, RTX 5070 laptop, 2560x1600, quality level 5): they walked from the mainland onto the isle
  and round the plaza and mine station M9 (about -580..-500, -850..-750). (1) There they were often "OFF THE GROUND"
  while walking: the game's ground check and the debug log's rays found nothing under them (at -516, 13, -779 not
  even the terrain 23 m down), so jump did nothing; what holds them up there is not yet known (check with `ground`
  and `look` in the game). (2) At (-518, 11, -847) they wedged against a small "rock-pointy" dressing rock (grip 0,
  too steep to jump) for over two minutes and quit. `winterwalk\Unstuck.cs` now sets a player who pushes to move
  or jump for `Unstuck.StuckSeconds` (3) without moving, on ground too steep to use or held up off it, back on the
  game's own `lastSafePosition` or the nearest open level spot (`Unstuck.TestRescue` for tests). (3) Their fps was
  35-47 round the plaza and M9, 54-84 elsewhere on the isle and on the mainland.
- Found by the debug log on 2026-11-21, not yet fixed:
  - The "BWM Test" save loads the player into the game's spawn room at (-242, 37, -485) with no collider beneath (not
    even terrain within 500 m) and holds them there, off the ground, unable to jump. Suspect the dev profile's
    SkipIntro (players' installs do not have it): try without it.
  - Memory: fixed 2026-11-22 (the scatter drawn instanced, drawn-only meshes not readable: see "Measuring
    performance"). What is left over the base game (2.3 GB private, 0.8 GB video memory) is mostly the dressing's
    95,500 copies (283,000 game objects), the colliders' meshes and our textures.
  - Drawing: fixed 2026-11-22 by drawing the dressing by distance (see `winterwalk\`) and moving our firs' far LOD to
    about 300 m. Unity reports every renderer as visible (`isVisible` is no guide); measure frame rates instead.
  - Dressing: 27 copies float 0.6 m or more over what is under them (some over the sea or a tunnel cut), 25 stand
    over open sea with nothing under them (near -1817, -2497), 2,749 rocks lie wholly under the ground.
  - Jagged spikes at the rail tunnels' mouths (a tester's screenshot, 2026-11-21): snow-shaded, one-sided triangles
    beside the track at a portal, seen from outside and gone looking back: slivers of the island's ground mesh left
    standing where the ground is cut away over the tunnel (`InCut`), not dressing. A second shot shows one as a tall
    thin sliver rising from the snow past the top of a portal's stone wall: a ground vertex far above its neighbours.
    Suspect `HeightAt`'s smooth curve overshooting at the sharp step where the ground is cut or benched (or the crags
    on steep ground). Separately, 72 dressing rocks reach
    into the rail tunnels or the mine (the biggest 47-59 m granite cliffs through "Mine Walls", e.g. -940, 13, -1158;
    by their boxes, so some may be near misses).
  - Fixed 2026-11-22: seeing through our snow above Low (the shadow variants: see "Sun shadows in our shaders"), the
    slowdown above Low (the island's grass and litter scatter, about a million vertices a district, cast shadows into
    four cascades; now they cast none: uncapped 162-163 fps at Low, Medium and Very High at the summit on this PC's
    RTX 4090, so friends' weaker GPUs are the real test), and ground in the train tunnels (snow galleries; a probe
    from inside every third tunnel point, `look` along the bore at 2.5 m, found them clear).
