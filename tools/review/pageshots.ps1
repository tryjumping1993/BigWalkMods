# The matched pictures of the before-and-after review page (2026-12-21: the effects rework and the bridge). Like
# effectshots.ps1, each scene has a fixed place, hour and camera; this set is the one the page shows, most of it from the
# player's own view (the snow in the air, the fire's flames and a hearth's show only there).
#
#   tools\review\pageshots.ps1 -Tag before|after [-Only snow,fire] [-GameRepo <checkout the running game was started from>]
#
# The game must be running and hosting (bwm.ps1 play). Pictures go to <this repo>\shots\effects\page-<Tag>\<scene>.png.
# The dinosaurs are made peaceful and the monsters kept away meanwhile (a dinosaur caught the test player in the middle
# of the first run's bonfire scene, and another stood in front of the fire).
param(
    [Parameter(Mandatory = $true)][string]$Tag,
    [string[]]$Only = @(),
    [string]$GameRepo = ''
)
$Repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
if (-not $GameRepo) { $GameRepo = $Repo }
$Out = Join-Path $Repo "shots\effects\page-$Tag"
New-Item -ItemType Directory -Force $Out | Out-Null
$inv = [Globalization.CultureInfo]::InvariantCulture
function G($q, $t = 120) { try { (Invoke-WebRequest -Uri ("http://127.0.0.1:17361/" + $q) -UseBasicParsing -TimeoutSec $t).Content } catch { "ERR: " + $_.Exception.Message } }
function F($v) { ([double]$v).ToString('0.###', $inv) }
function GroundAt($x, $z) {
    $g = G ("ground?below=500&x=" + (F $x) + "&z=" + (F $z))
    if ($g -match 'ground:\s*(-?[\d.]+)') { return [double]::Parse($Matches[1], $inv) }
    return 0.0
}
function Sitting() { ((G 'player') -split "`n" | Where-Object { $_ -match '^isSittingLocal' }) -match 'True' }
function Pitch() {
    $e = G 'get?path=UnityEngine.Camera.main.transform.eulerAngles'
    if ($e -match '\(?\s*(-?[\d.]+),\s*(-?[\d.]+),\s*(-?[\d.]+)') { $p = [double]::Parse($Matches[1], $inv); if ($p -gt 180) { $p -= 360 }; return $p }
    return 999
}
# turns the player's view to 'want' degrees below the level (negative: above it). The look stick turns some 200 degrees a
# second here, and its pitch is kept across teleports.
function Look([double]$want = 0) {
    for ($i = 0; $i -lt 10; $i++) {
        $p = Pitch; $off = $p - $want
        if ([Math]::Abs($off) -lt 2.5) { break }
        $ms = [int]([Math]::Max(25, [Math]::Min(450, [Math]::Abs($off) / 200.0 * 1000 * 0.8)))
        $dir = if ($off -lt 0) { -1 } else { 1 }
        G ("press?action=stickLookY&value=$dir&ms=$ms") | Out-Null; Start-Sleep -Milliseconds ($ms + 450)
    }
}
# sets the player down at x, z (on the ground there, or at height y) facing yaw, standing
function Place($x, $z, $yaw, [double]$y = [double]::NaN) {
    if ([double]::IsNaN($y)) { $y = (GroundAt $x $z) + 0.85 }
    G ("teleport?x=" + (F $x) + "&y=" + (F $y) + "&z=" + (F $z) + "&yaw=" + (F $yaw)) | Out-Null
    Start-Sleep -Milliseconds 900
    G 'press?action=jump&ms=200' | Out-Null; Start-Sleep -Milliseconds 1100
    if (Sitting) { G 'press?action=jump&ms=200' | Out-Null; Start-Sleep -Milliseconds 1000 }
}
function Hour($h) { G ("time?hour=" + (F $h)) | Out-Null }
function SetW($path, $value) { G ("set?path=WinterWalk." + $path + "&value=" + $value) | Out-Null }
function Fetch($name) {
    $from = Join-Path $GameRepo "shots\pg-$name.png"
    if (Test-Path $from) { Move-Item -Force $from (Join-Path $Out "$name.png") } else { Write-Output "  (no picture for $name)" }
}
function Cam($name, $cx, $cz, $ch, $tx, $tz, $th, $fov = 60) {
    $cy = (GroundAt $cx $cz) + $ch; $ty = (GroundAt $tx $tz) + $th
    G ("shot?file=pg-$name&cx=" + (F $cx) + "&cy=" + (F $cy) + "&cz=" + (F $cz) + "&tx=" + (F $tx) + "&ty=" + (F $ty) + "&tz=" + (F $tz) + "&fov=$fov") | Out-Null
    Fetch $name
}
# the player's own view at an hour (set twice: the clock runs an hour every 37 s, and the sky takes a moment to follow)
function View($name, $hour, $wait = 3) { Hour $hour; Start-Sleep $wait; Hour $hour; Start-Sleep -Milliseconds 600; G "shot?file=pg-$name" | Out-Null; Fetch $name }
function Want($name) { return ($Only.Count -eq 0) -or ($Only | Where-Object { $name -like "$_*" }) }
function LanternNear($x, $z) {
    $file = Join-Path $GameRepo 'profile\BepInEx\plugins\WinterWalk\WinterIsle.lamps'
    $best = $null; $bestD = 1e9
    foreach ($line in Get-Content $file) {
        $p = $line.Trim() -split '\s+'
        if ($p.Count -lt 4 -or $p[0].StartsWith('#')) { continue }
        if ([double]::Parse($p[3], $inv) -ne 1.0) { continue }
        $lx = [double]::Parse($p[0], $inv); $lz = [double]::Parse($p[2], $inv)
        $d = ($lx - $x) * ($lx - $x) + ($lz - $z) * ($lz - $z)
        if ($d -lt $bestD) { $bestD = $d; $best = @($lx, $lz) }
    }
    return $best
}

