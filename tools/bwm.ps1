# Big Walk Mods command line.
#   tools\bwm.ps1 build <Puzzle> [-Resite] [-NoPreview] [-NoExport] [-AllowIssues]
#   tools\bwm.ps1 build-all | list | dump-world | setup
#   tools\bwm.ps1 launch        start the game with mods (a normal Steam launch stays vanilla)
#   tools\bwm.ps1 package [<version>]   the players' download and installer (tools\install\Package.ps1)
#   tools\bwm.ps1 release [<version>] [-Notes <file>]   that zip as a private GitHub release
#   tools\bwm.ps1 log           the mod loader's lines about puzzles from the last game run
#   tools\bwm.ps1 logs [n] [-Full]   Winter Walk's debug log of the latest session (n = 2 the one before...)
# Unity commands run the editor headless and print only the framework's own "[BWM]" lines; the full Unity log
# is logs\unity-<command>.log. Exit code 0 means the command succeeded.
param(
    [Parameter(Mandatory = $true, Position = 0)]
    [ValidateSet('build', 'build-all', 'list', 'clipcheck', 'dump-world', 'part-metrics', 'survey', 'setup', 'launch', 'log', 'logs', 'companion', 'game', 'play', 'package', 'release', 'doctor', 'build-changed', 'validate', 'test', 'bench', 'compare', 'verify-package', 'report', 'graphics', 'shaders')]
    [string]$Command,
    [Parameter(Position = 1)][string]$Puzzle,
    [switch]$DryRun,
    [string]$Baseline,
    [string]$Label = 'latest',
    [switch]$Full,
    [string]$Notes,
    [switch]$Resite,
    [switch]$NoPreview,
    [switch]$NoExport,
    [switch]$AllowIssues,
    # what stands on the summit: Both (the default: this repository's releases), LaCarreta alone (the wider audience's
    # edition) or CastIronPizza alone. Also from $env:BWM_RESTAURANT, which bwm.local.ps1 may set. See SummitTerrace.cs.
    [ValidateSet('', 'Both', 'LaCarreta', 'CastIronPizza')][string]$Restaurant = ''
)

$Repo = Split-Path $PSScriptRoot -Parent
if (Test-Path "$Repo\.venv\Scripts\python.exe") { $env:PATH = "$Repo\.venv\Scripts;" + $env:PATH }
$pipeline = Join-Path $PSScriptRoot 'pipeline.py'
if ($Command -in 'build','build-all','build-changed','bench','test','companion','doctor','package','verify-package','report','compare','validate') {
    New-Item -ItemType Directory -Force -Path "$Repo\logs" | Out-Null
}
$Unity = 'Z:\Unity\6000.3.17f1\Editor\Unity.exe'
$HubApp = 'shell:AppsFolder\UnityTechnologies.UnityHub_2vrhnee42bhxm!UnityHub'

# Settings for this machine only (not committed), e.g.  $env:BWM_AFFINITY = 'FFFFFFCF'
# A machine without the first PC's Z: drive sets there: $Unity (the editor's exe), $HubApp (the Hub's exe),
# $env:BWM_SCRATCH (scratch files: Unity's temp folder, the players' zips) and, if the game is not found through
# Steam's library list, $env:BWM_GAME_DATA (the game's Big Walk_Data\data.unity3d, which the map importer reads).
$local = Join-Path $Repo 'bwm.local.ps1'
if (Test-Path $local) { . $local }
$Scratch = if ($env:BWM_SCRATCH) { $env:BWM_SCRATCH } else { 'Z:\Temp\claude\BigWalkMods' }
if (-not $env:BWM_DIST) { $env:BWM_DIST = Join-Path $Scratch 'dist' }
if (-not $env:BWM_GAME_DATA -and -not (Test-Path 'Z:\SteamLibrary\steamapps\common\Big Walk\Big Walk_Data\data.unity3d')) {
    . (Join-Path $PSScriptRoot 'install\Install-Common.ps1')
    $found = Find-Game
    if ($found) { $env:BWM_GAME_DATA = Join-Path $found 'Big Walk_Data\data.unity3d' }
}

