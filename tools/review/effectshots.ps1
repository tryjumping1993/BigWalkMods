# Matched pictures of the mod's graphical effects, for before-and-after comparison (2026-12-21: the final review of
# the snow, the fire, the lights and the other shaders). Each scene has a fixed place, hour and camera, so two runs of
# different builds can be laid side by side.
#
#   tools\review\effectshots.ps1 -Tag before [-Only snow-noon,fire] [-GameRepo <checkout the running game was started from>]
#
# The game must be running and hosting (bwm.ps1 play). Pictures go to <this repo>\shots\effects\<Tag>\<scene>.png.
# Scenes named "pv-..." are taken from the player's own camera (they show the game's fog and the snow in the air, which
# a picture's own camera does not); the others from a camera set at a place by the scene.
# -GameRepo: the companion saves into the shots folder of the checkout its profile belongs to (a build lane's, if the
# game was started from one): the pictures are fetched from there.
# The ice island floats at 600 m over the plaza and the airfield: heights are asked for under 500 m (ground?below=500),
# and the snowfield scenes stand on a drift field well clear of its disc (the first run's cameras were set down on it).
param(
    [Parameter(Mandatory = $true)][string]$Tag,
    [string[]]$Only = @(),
    [string]$GameRepo = ''
)
$Repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
if (-not $GameRepo) { $GameRepo = $Repo }
$Out = Join-Path $Repo "shots\effects\$Tag"
New-Item -ItemType Directory -Force $Out | Out-Null
$inv = [Globalization.CultureInfo]::InvariantCulture
function G($q, $t = 120) { try { (Invoke-WebRequest -Uri ("http://127.0.0.1:17361/" + $q) -UseBasicParsing -TimeoutSec $t).Content } catch { "ERR: " + $_.Exception.Message } }
function F($v) { ([double]$v).ToString('0.##', $inv) }
function GroundAt($x, $z) {
    $g = G ("ground?below=500&x=" + (F $x) + "&z=" + (F $z))
    if ($g -match 'ground:\s*(-?[\d.]+)') { return [double]::Parse($Matches[1], $inv) }
    return 0.0
}
function Sitting() { ((G 'player') -split "`n" | Where-Object { $_ -match '^isSittingLocal' }) -match 'True' }
# sets the player down on the ground at x, z facing yaw, standing (a teleported player is seated until it jumps)
function Place($x, $z, $yaw, [double]$y = [double]::NaN) {
    if ([double]::IsNaN($y)) { $y = (GroundAt $x $z) + 0.85 }
    G ("teleport?x=" + (F $x) + "&y=" + (F $y) + "&z=" + (F $z) + "&yaw=" + (F $yaw)) | Out-Null
    Start-Sleep -Milliseconds 900
    G 'press?action=jump&ms=200' | Out-Null; Start-Sleep -Milliseconds 900
    if (Sitting) { G 'press?action=jump&ms=200' | Out-Null; Start-Sleep -Milliseconds 900 }
}
function Hour($h) { G ("time?hour=" + (F $h)) | Out-Null }
function SetW($path, $value) { G ("set?path=WinterWalk." + $path + "&value=" + $value) | Out-Null }
function Fetch($name) {
    $from = Join-Path $GameRepo "shots\fx-$name.png"
    if (Test-Path $from) { Move-Item -Force $from (Join-Path $Out "$name.png") } else { Write-Output "  (no picture for $name)" }
}
# a picture from a camera at (cx, cz), ch over the ground there, looking at (tx, tz), th over the ground there
function Cam($name, $cx, $cz, $ch, $tx, $tz, $th, $fov = 60) {
    $cy = (GroundAt $cx $cz) + $ch; $ty = (GroundAt $tx $tz) + $th
    G ("shot?file=fx-$name&cx=" + (F $cx) + "&cy=" + (F $cy) + "&cz=" + (F $cz) + "&tx=" + (F $tx) + "&ty=" + (F $ty) + "&tz=" + (F $tz) + "&fov=$fov") | Out-Null
    Fetch $name
}
function View($name) { G "shot?file=fx-$name" | Out-Null; Fetch $name }
function Want($name) { return ($Only.Count -eq 0) -or ($Only | Where-Object { $name -like "$_*" }) }
# the island's lantern nearest a place (its lamps' list beside the plugin: x y z power; a lantern has power 1)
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
Write-Output "pictures into $Out"

