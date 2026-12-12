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
| Lifecycle | Plugin, WalkRuntime, Setup, StartFade | A new local player or SDK build invalidates caches. Setup waits for packs and admits work within a cooperative time budget. |
| World | Dresser, Scatter, PuzzleSleep | Prefetch file data on workers. Create and manipulate Unity objects on the game thread. Wake nearby content first. |
| Motion | Driven, Riders, SkiDriver, PlaneDriver, JetpackDriver | Local input controls the local player. Release the mover on termination and respect seats and higher-priority modes. |
| Shared state | Session, SharedIds, JoinFlood, JoinVersion | The host provides seed, identities and puzzle state. Wait for ID repair before resends. Preserve existing lobby attributes. |
| Persistence | SnowTrails, SnowClimate | Only the host writes save-specific checkpoints. Drain pending writes before a final snapshot. Keep the previous readable file. |
| Diagnostics | Diag, PackTrace | Local timing and support logs. Diagnostic patches may fail independently of gameplay. |

The SDK assigns network tickets and constructs linked puzzle objects synchronously. Splitting that operation across frames would make partially loaded state observable to activation and networking. Keep SDK order until a two-PC test can demonstrate equivalence. The SDK reports total pack time. PackTrace measures bundle opening and prefab loading. The remainder includes instantiation, collider cooking, setup and script wiring. Do not interpret it as collider time alone. A prebake experiment needs a separate pack, measured archive bytes and matched cold starts before changing project settings.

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
