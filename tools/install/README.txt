BIG CHRISTMAS WALK  (version: see version.txt)
================================================

A winter island for Big Walk: puzzles, a railway, a mine, skiing, planes, and more. It is a mod, so everyone you walk
with needs it installed, at the same version.

You need: Big Walk on Steam, on Windows, and at least 4 GB of free disk space during updates.

INSTALL
  1. Close Big Walk.
  2. Unzip this whole download somewhere (right-click the zip > Extract All). Do not run it from inside the zip.
  3. Double-click Install.cmd. It finds Big Walk through Steam and copies the mod into the game's folder.
     Use a trusted download. If Windows warns you, verify the source before continuing.
  4. Start Big Walk from Steam as usual. The FIRST start takes a few minutes and needs the internet (the mod loader
     prepares itself; a black console window may flash). Later starts are quick.
  The island lies off the coast near the start of the walk; follow the causeway.

UPDATE
  Close Big Walk, extract the new ZIP to a fresh folder and run Install.cmd.
  The installer checks all files and keeps a rollback copy until it finishes.
  If interrupted, run Install.cmd again before starting Big Walk.
  To return to a previous release, run its installer with the game closed.
  Keep everyone on the same version. Avoid combining independent mod loaders.

UNINSTALL
  Double-click Uninstall.cmd to remove the mod and restore replaced files. Settings and caches remain.
  (Steam's "Verify integrity of game files" does NOT remove mods: use Uninstall.cmd.)

NOTES
  - With the mod installed, Big Walk always starts with it. Mod progress belongs to your walk; snow is saved
    separately alongside it. The island is best kept on its own save slot.
  - Everyone in a walk must have the same version, or the island's puzzles will not match up.

SETTINGS
  In the game's own Settings, last in the list: Christmas Walk. For you alone: screen space illumination, hardware ray
  tracing and frame generation (all off to begin with), snow effects, snow on players, how loud footsteps in the snow
  are, how skis and boards handle.
  "For the host" opens planes, lifts, mantrips, trains, hookshots or jetpacks without their towers in the walks you host,
  puts up the puzzles' hint posts (off to begin with: a post by each start with the puzzle's name; look at it and press use
  for its rules), and sends the monsters away.
  Hardware ray tracing needs a graphics card that can, and -force-d3d12 in Big Walk's launch options on Steam; with it on,
  screen space illumination is not used. Uninstalling the mod takes all of this out of the game's menus again.

WORKS WITH
  Made for and tested with:   Big Walk 1.6.0 on Steam, Windows 11 (64-bit)
  Included in the download:   BepInEx 6 (IL2CPP, build 788), the Big Puzzle SDK 0.1.7, the .NET runtime it needs
  Not tested:                 other BepInEx mods alongside it, Steam Deck or Linux (Proton), a Mac
  Not supported:              copies of Big Walk not installed through Steam (the installer finds the game there)
  A Big Walk update can break parts of the mod until a new version of it comes out.

KNOWN ISSUES
  - Seats are clicked from close up: within about 2 m, looking at the seat.
  - Much of the mod has been tried by one player at a time. Each version's CHANGELOG.txt says what has not yet been
    tried with others; if something works for one of you and not another, the F8 marks below help most.

SOMETHING WRONG? (a crash, being stuck, slowness, something odd)
  - While playing, press F8 the moment you see it. That marks the moment in the mod's debug log, with a screenshot.
  - Close Big Walk and double-click Send-Logs.cmd to make a ZIP on your Desktop.
    Screenshots are optional. Nothing is uploaded. Review names, paths and reports before sharing.
  - Entering a walk, the screen stays black for a few seconds with a small snowflake pulsing in the corner while the
    island is set up. If the walk cannot start, check that everyone has the same version and that the download was
    fully extracted.
  - Skis and the snowboard handle in a new way since this version: look where you want to go, push forward to pole or
    tuck, pull back to brake (hard enough to hold your speed on the steep runs), jump as usual. The old handling is a
    choice in the settings (below).
  - The mod keeps a debug log of each of your last 40 game starts (in AppData\LocalLow\House House\Big Walk\
    WinterWalk-logs). It holds no saves; it does name you and your PC. Turn it off with DebugLog = false in
    BepInEx\config\bwm.winterwalk.cfg in the game's folder.

Built on BepInEx and the Big Puzzle SDK by markviews, with other open-source parts: see THIRD-PARTY-NOTICES.txt and
the licenses folder. Big Walk is by House House; this is an unofficial fan mod and contains none of the game's files.