# ---- snow on the ground ----
if (Want 'snow-noon') {
    Place -700 -1058 255; Hour 13; Start-Sleep 2; Hour 13
    Cam 'snow-noon-near' -700 -1058 1.35 -707 -1060 0.0         # at a walker's feet, a few metres of snow
    Cam 'snow-noon-field' -700 -1058 1.35 -770 -1077 1.0        # across open snow
    Place -666 -816 102; Hour 13
    Cam 'snow-noon-plaza' -666 -816 1.35 -645 -820.5 1.5        # the plaza (review viewpoint w1)
    Place -888 -891 266; Hour 13
    Cam 'snow-noon-mountain' -888 -891 1.6 -1100 -905 60        # towards the mountain (w2)
}
if (Want 'snow-low') {
    Place -700 -1058 255; Hour 16.7; Start-Sleep 3; Hour 16.7
    Cam 'snow-low-west' -700 -1058 1.35 -770 -1077 1.0
    Cam 'snow-low-east' -745 -1070 1.35 -690 -1055 1.0
    Cam 'snow-low-near' -700 -1058 0.9 -705 -1059.5 0.0
    Hour 8.2; Start-Sleep 3; Hour 8.2
    Cam 'snow-morning-west' -700 -1058 1.35 -770 -1077 1.0
    Cam 'snow-morning-east' -745 -1070 1.35 -690 -1055 1.0
}
if (Want 'snow-tracks') {
    Place -704 -1052 255; Hour 14
    G 'press?action=moveY&ms=5000' | Out-Null
    Hour 14
    Cam 'snow-tracks' -702 -1049 1.2 -710 -1054 0.0
}
# ---- snow on things ----
if (Want 'things') {
    Place -760 -830 300; Hour 13; Start-Sleep 2; Hour 13
    Cam 'things-cabin' -760 -831 2.2 -772.9 -822.6 2.4          # a hamlet cabin's roof and walls
    Cam 'things-cabin-eaves' -766 -826 1.5 -772.9 -822.6 3.2 40
    Place -744 -1105 226; Hour 13
    Cam 'things-firs' -744 -1105 1.4 -770 -1130 6               # firs (w6)
    Cam 'things-fir-near' -744 -1105 1.4 -750 -1111 3.5 45
    Hour 16.9; Start-Sleep 3; Hour 16.9
    Cam 'things-firs-low' -744 -1105 1.4 -770 -1130 6
}
# ---- night: lamps and Christmas lights on the snow ----
if (Want 'night') {
    Place -666 -816 102; Hour 0; Start-Sleep 4; Hour 0
    Cam 'night-plaza' -666 -816 1.35 -645 -820.5 1.5
    Hour 0
    Cam 'night-plaza-near' -690 -806 1.2 -698 -800 0.2
    $lamp = LanternNear -760 -1060
    if ($lamp) {
        Place ($lamp[0] + 4) ($lamp[1] + 3) 230; Hour 0; Start-Sleep 2; Hour 0
        Cam 'night-lantern' ($lamp[0] + 5.5) ($lamp[1] + 4) 1.3 $lamp[0] $lamp[1] 0.9      # a path lantern and its pool on the snow
        Hour 0
        Cam 'night-lantern-near' ($lamp[0] + 2.2) ($lamp[1] + 1.2) 0.8 ($lamp[0] + 0.4) ($lamp[1] + 0.2) 0.0
    }
    Place -760 -830 300; Hour 0; Start-Sleep 2; Hour 0
    Cam 'night-cabin' -760 -831 2.2 -772.9 -822.6 2.4
}
# ---- snow in the air (the player's own view) ----
if (Want 'pv-snowfall') {
    Place -760 -1060 255; Hour 13; Start-Sleep 3; Hour 13
    View 'pv-snowfall-day'
    SetW 'WeatherDriver.ForceBlizzard' 1; Start-Sleep 25; Hour 13
    View 'pv-blizzard-day'
    Hour 0; Start-Sleep 4; Hour 0
    View 'pv-blizzard-night'
    SetW 'WeatherDriver.ForceBlizzard' -1; Start-Sleep 10
    Hour 0
    View 'pv-snowfall-night'
}
# ---- fire ----
if (Want 'fire') {
    Place -700 -1058 255; Hour 13; Start-Sleep 2
    # the test bonfire stands TestAhead before the camera and TestDrop under it: on this sloping field that has to be the
    # ground's own height there (left at its 1.35 m, the first baseline's fire hung 5 m up in the air)
    $ahead = 12.0; $yaw = 255.0 * [Math]::PI / 180.0
    $fx = -700 + [Math]::Sin($yaw) * $ahead; $fz = -1058 + [Math]::Cos($yaw) * $ahead
    $drop = ((GroundAt -700 -1058) + 0.75 + 0.6) - (GroundAt $fx $fz)
    SetW 'MonsterFire.TestAhead' (F $ahead); SetW 'MonsterFire.TestDrop' (F $drop)
    SetW 'MonsterFire.TestBonfire' 'true'; Start-Sleep 7; Hour 13
    View 'fire-bonfire-day'
    $s = G 'get?path=WinterWalk.MonsterFire.State'; Write-Output ("  fire: " + $s.Trim())
    Hour 0; Start-Sleep 5; Hour 0
    View 'fire-bonfire-night'
    SetW 'MonsterFire.TestBonfire' 'false'; Start-Sleep 3
    Place -757 -836 315; Hour 13; Start-Sleep 2
    SetW 'BuildingFire.TestNearest' 'true'; Start-Sleep 9; Hour 13
    View 'fire-cabin-day'
    Hour 0; Start-Sleep 5; Hour 0
    View 'fire-cabin-night'
    Start-Sleep 60      # (let it burn out before the next scene)
}
# ---- other surfaces ----
if (Want 'ice') {
    Place -800 -985 215; Hour 13; Start-Sleep 2; Hour 13
    Cam 'ice-lake' -800 -985 1.35 -822 -1012 0.0                # the frozen lake
    Cam 'ice-lake-low' -806 -992 0.7 -822 -1012 0.0
}
if (Want 'cavern') {
    Place -1490 -1093 0 98; Hour 13; Start-Sleep 4
    View 'pv-cavern'
}
Hour 13
SetW 'WeatherDriver.ForceBlizzard' -1
Write-Output 'done'
