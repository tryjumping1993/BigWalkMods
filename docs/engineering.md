# Engineering guide

## Local builds

Use Windows PowerShell, Git, Python 3.12, the .NET 10 SDK with .NET 6 targeting packs, and Unity 6000.3.17f1. Keep this checkout, Unity caches and build scratch on Z. Restore the existing private profile and launch once to generate the game's interop assemblies. Never check them in.

    python -m venv .venv
    .\.venv\Scripts\python.exe -m pip install -r tools\requirements.txt
    .\tools\bwm.ps1 doctor
    .\tools\bwm.ps1 test offline
    .\tools\bwm.ps1 build-changed -DryRun
    .\tools\bwm.ps1 build-changed
    .\tools\bwm.ps1 companion
    .\tools\bwm.ps1 validate

The first incremental build establishes local receipts. Shared builder code, scripts, generated art, sites and terrain inputs invalidate the full dependent set. Local definition changes rebuild their pack. A changed island invalidates everything using its land, mine or dressing outputs. After resiting, run build-changed again. Partial, unchecked or failed exports cannot certify a full release. Keep existing scene roots and the permanent ID file. Inspect generated diffs for unexpected changes to identities or sites.

Run builds and the game separately. Keep the local affinity mask and capped development play. Only the developer profile contains the localhost companion. Never ship it or use production saves for tests.

## Runtime ownership