# The summit's restaurants (the build flag): the argument, else the environment, else both. Everything this script
# starts (Unity, tools\pipeline.py) reads it from the environment.
if ($Restaurant) { $env:BWM_RESTAURANT = $Restaurant }
if (-not $env:BWM_RESTAURANT) { $env:BWM_RESTAURANT = 'Both' }
if ($env:BWM_RESTAURANT -notin 'Both', 'LaCarreta', 'CastIronPizza') { throw "BWM_RESTAURANT is '$($env:BWM_RESTAURANT)': it must be Both, LaCarreta or CastIronPizza" }
# A build with one restaurant has it on the south-west terrace: the other's pack must not be among the profile's packs
function Remove-BwmOtherRestaurant {
    if ($env:BWM_RESTAURANT -eq 'Both') { return }
    $other = if ($env:BWM_RESTAURANT -eq 'LaCarreta') { 'CastIronPizza' } else { 'LaCarreta' }
    $pack = Join-Path $Repo "profile\BepInEx\plugins\BigPuzzleSDK\$other.puzzlepack"
    if (Test-Path $pack) { Remove-Item $pack -Force; Write-Host "[BWM] took $other.puzzlepack out of the profile: this build's restaurant is $($env:BWM_RESTAURANT)" }
}

# Steam's arguments for a modded start: Doorstop is told on the command line to load the dev profile, so it does
# even when a players' install (tools\install) has put its own BepInEx in the game folder
$SteamGameArgs = @('-applaunch', '1478500', '--doorstop-enabled', 'true',
    '--doorstop-target-assembly', (Join-Path $Repo 'profile\BepInEx\core\BepInEx.Unity.IL2CPP.dll'),
    '--doorstop-clr-runtime-coreclr-path', (Join-Path $Repo 'profile\dotnet\coreclr.dll'),
    '--doorstop-clr-corlib-dir', (Join-Path $Repo 'profile\dotnet'))
if ($env:BWM_GAME_ARGS) { $SteamGameArgs += $env:BWM_GAME_ARGS -split ' ' }      # (for tests: -force-d3d12)

# Optional, for a machine with a faulty CPU core: BWM_AFFINITY is a hex mask of the logical CPUs Unity and the game
# may use (FFFFFFCF leaves out CPUs 4 and 5); processes they start inherit it. Unset, nothing changes.
function Set-BwmAffinity($process) {
    if (-not $env:BWM_AFFINITY -or -not $process) { return }
    try { $process.ProcessorAffinity = [IntPtr][Convert]::ToInt64($env:BWM_AFFINITY, 16) }
    catch { Write-Warning ("Could not set the CPU affinity: " + $_.Exception.Message) }
}

# The snow surface maps are generated, not committed: make them when they are missing or older than their generator
# (needs Python with numpy, scipy and Pillow:  pip install --user numpy scipy pillow)
function Update-BwmSnowMaps {
    $script = Join-Path $Repo 'tools\snowtex.py'
    $dir = Join-Path $Repo 'unity\Assets\Textures\Snow'
    $stale = $false
    foreach ($f in 'SnowWind_N.png', 'SnowWind_H.png', 'SnowWind_O.png', 'SnowMacro.png', 'SnowGrain_N.png', 'SnowGrain_H.png', 'SnowTrack_N.png', 'SnowTrack_H.png') {
        $file = Join-Path $dir $f
        if (-not (Test-Path $file) -or (Get-Item $file).LastWriteTimeUtc -lt (Get-Item $script).LastWriteTimeUtc) { $stale = $true }
    }
    if (-not $stale) { return }
    $p = Start-Process -FilePath python -ArgumentList ('"' + $script + '"') -PassThru -NoNewWindow
    $null = $p.Handle      # (without the handle held, ExitCode reads empty and a good run is reported as failed)
    Set-BwmAffinity $p
    $p.WaitForExit()
    if ($p.ExitCode -ne 0) { Write-Warning 'tools\snowtex.py failed; the snow will be drawn without its surface maps.' }
}

function Update-BwmTreeMaps {
    $script = Join-Path $Repo 'tools\treetex.py'
    $dir = Join-Path $Repo 'unity\Assets\Textures\Trees'
    $stale = $false
    foreach ($f in 'FirFronds_C.png', 'FirFronds_N.png', 'FirFronds_M.png', 'FirBark_C.png', 'FirBark_N.png', 'BirchBark_C.png', 'BirchBark_N.png', 'BirchTwigs_C.png', 'BirchTwigs_N.png', 'BirchTwigs_M.png') {
        $file = Join-Path $dir $f
        if (-not (Test-Path $file) -or (Get-Item $file).LastWriteTimeUtc -lt (Get-Item $script).LastWriteTimeUtc) { $stale = $true }
    }
    if (-not $stale) { return }
    $p = Start-Process -FilePath python -ArgumentList ('"' + $script + '"') -PassThru -NoNewWindow
    $null = $p.Handle      # (without the handle held, ExitCode reads empty and a good run is reported as failed)
    Set-BwmAffinity $p
    $p.WaitForExit()
    if ($p.ExitCode -ne 0) { Write-Warning 'tools\treetex.py failed; the trees will be drawn without their textures.' }
}