G 'active?name=GameOverlay&on=0' | Out-Null
G 'render?awake=1' | Out-Null
G 'render?quality=4' | Out-Null
$status = G 'status'
if ($status -notmatch 'players 1') { Write-Output "Not hosting a walk: $status"; exit 1 }
SetW 'DinoDriver.Peaceful' 'true'; SetW 'DinoDriver.MonsterOff' 'true'; SetW 'DinoDriver.MothOff' 'true'
SetW 'DinoDriver.NightFrom' 3; SetW 'DinoDriver.NightTo' 3.01      # (the dinosaurs out for a minute a day only: one walked into two of the first run's pictures)
SetW 'WeatherDriver.ForceBlizzard' -1
Write-Output "pictures into $Out"

# ---- the snow ----
if (Want 'snow') {
    Place -745 -1070 68; Look 12
    View 'snow-morning' 9.5                                      # open snow towards the morning sun: its sparkle and relief
    Hour 9.5; Cam 'snow-sparkle' -745 -1070 1.2 -735 -1066 0.0   # the same, at a walker's feet
    $lamp = LanternNear -760 -1060
    Place ($lamp[0] + 6) ($lamp[1] + 4) ([Math]::Atan2(-6, -4) * 180 / [Math]::PI); Look -3
    View 'snow-noon' 13                                          # a trail lantern and the mountain at noon
    View 'snow-dusk' 18.6 5                                      # ... and as the sun goes
    View 'snow-night-lantern' 0 5                                # ... and at midnight: the lantern, its pool, the snow in its light
}
# ---- the things the snow lies on ----
if (Want 'cabin') {
    Place -760 -830 300; Hour 13; Start-Sleep 2; Hour 13
    Cam 'cabin-day' -760 -831 2.2 -772.9 -822.6 2.4              # a hamlet cabin: its roof's snow, its icicles
    Hour 13; Cam 'cabin-eaves' -766 -826 1.5 -772.9 -822.6 3.2 40
    # inside Hamlet cabin 1, before its hearth (its lamps' places: find?name=Room Light Cabin Hamlet 1)
    $dx = -717.64 - (-716.4); $dz = -895.34 - (-893.8)
    Place -716.4 -893.8 ([Math]::Atan2($dx, $dz) * 180 / [Math]::PI) 9.3; Look 22
    View 'cabin-hearth' 20
    Place -757 -836 315; Look 0
    View 'cabin-night' 0 5
}
# ---- the plaza's lights ----
if (Want 'lights') {
    Place -655 -790 250; Look -6
    View 'lights-plaza-dusk' 18.4 5                              # The Tree and the plaza as the lights come on
    View 'lights-plaza-night' 0 5
    Place -690 -770 215; Look -4
    View 'lights-strings-night' 0 5                              # the plaza's strings of bulbs
}
# ---- the frozen lake ----
if (Want 'lake') {
    Place -800 -985 215; Hour 13; Start-Sleep 2; Hour 13
    Cam 'lake-day' -800 -985 1.35 -822 -1012 0.0
    Hour 16.8; Start-Sleep 3; Hour 16.8
    Cam 'lake-low-sun' -806 -992 1.2 -840 -1020 0.0
}
# ---- fire ----
if (Want 'fire') {
    # a bonfire on the airfield's level strip, 11 m before the player
    $x0 = -560; $z0 = -881; $yawd = 70.0
    Place $x0 $z0 $yawd; Look 0; Hour 13; Start-Sleep 2
    $ahead = 11.0; $yaw = $yawd * [Math]::PI / 180.0
    $fx = $x0 + [Math]::Sin($yaw) * $ahead; $fz = $z0 + [Math]::Cos($yaw) * $ahead
    $drop = ((GroundAt $x0 $z0) + 0.75 + 0.6) - (GroundAt $fx $fz)
    SetW 'MonsterFire.TestAhead' (F $ahead); SetW 'MonsterFire.TestDrop' (F $drop); SetW 'MonsterFire.TestRadius' 2.2
    SetW 'MonsterFire.TestBonfire' 'true'; Start-Sleep 9
    View 'fire-bonfire-day' 13
    View 'fire-bonfire-night' 0 5
    Hour 0; Cam 'fire-bonfire-far' ($x0 - 14) ($z0 - 16) 1.7 $fx $fz 1.5     # from further off: what it lights
    SetW 'MonsterFire.TestBonfire' 'false'; Start-Sleep 3
    # a cabin alight
    Place -757 -836 315; Look 0; Hour 13; Start-Sleep 2
    SetW 'BuildingFire.TestNearest' 'true'; Start-Sleep 10
    View 'fire-cabin-day' 13
    View 'fire-cabin-night' 0 5
    Start-Sleep 50      # (let it burn out before the next scene)
}
# ---- the covered bridge (its middle, looking to the island) ----
if (Want 'bridge') {
    SetW 'Walkway.Off' 'true'       # (the new build's belt would carry the player on; the old build has no such switch and no belt)
    Place -413.3 -729.75 250.5 2.15; Look 4
    View 'bridge-day' 13
    View 'bridge-night' 0 5
    Place -386.5 -722.1 250.5 2.4; Look 0                       # before its mainland portal
    View 'bridge-portal-dusk' 18.4 5
    SetW 'Walkway.Off' 'false'
}
# ---- other places ----
if (Want 'places') {
    G 'teleport?x=-1490&y=98&z=-1093&yaw=180' | Out-Null; Start-Sleep 1; G 'press?action=jump&ms=200' | Out-Null; Start-Sleep 2; Look 0
    View 'cavern' 13 4
    G 'teleport?x=-640&y=601.2&z=-900&yaw=60' | Out-Null; Start-Sleep 1; G 'press?action=jump&ms=200' | Out-Null; Start-Sleep 2; Look 0
    View 'ice-island' 13 4
    G 'teleport?x=-1763.8&y=602.6&z=-1496.6&yaw=225' | Out-Null; Start-Sleep 1; G 'press?action=jump&ms=200' | Out-Null; Start-Sleep 2; Look 0
    View 'restaurant' 20 4
}
# ---- a blizzard (last: the new build's storm takes a minute to die away, and stood in every scene shot after it) ----
if (Want 'blizzard') {
    Place -760 -1060 255; Look 0; Hour 13; Start-Sleep 2
    SetW 'WeatherDriver.ForceBlizzard' 1; Start-Sleep 25
    View 'blizzard-day' 13
    View 'blizzard-night' 0 5
    SetW 'WeatherDriver.ForceBlizzard' -1; Start-Sleep 12
}
Hour 13
Write-Output 'done'