| Responsibility | Entry points | Contract |
|---|---|---|
| Lifecycle | Plugin, WalkRuntime, Setup, StartFade | A new local player or SDK build invalidates caches: `WalkRuntime.Tick` counts up `Generation` (Outside, then WaitingForPacks, SettingUp, and Ready or Degraded once the drivers' set-up ends), clears its own root and name caches, `Driven` and `GearItems`. A driver that keeps objects of a walk stores the generation it found them in and searches again when it changes (TowerLog, BuildingFire, PlaneDriver, SkiDriver, SnowTrails). `CanDiscover` says when searching is worth it (the packs built, or 8 s of waiting). Setup waits for packs and admits work within a cooperative time budget. |
| World | Dresser, Scatter, PuzzleSleep | Prefetch file data on workers. Create and manipulate Unity objects on the game thread. Wake nearby content first. |
| Motion | Driven, Riders, SkiDriver, PlaneDriver, JetpackDriver | Local input controls the local player. Release the mover on termination and respect seats and higher-priority modes. |
| Shared state | Session, SharedIds, JoinFlood, JoinVersion | The host provides seed, identities and puzzle state. Wait for ID repair before resends. Preserve existing lobby attributes. |
| Persistence | SnowTrails, SnowClimate | Only the host writes save-specific checkpoints. Drain pending writes before a final snapshot. Keep the previous readable file. |
| Diagnostics | Diag, PackTrace | Local timing and support logs. Diagnostic patches may fail independently of gameplay. |

The SDK assigns network tickets and constructs linked puzzle objects synchronously. Splitting that operation across frames would make partially loaded state observable to activation and networking. Keep SDK order until a two-PC test can demonstrate equivalence. The SDK reports total pack time. PackTrace measures bundle opening and prefab loading. The remainder includes instantiation, collider cooking, setup and script wiring. Do not interpret it as collider time alone. A prebake experiment needs a separate pack, measured archive bytes and matched cold starts before changing project settings. Done on 2026-12-12 with the island's pack: baked, it was built in the game in 533 ms instead of 867, for 23 MB more (164.6 to 187.8 MB), and the fade released 9.3 s into the walk against 9.5. Left off: the time is behind the black screen, and a hard disk reads the extra bytes at a cold start in about what the baking saves.

## Reproducing tests

- With the game closed, run `bench startup -Label candidate` to launch the developer profile, host BWM Test and exercise input for one minute. The command leaves the game open. Capture a second sample after a clean quit. Keep cold and warm results separate. For menu-only launches use bench vanilla or bench menu with the installed profile.
- Run test game on the BWM Test host for shared ID repair, local snow synchronization, movement, a puzzle start/stop and a pack reload. Run test ride to write four ride CSVs under logs. Restart the game after changing assemblies.
- Run bench visits for representative locations, bench views for a controlled uncapped pass across 12 viewpoints, and bench soak for a 30-minute sample. Use separate labels, then compare -Label candidate -Baseline previous. Inspect large frames individually and repeat suspected regressions. Report -Label candidate reads the recorded data.
- Run package after a clean tested commit, then verify-package with the full path to the ZIP. New version names prevent overwriting previous releases. Runtime binaries are pinned by hash in the installer inventory. Update that inventory only after reviewing the binaries, versions and notices. A manifest checks integrity, not publisher identity.
- Test the candidate in a separate installation before publishing. Do not publish automatically. Record pending checks and regressions in the ledger.

## Riding design

The reference is the emphasis on edge control, speed and landing technique in the [1080 Snowboarding guide](https://manualzz.com/doc/7427427/nintendo-1080-snowboarding-video-game-operation-card). The original handling remains the default. Set PrototypeRiding in the plugin configuration or toggle WinterWalk.SkiDriver.Prototype through the companion.

The ski profile transfers weight in 95 ms and the board in 170 ms. Steering is bounded, with lateral acceleration limited by edge grip, pitch, contact recovery and fresh snow. The model preserves the incoming tangent velocity at takeoff, adds a slope-biased impulse for deliberate jumps and projects onto the landing surface. Bad alignment or high normal impact costs more speed. Forward input poles at low speed and reduces drag when tucked. Pull back for progressive braking. The camera stays level. Obstacles cannot add energy in the prototype.

Big Air assumes a 9.81 m/s² ballistic arc off the last face. The prototype preserves that gravity. Check every lane with both types of equipment and measure the speed at the lip before changing window geometry. For Slalom check all gate changes. For Downhill test a mixed pair entering the same lane together, including stopping to wait for a partner.

Pulling back is an edge brake: the edges brake by `RideModel.BrakeShare` (0.55) of their grip, so skis hold a pace on up to about 42 degrees and a board on 38 (as friction alone a full brake held nothing over 27). A rider is stopped by an obstacle only after two steps held back. The runs are groomed by the island's build (`WinterIslePuzzle.GroomRuns`: no rise, nothing over 38 degrees along a run), since the model adds no energy and the old handling's pop over a lump was the only thing that got skiers past the humps. Slalom's rows may stand on up to 34 degrees.

The course tests are `tools\ride\` (`bigair.py`, `slalom.py SLOW FAST worst|random`, `downhill.py SLOW FAST worst|middle|random`), run against the hosting game. They drive the one test player: never run two at once, and do not chain them in a shell command that keeps going when one is stopped.

## Multiplayer audit (2026-12-12)

Phase 3 of the plan asked for every multiplayer feature to be audited for host authority, late joining and state
recovery. Big Walk ends a walk for everyone when its host leaves, so "recovery" here means a joiner arriving late, or a
message being lost or overtaken, not a new host. **Nothing below has been tried with a second PC**: the column "checked"
says what one PC could show (a loopback, a test hook, the host's own path).

Every shared thing is one of three kinds. *Clocked*: worked out alike on every PC from the network clock and the walk's
seed, nothing sent (the fight club's bouts, the dinosaurs' calm walks, blizzards, the gondola and lifts, the trains' and
mantrips' running between the host's plans). *Published*: the host writes a SyncedString (state: the latest value wins,
and the SDK sends every value again after a join, which JoinFlood spreads over sixteenths every 0.15 s). *Reported*: a
client sends a SyncedEvent to the host (client to host only: the SDK drops host-to-client events), and the host
publishes the outcome.

| Feature | Decides | Channel | A late joiner | Weak spot | Checked |
|---|---|---|---|---|---|
| Puzzle parts (lamps, doors, displays) | host (SDK) | the SDK's own values | resent after the join (JoinFlood) | a part whose network id differs between PCs: SharedIds below | host only |
| Network ids of puzzle parts | host | `shared ids summary`, `detail`, `ask` | compares a hash a puzzle, asks for its list, moves its parts, asks for a resend | a part on one PC only is settled after one exchange; the game's own objects keep their ids | `SharedIds.TestSelf` (the joiner's path from the host's own lists) |
| The walk's seed | host | `session seed` | heard with the puzzles' state, 0 until then; caches made with 0 are dropped | the first seconds of clocked things differ until it arrives | three game starts, one PC |
| Tower unlocks | host | `unlocks` | its own count until the host's mask arrives | a joiner may see gear locked or open for a moment | `Unlocks.ForceMask` |
| Trains | host plans | `rail orders` | the plans and the clock place every car | none known | host only |
| Mantrips' hold | host | `mine hold` | offset and paused-since | a press is the host's; a client's press goes through the SDK's button | host only |
| Fixed radios' ids | host | `radio ids` | waits up to 90 s for the host's list | until then its radios reach nothing | not with two PCs |
| Planes | the pilot's PC | `plane reports` to the host, `plane poses` | the poses, carried on at their speed | ten poses a second at most | `PlaneDriver.TestGhost` (a second copy drawn from the published poses) |
| Dinosaurs: chases, startles, rides | host; each PC reports noise and a rider's pose | `dino reports`, `dino orders` | the orders | a rider's view is their own PC's; others see the published pose | host only |
| Light guns, missiles, hookshot beams | host judges | `crossbow bolt` (one value, four kinds) | nothing to catch up (momentary) | two events within one sync can overwrite each other: a quick hook and its end can reach a joiner as just the end (no beam drawn; damage is the host's) | `HookshotDriver.TestEcho` |
| The monster | host | `monster orders` (with the last 36 burns) | the orders; burns older than a tree's or a building's regrowth are skipped, the rest caught up | none known | `OrdersCheck` round trip, host only |
| Mothra and the fight between them | host | `moth orders` | the orders | none known | `OrdersCheck` round trip, host only |
| Buildings on fire, burnt trees | every PC from the monster's burns | (the monster's orders) | caught up from the burns' times | none known | host only |
| Fight club bets and prizes | host; bouts clocked | `fight club`, `fight club asks` | the state line | a bet that reaches the host more than 0.6 s after the bell is dropped (the pips show the host's bets) | host only |
| Crystal cavern | host judges each PC's shot | `crystal state`, `crystal beam`, `crystal shots` | the state | none known | host only |
| Prop hunt | host | `prop hunt`, `prop hunt asks` | the state line; a joiner mid-round watches | none known | dummy hiders and seekers, host only |
| Santa's sleigh | host: when, and by what places | `ice puzzle` of the kind "sleigh" (SantaSleigh) | the line; it joins the flight where the clock has it | each PC makes Santa of its own player's parts: the same model everywhere | host only |
| The ice island's baby T-rex | host walks it; any PC pets it | `ice puzzle`, `ice puzzle asks` of the kind "rex" | the line | its place arrives seven times a second and is eased on other PCs | host only |
| Light the Tree and console shuffles | host | `light the tree slots`, `console order` | the order | none known | host only |
| Snow: the snowpack, tracks | host | Mirror message 0xB5A1 after a hello (the lobby's `bcwsnow`) | blocks nearest the friend first, then a checksum; changes sent once settled | a friend's own presses in the 2 s before a block arrives are pressed again | `SnowTrails.TestPeer` (a loopback copy) |
| Versions | each PC | lobby attributes `bcwver`, `bcwsnow` | the join message names the host's version | only a joiner with this code sees the message | `JoinVersion.TestHost` |