# The built stone's texture (tools/stonetex.py): the portals', hoods', galleries' and sheds' dressed stone
function Update-BwmStoneMaps {
    $script = Join-Path $Repo 'tools\stonetex.py'
    $file = Join-Path $Repo 'unity\Assets\Textures\Stone\StoneBlocks.png'
    $small = Join-Path $Repo 'unity\Assets\Textures\Stone\StoneBlocksSmall.png'
    if ((Test-Path $file) -and (Test-Path $small) -and (Get-Item $file).LastWriteTimeUtc -ge (Get-Item $script).LastWriteTimeUtc) { return }
    $p = Start-Process -FilePath python -ArgumentList ('"' + $script + '"') -PassThru -NoNewWindow
    $null = $p.Handle
    Set-BwmAffinity $p
    $p.WaitForExit()
    if ($p.ExitCode -ne 0) { Write-Warning 'tools\stonetex.py failed; the built stone will be drawn without its texture.' }
}

# The pizzeria's atlas, normal map and logo decal (tools/pizzeria_art.py, tools/pizzeria_logo.py) are generated too:
# about 30 MB of PNG for each regeneration, so they are not committed
function Update-BwmPizzeriaArt {
    # (only the restaurants this build has: La Carreta's atlas is tools/carreta_art.py's, painted with pizzeria_art.py's
    # helpers, so it is stale when either script is newer)
    $jobs = New-Object System.Collections.ArrayList
    if ($env:BWM_RESTAURANT -ne 'CastIronPizza') {
        [void]$jobs.Add(@{ Script = 'carreta_art.py'; Files = @('CarretaAtlas.png', 'CarretaNormals.png', 'CarretaAtlas.json'); Dir = 'Carreta'; Deps = @('pizzeria_art.py') })
    }
    if ($env:BWM_RESTAURANT -ne 'LaCarreta') {
        [void]$jobs.Add(@{ Script = 'pizzeria_art.py'; Files = @('CastIronAtlas.png', 'CastIronNormals.png', 'CastIronAtlas.json'); Dir = 'Pizzeria'; Deps = @() })
        [void]$jobs.Add(@{ Script = 'pizzeria_logo.py'; Files = @('CastIronLogoInk.png'); Dir = 'Pizzeria'; Deps = @() })
    }
    foreach ($job in $jobs) {
        $dir = Join-Path $Repo ('unity\Assets\Textures\' + $job.Dir)
        $script = Join-Path (Join-Path $Repo 'tools') $job.Script
        $newest = (Get-Item $script).LastWriteTimeUtc
        foreach ($dep in $job.Deps) { $t = (Get-Item (Join-Path (Join-Path $Repo 'tools') $dep)).LastWriteTimeUtc; if ($t -gt $newest) { $newest = $t } }
        $stale = $false
        foreach ($f in $job.Files) {
            $file = Join-Path $dir $f
            if (-not (Test-Path $file) -or (Get-Item $file).LastWriteTimeUtc -lt $newest) { $stale = $true }
        }
        if (-not $stale) { continue }
        $p = Start-Process -FilePath python -ArgumentList ('"' + $script + '"') -PassThru -NoNewWindow
        $null = $p.Handle
        Set-BwmAffinity $p
        $p.WaitForExit()
        if ($p.ExitCode -ne 0) { Write-Warning ($job.Script + ' failed; the restaurant cannot be built without it.') }
    }
}

# The warehouse's texture array (tools/warehouse_art.py, Prop Hunt's inside): two 6144 x 4096 PNGs and their list, not
# committed, painted again when the script is newer than they are
function Update-BwmWarehouseArt {
    $dir = Join-Path $Repo 'unity\Assets\Textures\Warehouse'
    $script = Join-Path $Repo 'tools\warehouse_art.py'
    if (-not (Test-Path $script)) { return }
    $stale = $false
    foreach ($f in @('WarehouseAlbedo.png', 'WarehouseNormals.png', 'WarehouseLayers.json')) {
        $file = Join-Path $dir $f
        if (-not (Test-Path $file) -or (Get-Item $file).LastWriteTimeUtc -lt (Get-Item $script).LastWriteTimeUtc) { $stale = $true }
    }
    if (-not $stale) { return }
    $p = Start-Process -FilePath python -ArgumentList ('"' + $script + '"') -PassThru -NoNewWindow
    $null = $p.Handle
    Set-BwmAffinity $p
    $p.WaitForExit()
    if ($p.ExitCode -ne 0) { Write-Warning 'tools\warehouse_art.py failed; the warehouse cannot be built without it.' }
}

# The puzzles' how-to-play boards (tools/howto_art.py, from docs/puzzle-variety/howto.json) are small and committed;
# they are painted again when the text or the painter is newer than they are
function Update-BwmHowTo {
    $script = Join-Path $Repo 'tools\howto_art.py'
    $text = Join-Path $Repo 'docs\puzzle-variety\howto.json'
    $dir = Join-Path $Repo 'unity\Assets\Textures\HowTo'
    $newest = @((Get-Item $script).LastWriteTimeUtc, (Get-Item $text).LastWriteTimeUtc) | Sort-Object | Select-Object -Last 1
    $boards = @(Get-ChildItem -Path $dir -Filter *.png -ErrorAction SilentlyContinue)
    if ($boards.Count -gt 0 -and -not ($boards | Where-Object { $_.LastWriteTimeUtc -lt $newest })) { return }
    $p = Start-Process -FilePath python -ArgumentList ('"' + $script + '"') -PassThru -NoNewWindow
    $null = $p.Handle
    Set-BwmAffinity $p
    $p.WaitForExit()
    if ($p.ExitCode -ne 0) { Write-Warning 'tools\howto_art.py failed; puzzles are built without their how-to-play boards.' }
}

function Invoke-BwmUnity([string]$Method, [string[]]$Extra) {
    if (Get-Process 'Big Walk' -ErrorAction SilentlyContinue) { Write-Output 'Close Big Walk before opening Unity.'; return 2 }
    if (-not (Test-Path $Unity)) { Write-Output "Unity editor not found at $Unity"; return 2 }
    if ($Method -like 'Build*') { Remove-BwmOtherRestaurant; Update-BwmSnowMaps; Update-BwmTreeMaps; Update-BwmStoneMaps; Update-BwmPizzeriaArt; Update-BwmWarehouseArt; Update-BwmHowTo }
    # (a build lane, BWM_LANE set, is its own copy of the project, so another editor on another copy is no conflict;
    # the check below still catches a second editor on this copy, by its project path in the command line)
    if ($env:BWM_LANE) {
        $mine = (Join-Path $Repo 'unity').ToLowerInvariant()
        $busy = Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" -ErrorAction SilentlyContinue | Where-Object { $_.CommandLine -and $_.CommandLine.ToLowerInvariant().Contains($mine) }
        if ($busy) { Write-Output 'A Unity editor already has this lane''s project open.'; return 2 }
    }
    elseif (Get-Process Unity -ErrorAction SilentlyContinue) { Write-Output 'A Unity editor is already running; close it first (two editors cannot open one project).'; return 2 }
    # The editor only finds its licence through Unity Hub's licensing service, so the Hub must be running and signed in.
    if (-not (Get-Process 'Unity.Licensing.Client' -ErrorAction SilentlyContinue)) {
        Start-Process $HubApp
        $deadline = (Get-Date).AddSeconds(60)
        while ((Get-Date) -lt $deadline -and -not (Get-Process 'Unity.Licensing.Client' -ErrorAction SilentlyContinue)) { Start-Sleep -Milliseconds 500 }
        Start-Sleep -Seconds 3
    }
    if (Test-Path 'Z:\Unity') { $env:UPM_CACHE_ROOT = 'Z:\Unity\cache\upm' }      # keep Unity's package cache off the first PC's C:
    # Unity's temporary files (the SDK exports each pack through %TEMP%\DefaultCompany\unity\PuzzleExportTemp): in the
    # scratch folder, one folder per build lane, or lanes exporting at the same moment overwrite each other's bundle
    $tmp = Join-Path (Join-Path $Scratch 'unity-temp') $(if ($env:BWM_LANE) { 'lane' + $env:BWM_LANE } else { 'main' })
    New-Item -ItemType Directory -Force $tmp | Out-Null
    $env:TEMP = $tmp; $env:TMP = $tmp
    New-Item -ItemType Directory -Force (Join-Path $Repo 'logs') | Out-Null
    $log = Join-Path $Repo "logs\unity-$Command.log"
    $unityArgs = @('-batchmode', '-projectPath', (Join-Path $Repo 'unity'), '-executeMethod', "Bwm.Cli.$Method", '-logFile', $log) + $Extra
    $sw = [Diagnostics.Stopwatch]::StartNew()
    # Not -Wait: that also waits for Unity's compiler server (VBCSCompiler), which lingers for minutes after the editor exits
    $p = Start-Process -FilePath $Unity -ArgumentList $unityArgs -PassThru
    Set-BwmAffinity $p
    $p.WaitForExit()
    $seen = @{}
    Select-String -Path $log -Pattern '\[BWM\]|error CS\d+|\[PuzzleExporter\]|No valid Unity Editor license|Scripts have compiler errors' |
        ForEach-Object { $_.Line.Trim() } | Where-Object { -not $seen.ContainsKey($_) } | ForEach-Object { $seen[$_] = 1; $_ }
    Write-Output ("unity exit code {0} after {1}s (log: {2})" -f $p.ExitCode, [int]$sw.Elapsed.TotalSeconds, $log)
    return $p.ExitCode
}

$code = 0
switch ($Command) {
    { $_ -in 'bench','report','compare' } {
        if ($Command -eq 'bench' -and $Puzzle -in 'startup','menu','vanilla' -and (Get-Process 'Big Walk' -ErrorAction SilentlyContinue)) { throw 'Close the game before measuring startup.' }
        if ($Command -eq 'bench' -and (Get-Process 'Unity' -ErrorAction SilentlyContinue)) { throw 'Wait for Unity to exit before benchmarking.' }
        $scenario = if ($Puzzle) { $Puzzle } else { 'entry' }
        & python (Join-Path $PSScriptRoot 'bench.py') $Command $scenario $Label $Baseline
        exit $LASTEXITCODE
    }
    'test' {
        $env:TEMP = $env:TMP = Join-Path $Repo 'logs'
        if ($Puzzle -and $Puzzle -notin 'offline','game','ride') { throw 'Use test offline, test game or test ride' }
        $ErrorActionPreference = 'Stop'
        if (-not $Puzzle -or $Puzzle -eq 'offline') {
            & python (Join-Path $PSScriptRoot 'checks.py') offline
            if ($LASTEXITCODE) { exit $LASTEXITCODE }
            & dotnet run --project (Join-Path $PSScriptRoot 'tests\Models.csproj')
            if ($LASTEXITCODE) { exit $LASTEXITCODE }
            & (Join-Path $PSScriptRoot 'tests\Installer.ps1')
        } else {
            & python (Join-Path $PSScriptRoot 'checks.py') $Puzzle
            exit $LASTEXITCODE
        }
        exit 0
    }
    'doctor' {
        if (-not (Test-Path $Unity)) { throw "Unity not found at $Unity" }
        Write-Output "Editor $Unity, affinity $env:BWM_AFFINITY"
        & python $pipeline doctor
        exit $LASTEXITCODE
    }
    'validate' { & python $pipeline validate; exit $LASTEXITCODE }
    'build-changed' {
        $plan = @(& python $pipeline plan)
        if ($LASTEXITCODE) { exit $LASTEXITCODE }
        if (-not $plan.Count) { Write-Output 'Packs up to date.'; exit 0 }
        $plan | Write-Output
        if ($DryRun) { exit 0 }
        $Puzzle = ($plan | ForEach-Object { ($_ -split ' ')[0] }) -join ','
        $out = Invoke-BwmUnity 'Build' @('-bwmPuzzle', $Puzzle, '-bwmNoPreview')
    }
    'build' {
        if (-not $Puzzle) { Write-Output 'Usage: bwm.ps1 build <Puzzle>'; exit 2 }
        $extra = @('-bwmPuzzle', $Puzzle)
        if ($Resite) { $extra += '-bwmResite' }
        if ($NoPreview) { $extra += '-bwmNoPreview' }
        if ($NoExport) { $extra += '-bwmNoExport' }
        if ($AllowIssues) { $extra += '-bwmAllowIssues' }
        $out = Invoke-BwmUnity 'Build' $extra
    }
    'build-all' { $extra = @(); if ($NoPreview) { $extra += '-bwmNoPreview' }; $out = Invoke-BwmUnity 'BuildAll' $extra }
    'list' { $out = Invoke-BwmUnity 'List' @() }
    'shaders' { $extra = @(); if ($Puzzle) { $extra += '-bwmPuzzle'; $extra += $Puzzle }; $out = Invoke-BwmUnity 'Shaders' $extra }      # every shader of ours compiled, each error and warning once (shaders <Name>: only those whose file name contains it)
    'graphics' { $out = Invoke-BwmUnity 'Graphics' @() }      # Winter Walk's own shaders (bounced light, extra frames) into winterwalk\WinterWalk.graphics
    'clipcheck' { $out = Invoke-BwmUnity 'ClipCheckAll' @() }
    'dump-world' { $out = Invoke-BwmUnity 'DumpWorld' @() }
    'part-metrics' { $out = Invoke-BwmUnity 'PartMetrics' @() }
    'survey' { $out = Invoke-BwmUnity 'Survey' @() }
    'setup' { $out = Invoke-BwmUnity 'SetupProject' @() }
    'launch' {
        if (Get-Process 'Unity' -ErrorAction SilentlyContinue) { throw 'Wait for Unity to exit before launching.' }
        if (Get-Process 'Big Walk' -ErrorAction SilentlyContinue) { Set-BwmAffinity (Get-Process 'Big Walk' | Select-Object -First 1); Write-Output 'Big Walk is already running. In game: Ctrl+F2 reloads puzzles, Ctrl+F1 teleports to the dev puzzle.'; exit 0 }
        Start-Process -FilePath 'C:\Program Files (x86)\Steam\steam.exe' -ArgumentList $SteamGameArgs
        # keep the game off a faulty core (BWM_AFFINITY), as play does: Steam starts it, so wait for its process.
        # (2026-11-21: a launch without this crashed with a one-bit-wrong code address after a hardware error on CPU 4)
        if ($env:BWM_AFFINITY) {
            $deadline = (Get-Date).AddSeconds(120); $game = $null
            while ((Get-Date) -lt $deadline -and -not $game) { $game = Get-Process 'Big Walk' -ErrorAction SilentlyContinue | Select-Object -First 1; if (-not $game) { Start-Sleep -Seconds 1 } }
            if ($game) { Set-BwmAffinity $game; Write-Output ('Kept Big Walk to the CPUs in mask ' + $env:BWM_AFFINITY + '.') } else { Write-Output 'Big Walk did not start within 2 minutes (is Steam signed in?); its CPU affinity is not set.' }
        }
        Write-Output 'Launched Big Walk with mods. Logs: bwm.ps1 logs (the debug log), profile\BepInEx\LogOutput.log'
        exit 0
    }
    'companion' {
        $env:TEMP = $env:TMP = Join-Path $Repo 'logs'
        # Builds the test companion plugin into the profile. The game must be closed (Windows locks a loaded DLL).
        if (Get-Process 'Big Walk' -ErrorAction SilentlyContinue) { Write-Output 'Close Big Walk first (bwm.ps1 game quit).'; exit 2 }
        & 'C:\Program Files\dotnet\dotnet.exe' build (Join-Path $Repo 'companion') -c Release -nologo -v q
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        # ...and Winter Walk, the edition's own plugin (sky and light), which every player needs
        & 'C:\Program Files\dotnet\dotnet.exe' build (Join-Path $Repo 'winterwalk') -c Release -nologo -v q
        if ($LASTEXITCODE) { exit $LASTEXITCODE }
        & python $pipeline plugin
        exit $LASTEXITCODE
    }
    'play' {
        # (the first PC's faulty CPU core froze it under a build and the game together; a machine without that fault may
        # say so in bwm.local.ps1 with $env:BWM_GAME_WITH_UNITY = '1' and test in the game while a build lane runs)
        if ((Get-Process 'Unity' -ErrorAction SilentlyContinue) -and -not $env:BWM_GAME_WITH_UNITY) { throw 'Wait for Unity to exit before playing.' }
        # Starts the game with mods (if it is not running) and hosts a walk on the dedicated 'BWM Test' save
        if (-not (Get-Process 'Big Walk' -ErrorAction SilentlyContinue)) {
            Start-Process -FilePath 'C:\Program Files (x86)\Steam\steam.exe' -ArgumentList $SteamGameArgs
        }
        $deadline = (Get-Date).AddSeconds(180); $state = ''; $pinned = $false
        while ((Get-Date) -lt $deadline) {
            if (-not $pinned) { $game = Get-Process 'Big Walk' -ErrorAction SilentlyContinue | Select-Object -First 1; if ($game) { Set-BwmAffinity $game; $pinned = $true } }
            # (micCheck: the game's welcome and microphone check, which a profile without the intro-skipping helper stops at;
            # the companion's host presses its Continue)
            try { $state = (Invoke-WebRequest -Uri 'http://127.0.0.1:17361/menu' -UseBasicParsing -TimeoutSec 5).Content; if ($state -match 'title|micCheck|in a walk') { break } } catch { }
            Start-Sleep -Seconds 2
        }
        if ($state -notmatch 'title|micCheck|in a walk') { Write-Output 'The game did not reach its menu (is Steam signed in? is the companion built?).'; exit 1 }
        # Limit the menu before hosting as well. Host waits for 120 game frames.
        function Set-BwmPlayCap {
            # Test runs are capped at 30 fps (BWM_FPS overrides; 0 leaves the game's own limit): less heat and power
            # for screenshots that do not need more
            $fps = if ($env:BWM_FPS) { [int]$env:BWM_FPS } else { 30 }
            if ($fps -gt 0) {
                foreach ($q in @('set?path=UnityEngine.QualitySettings.vSyncCount&value=0', "set?path=UnityEngine.Application.targetFrameRate&value=$fps")) {
                    try { (Invoke-WebRequest -Uri ("http://127.0.0.1:17361/" + $q) -UseBasicParsing -TimeoutSec 30).Content } catch { Write-Output ("frame cap not set: " + $_.Exception.Message) }
                }
            }
        }
        Set-BwmPlayCap
        (Invoke-WebRequest -Uri 'http://127.0.0.1:17361/host' -UseBasicParsing -TimeoutSec 240).Content
        Set-BwmPlayCap
        exit 0
    }
    'game' {
        # Sends one command to the running game's companion, e.g.  bwm.ps1 game status   or   bwm.ps1 game 'teleport?puzzle=BwmTutorial'
        $cmd = if ($Puzzle) { $Puzzle } else { 'help' }
        try { (Invoke-WebRequest -Uri ("http://127.0.0.1:17361/" + $cmd) -UseBasicParsing -TimeoutSec 200).Content; exit 0 }
        catch { Write-Output ("The companion did not answer (" + $_.Exception.Message + "). Is the game running with mods?"); exit 1 }
    }
    'release' {
        # A players' zip as a release on the private GitHub repo, for the user's own versioning (they copy it to Google
        # Drive themselves): bwm.ps1 release [<version>] [-Notes <file>]; without a version, the newest zip
        $dist = $env:BWM_DIST
        # (this repository's releases are the default edition, both restaurants on the summit: never a zip with one alone,
        # whose version ends in -lc or -cip; La Carreta alone is for the wider audience's repository)
        $zip = if ($Puzzle) { Join-Path $dist ("BigChristmasWalk-" + $Puzzle + ".zip") } else { (Get-ChildItem -Path $dist -Filter 'BigChristmasWalk-*.zip' | Where-Object { $_.BaseName -notmatch '-(cip|lc)$' } | Sort-Object LastWriteTime | Select-Object -Last 1).FullName }
        if (-not $zip -or -not (Test-Path $zip)) { Write-Output "No players' zip to release (bwm.ps1 package first)."; exit 1 }
        $version = [IO.Path]::GetFileNameWithoutExtension($zip).Substring('BigChristmasWalk-'.Length)
        if ($version -match '-(cip|lc)$') { Write-Output "That zip has one restaurant alone: this repository's releases are the default edition, with both."; exit 1 }
        & python (Join-Path $PSScriptRoot 'release.py') verify $zip | Out-Null
        if ($LASTEXITCODE -ne 0) { Write-Output "The zip does not verify (bwm.ps1 verify-package)."; exit 1 }
        $inside = & python -c "import zipfile,sys; n=zipfile.ZipFile(sys.argv[1]).namelist(); print(any('CastIronPizza.puzzlepack' in x for x in n) and any('LaCarreta.puzzlepack' in x for x in n))" $zip
        if ("$inside".Trim() -ne 'True') { Write-Output "That zip does not hold both restaurants' packs: not this repository's edition."; exit 1 }
        $commit = (& git -C $Repo rev-parse ($version.Split('-')[-1])).Trim()
        if ($LASTEXITCODE -ne 0) { Write-Output "The zip's commit ($version) is not in this repo."; exit 1 }
        $noteArgs = if ($Notes) { @('--notes-file', $Notes) } else { @('--notes', ("Players' download, built from " + $version + ". Unzip, run Install.cmd; see README.txt inside.")) }
        & gh release create ("v" + $version) $zip --repo tryjumping1993/BigWalkMods --target $commit --title ("Big Christmas Walk " + $version) @noteArgs
        exit $LASTEXITCODE
    }
    'verify-package' {
        if (-not $Puzzle) { throw 'Pass a path to the ZIP' }
        & python (Join-Path $PSScriptRoot 'release.py') verify $Puzzle
        exit $LASTEXITCODE
    }
    'package' {
        # The players' zip with its installer (tools\install\README.txt is what they read)
        & (Join-Path $PSScriptRoot 'install\Package.ps1') -Version $Puzzle
        exit $LASTEXITCODE
    }
    'logs' {
        # Winter Walk's debug log (winterwalk\Diag.cs): the header, then what matters from a session: what became of
        # the one before, warnings and errors, snapshots, marks, slow frames, walk events, the last heartbeat.
        # bwm.ps1 logs [n]: n = 1 the latest session (default), 2 the one before...  Add -Full for every line.
        $dir = Join-Path $env:USERPROFILE 'AppData\LocalLow\House House\Big Walk\WinterWalk-logs'
        $files = @(Get-ChildItem -Path $dir -Filter 'session-*.log' -ErrorAction SilentlyContinue | Sort-Object Name -Descending)
        if ($files.Count -eq 0) { Write-Output "No debug logs in $dir yet."; exit 1 }
        $n = if ($Puzzle -match '^\d+$') { [int]$Puzzle } else { 1 }
        if ($n -lt 1 -or $n -gt $files.Count) { Write-Output ("There are " + $files.Count + " session logs."); exit 1 }
        $file = $files[$n - 1].FullName
        Write-Output "== $file"
        # (the game keeps the latest open for writing: read it alongside)
        $fsr = New-Object IO.FileStream($file, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]'ReadWrite, Delete')
        $reader = New-Object IO.StreamReader($fsr)
        $lines = $reader.ReadToEnd() -split "`r?`n"
        $reader.Dispose()
        if ($Full) { $lines; exit 0 }
        $pattern = '\[(Warning|Error  |Fatal  ):|\[slow\]|\[perf\]|\[mark|\[states\]|SNAPSHOT|previous session|session ended|Winter Walk: (in a walk|left the walk|players in|came onto|left the Winter|dressing check|how this PC|debug log|dressed the island|.* moving the player|CPU affinity|back on the ground)'
        $part = 'header'; $show = $false; $lastBeat = $null
        foreach ($line in $lines) {
            if ($line.StartsWith('---- BepInEx')) { $part = 'startup'; continue }
            if ($line.StartsWith('---- live')) { $part = 'live'; continue }
            if ($part -eq 'header') { $line; continue }
            if ($part -eq 'startup') { continue }
            if ($line -match '^\d\d:\d\d:\d\d\.\d{3} ') {
                $show = $line -match $pattern
                if ($line.Contains('[hb]')) { $lastBeat = $line }
                if ($show -and $line.Contains('[Warning:') -and $line -notmatch 'Winter Walk|Big Puzzle SDK') { $show = $line -notmatch 'LogEOS|Dissonance|TickTracker|already has echo|SetGameName|BWM Test' }
            }
            if ($show) { $line }
        }
        if ($lastBeat) { Write-Output '-- last heartbeat:'; $lastBeat }
        exit 0
    }
    'log' {
        $log = Join-Path $Repo 'profile\BepInEx\LogOutput.log'
        if (-not (Test-Path $log)) { Write-Output 'No game log yet.'; exit 1 }
        Select-String -Path $log -Pattern 'Big Puzzle SDK\]|\[Creator\]|\[Error|\[Fatal' | ForEach-Object { $_.Line }
        exit 0
    }
}
# Invoke-BwmUnity writes its lines and then its exit code; the code is the last item
if ($out -is [array]) { $code = $out[-1]; $out[0..($out.Count - 2)] } else { $code = $out }
if ($code -eq 0 -and $Command -in 'build','build-all','build-changed' -and -not $NoExport -and -not $AllowIssues) {
    if ($Command -eq 'build-all') { & python $pipeline record } else { & python $pipeline record $Puzzle }
    exit $LASTEXITCODE
}
if ($code -eq 0 -and $Command -eq 'graphics') { & python $pipeline graphics; exit $LASTEXITCODE }
exit $code
