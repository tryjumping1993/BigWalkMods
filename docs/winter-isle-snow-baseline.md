# Snow plan: stage 1 baseline (2026-11-29)

Measured before any of the snow plan's code changed (release v2026.11.29-a17a92d's build, the dev profile), with
`tools\perf\snowbase.py`: each place in clear weather and with `WeatherDriver.ForceBlizzard` 1, 30 s of the companion's
`perf` each, uncapped, quality Very High (`render?quality=4`), 13 h, 2560x1440 on this PC's RTX 4090. Stills are in
`shots\snow-baseline-tracks-<place>-<clear|storm>.png`. Later stages are measured with the same script and places
(`python tools\perf\snowbase.py <label>`); the plan's acceptance targets are against the second table.

The places: **shore**, the landing's beach (-478, -765); **grove**, the lowland wood south of the lake (-900, -1560);
**piste**, the stand at the ski lift's top (-1474, -1438); **summit**, the plateau (-1795, -1478); **roofed**, the
Glass Booth's door (-852, -606). The ski run: skis on, straight down the fall line from the piste's stand, 20 s.

The dev profile's `bwm.winterwalk.cfg` had `SnowTracks = false` (the players' install has it on, the default), so the
first run had no tracks at all; the second has them switched on live (`set?path=WinterWalk.Plugin.Tracks.Value`).

## Tracks off (the dev profile as it was)

| Place | Clear: fps / 1% low / worst | Blizzard: fps / 1% low / worst |
|---|---|---|
| shore | 112.0 / 66.2 / 43.0 ms | 110.5 / 68.9 / 55.9 ms |
| grove | 115.1 / 72.0 / 45.1 ms | 114.9 / 71.8 / 40.3 ms |
| piste | 121.5 / 70.9 / 52.5 ms | 120.0 / 71.6 / 41.2 ms |
| summit | 163.1 / 117.0 / 39.5 ms | 163.0 / 117.6 / 51.9 ms |
| roofed | 149.7 / 86.9 / 57.9 ms | 148.5 / 79.3 / 40.8 ms |
| ski run | 121.9 / 68.4 / 39.7 ms | |

## Tracks on (as players have it): the baseline

| Place | Clear: fps / 1% low / worst | Blizzard: fps / 1% low / worst |
|---|---|---|
| shore | 113.5 / 68.3 / 40.9 ms | 111.5 / 66.5 / 58.9 ms |
| grove | 119.5 / 80.0 / 52.1 ms | 117.4 / 72.5 / 41.2 ms |
| piste | 123.1 / 68.5 / 40.1 ms | 121.5 / 69.6 / 53.0 ms |
| summit | 163.4 / 118.7 / 49.8 ms | 163.0 / 118.5 / 39.0 ms |
| roofed | 147.2 / 85.3 / 39.4 ms | 147.1 / 86.1 / 58.9 ms |
| ski run | 119.3 / 62.3 / 54.0 ms | |

- The blizzard (16,000 storm flakes on top of the 9,000 ordinary ones) costs at most 2 fps anywhere on the route.
- Winter Walk's own time (the heartbeat): 0.50 to 0.56 ms a frame standing still, 0.67 ms while skiing, of which the
  tracks were 0.20 ms (they upload the whole 1024 x 1024 window, 1 MB, every frame anything changes in it).
- The ski run went about 100 m down the face and left the groomed run before the measuring ended (the stand is a little
  off the piste): it measures skiing in part. Worst frames of 40 to 59 ms happen everywhere, weather or not.

## Stage 2 (2026-11-29): tracks kept for the whole island and weathered by the snowpack

Same script, places and settings (`python tools\perf\snowbase.py stage2`), the game started for this run.

| Place | Clear: fps / 1% low / worst | Blizzard: fps / 1% low / worst |
|---|---|---|
| shore | 112.0 / 67.2 / 40.6 ms | 110.1 / 62.9 / 40.6 ms |
| grove | 129.3 / 77.8 / 40.3 ms | 129.9 / 79.0 / 38.8 ms |
| piste | 132.9 / 74.9 / 67.9 ms | 131.0 / 77.5 / 45.3 ms |
| summit | 163.1 / 108.3 / 36.7 ms | 162.7 / 112.6 / 47.9 ms |
| roofed | 146.5 / 76.7 / 40.1 ms | 142.4 / 76.1 / 38.9 ms |
| ski run | 130.3 / 76.4 / 51.6 ms | |

- Mean fps is the same or better everywhere (grove, piste and the ski run 8 to 11 % up, which no change of ours explains:
  the run-to-run spread is that large). The 1% lows at the summit (118.7 to 108.3) and roofed (85.3 to 76.7) are down by
  more than the plan's 5 %; between the baseline's own two runs the 1% lows moved by up to 10 % too, so this wants a
  repeat (stage 5's performance gate) before it is believed. Since this run the track driver's ground check no longer
  allocates (one ray instead of `RaycastAll`, and which colliders are snow is remembered instead of asking each
  collider's name every frame).
- The window is sent at most ten times a second, 0.08 to 0.09 ms a send; the tracks no longer appear among Winter Walk's
  three dearest drivers in the heartbeat (they were 0.20 ms a frame).

## Stage 4 (2026-11-29): the cover drawn, firs that shed, spindrift, powder

Same script and places (`python tools\perf\snowbase.py stage4`), a fresh game start.

| Place | Clear: fps / 1% low / worst | Blizzard: fps / 1% low / worst |
|---|---|---|
| shore | 111.4 / 66.7 / 58.5 ms | 109.4 / 62.6 / 41.3 ms |
| grove | 130.2 / 77.9 / 43.8 ms | 127.1 / 73.8 / 41.8 ms |
| piste | 133.6 / 71.2 / 52.2 ms | 130.7 / 77.9 / 39.5 ms |
| summit | 163.0 / 109.9 / 37.2 ms | 162.9 / 115.2 / 39.3 ms |
| roofed | 144.1 / 79.1 / 39.7 ms | 144.7 / 77.0 / 39.1 ms |
| ski run | 127.4 / 68.1 / 66.1 ms | |

The grove's blizzard is the plan's "storm in dense woods": firs shedding two a second at most and spindrift, 1% low
above the baseline's. The summit and roofed places were then measured with the snow's systems on and off in one
session (`docs\winter-isle-snow-gates.md`): the summit is better with them on, and the roofed place's cost (7 % of
the 1% low) was the fir shader's per-pixel loop over shed trees, now per vertex and within noise.
