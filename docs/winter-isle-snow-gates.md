# Persistent snow: the release gates (stage 5)

Where each of the plan's gates (`docs\winter-isle-snow-plan.md`, section 5) stands after stages 1 to 4 were built on
2026-11-29. Everything below was tried on this PC alone, the host on the "BWM Test" save. **Released as a playtest at
the user's word before the multiplayer gate** (the plan would have shipped after all four): 2026.11.29-bda9b72, then the
fix 2026.11.29-6737a66 (the ski spray), which is the one to play. The multiplayer gate below is the friends' walk on it.

## Persistence and recovery: passed alone

- `tools\snow\persisttest.py`: a crossing walk on the flat by the plaza and a ski line down from the lift's top, nine
  points along them probed (each texel's stored relief and the snowpack's net at the pass). All nine identical
  **fresh**, after **travelling to the mainland and reloading every pack** (`game reload`), and after **quitting the
  game and hosting the save again**; the eye-level view of the crossing is the same after the reload and the restart
  (`shots\persist-reloaded-cross.png`, `shots\persist-restarted-cross.png`).
- `tools\snow\savefixture.py`, with disposable copies of the save:
  - a newest file **cut off half way** (an interrupted write): refused, the one before it read;
  - **changed ground** (two blocks' fingerprints altered): those two blocks dropped, the rest kept;
  - a file that names **another save** (both copies): refused; the walk starts from the island's own winter;
  - an **older save** with no snow of its own: the island's own winter (the first hosting of the test save).
- The weather's clock comes back with the save (the offset to the network clock is saved), so a storm resumes in its
  phase; the snowpack resumed at the minute of weather it was saved at.
- Not tried: a save switched to another while the worker is writing (the write carries the save it was taken from, and
  a deleted or left save's write is dropped, but no fixture forces the timing).

## Weather and appearance: passed alone

(The firs' shedding below was replaced on 30 November by snow in their crowns that melts and falls with the weather:
CLAUDE.md, "Snow in the firs' crowns"; `tools/snow/treesnowtest.py`.)

- `tools\snow\snowtest.py -746 -892 --rate 20` (open, sunny flat by the plaza): a walk cuts 56 to 62 mm (all of the
  cover); a storm fills it in 20 s at twenty times the pace; the sun brings it back whole (never deeper than the cover
  left); a walk through 80 mm of new powder cuts 118 mm while the old track lies hidden under it
  (`shots\snowtest-*.png`).
- `tools\snow\effectstest.py`:
  - **cover**: the flat as authored, after a long forced thaw (bare, wet, dark ground with snow lingering in patches,
    the firs round it shedding in clumps) and after a storm (all white again): `shots\fx-cover-*.png`;
  - **shed**: a fir in the grove framed and shed in slow motion (powder from the crown, its puff on the ground), and
    loaded again by a storm (`shots\fx-shed-*.png`); with the dip exaggerated four times the crown bends and springs back
    in every pass, its shadow too (`shots\fx-dip-*.png`);
  - **drift**: spindrift in a forced gale on the lift's top (`shots\fx-drift-*.png`).
- Sun, shade and summit at 13 h after the same thaw: the open shore flat down to 32 mm with heath through it, the shaded
  grove still snowy (40 mm, the firs full), the summit untouched (452 mm): `shots\fx-thaw-*.png`.
- Not yet judged by the user: how it all looks to a player, and whether the pace (open shore bare in about 25 minutes of
  clear days; a storm's 12 mm a minute) feels right.

## Multiplayer: the friends' playtest (partly seen, 29 November)

A two-player walk on 6737a66 (this PC the **client**, 21:45 to 22:40; `session-20261129-214449.log`). Seen, from the
client's log only (the host's lines are on the friend's PC):

- the hello answered with the host's snowpack 0.7 s later, and the host's blocks arriving for the whole 55 minutes
  (3,459 blocks, 14.2 MB held at the end); no snow errors or warnings; the weather's clock kept step with the host's,
  through a storm from 22:03 to 22:19;
- **not shown:** the checksum was compared at the join, when the host had no blocks yet (0 = 0), so it proves nothing;
  the join was not in a storm; no reconnect and no re-hosting; the host's side of the log;
- **found:** the client received 104,818 block messages (38.9 MB, about 12 KB/s) for 3,459 blocks: a block near a
  walker is sent again on every change, so the 32 KiB/s catch-up budget is also the running rate, per friend on the
  host's upload. Fixed on 30 November (bd045f6): a changed block goes once it has settled for 3 s; with a test copy
  and a walk, 44 sends a changed block before, 1.0 after, the copy's checksum the host's (`tools/snow/synctest.py`). The late voice packets in that
  log all came at the join, so nothing shows it hurt the voice chat.

Tried alone: the host streaming every block to itself through Mirror's local connection into a copy, with the budget
and nearest-first order of a real friend, and comparing checksums when caught up (`SnowTrails.TestPeer`: 37 blocks,
11 KB, the same checksum). What the walk with friends must show, from the debug logs (`logs` / Send-Logs) and the
states line ("snow tracks ..."):

0. Every PC's log says "snow climate loaded" (without `WinterIsle.snowclimate` beside the plugin nothing is recorded).
1. Host on the Winter Isle; two friends walk and ski in different places (one on the summit while the host stands on
   the mainland: the host must still record the summit's tracks).
2. A third friend joins **during a storm**. Their log: "asked the host for its snow", "the host's snowpack arrived",
   then "every block of the host's snow has arrived; this PC's is the same as the host's" (or "not the same", with
   counts; a little difference is expected where a PC saw a walker differently). The host's log: "<name> has the snow's
   protocol", "<name> has every block of snow now (N blocks, K KB in S s)".
3. Cross old tracks while the newcomer is catching up; reconnect one friend; then the host quits and hosts the save
   again: the tracks are where they were for everyone.
4. Puzzle lamps and doors still sync while the snow is sent (JoinFlood's rounds go first).

## Performance: passed alone (repeat on the friends' PCs)

`tools\perf\snowbase.py stage4` against the baseline (`docs\winter-isle-snow-baseline.md`): mean fps the same or higher
everywhere (grove, piste and ski run 7 to 9 % up), 1% lows within 3 % at the shore, grove and piste, up 9 % on the ski
run, and down 7 to 11 % at the summit and the roofed place. Measured in one session with the snow's systems switched on
and off (cover, effects, tracks):

| Place | On: fps / 1% low | Off: fps / 1% low |
|---|---|---|
| summit | 162.9 / 115.2, 162.9 / 114.7 | 162.8 / 104.6, 162.7 / 104.6 |
| roofed (after moving the shed loop per vertex) | 143.7 / 75.6, 145.7 / 85.9 | 146.0 / 78.0, 146.8 / 84.6 |

So the summit's lower 1% low is not the snow's (it is better with it on), and at the roofed place the snow costs 1 % of
the mean and nothing measurable of the 1% low. Before the fix it cost 7 % there: every remembered shed fir ran a loop over
a dozen trees for every fir pixel on screen, for up to twenty minutes.

- Winter Walk's own time: the snow's drivers ("tracks", "snow sync", "snow effects") never among the three dearest in
  the heartbeat (each under 0.13 ms a frame); the window is sent at most ten times a second, 0.08 to 0.09 ms a send.
- Memory: 170 blocks after these tests, 0.7 MB (about 4.2 KB a block; the plan's limit of 64 MiB is some 15,000 blocks,
  about 30 km of walked track); the save 55 KB.
- Network: a joining friend is sent 32 KiB/s at most, in messages of 4 KiB at most, after JoinFlood's rounds; the snowpack
  every 5 s is 790 bytes.
- Not measured: GPU time on its own, late-join catch-up on a real connection, a weaker GPU.

## Known gaps (none blocks the gates)

- Which colliders count as snow is remembered by object for the whole walk: after a pack reload (F2) a new collider
  could take an old one's place in memory and be taken for snow or not. Not seen.
- The grass and stick scatter stands as tall over 400 mm of fresh snow as over the authored winter (it is drawn by
  `Scatter`, which does not ask the cover).
- The plan's "limit apparent height near feet, doors and rails" was not needed: snow depth is only drawn in tracks,
  which are never deeper than the cover; nothing raises the ground.
- Today's four island builds left everything other packs read as it was: the dressing, the mine's, the railway's, the
  lamps' and the lights' files are byte for byte the 2026.11.29-a17a92d release's, and nothing under `unity\Land` has
  changed since its commit; so Island Gear, Advent Trail, The Tree, Crystal Cavern and Dinosaurs need no rebuild.
