# Makes the players' download: Z:\Temp\claude\BigWalkMods\dist\BigChristmasWalk-<version>.zip (BWM_DIST overrides the
# folder). Run through  tools\bwm.ps1 package [-Puzzle <version>]  after building the packs and the plugins.
#
# The zip holds Install.cmd / Uninstall.cmd (and their scripts), README.txt, version.txt and payload\, which mirrors the
# game folder: the Doorstop loader (winhttp.dll, enabled, paths relative to the game folder), BepInEx's core and .NET
# runtime from the dev profile, BepInEx.cfg (console off), the Big Puzzle SDK mod, every island pack and
# WinterWalkScripts.dll (in plugins\BigChristmasWalk), and the Winter Walk plugin with its data files. Left out: the companion and the other dev
# helpers, the tutorial pack, BepInEx's generated folders (interop, cache, unity-libs: each player's first start makes
# them) and our own plugin configs (the plugins write their defaults).
param([string]$Version = '')

$ErrorActionPreference = 'Stop'
$Repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
$Profile = Join-Path $Repo 'profile'
. (Join-Path $PSScriptRoot 'Install-Common.ps1')      # Find-Game: Big Walk's folder, from Steam's library list
$Game = Find-Game
if (-not $Game) { throw 'Big Walk is not in any Steam library.' }
$Dist = if ($env:BWM_DIST) { $env:BWM_DIST } else { 'Z:\Temp\claude\BigWalkMods\dist' }

if (-not $Version) {
    $commit = (& git -C $Repo rev-parse --short HEAD).Trim()
    $Version = (Get-Date -Format 'yyyy.MM.dd') + '-' + $commit
}
# The summit's restaurants are a build flag (unity\Assets\Editor\Puzzles\SummitTerrace.cs). The default zip has both and
# is what this repository's releases ship. A zip with one alone says so in its version: -lc for La Carreta (the wider
# audience's, for its own repository), -cip for Cast Iron Pizza. So no edition can be taken for another, players of
# different editions cannot join each other's walks unnoticed, and bwm.ps1 release takes the default one only.
if ($env:BWM_RESTAURANT -eq 'CastIronPizza' -and $Version -notmatch '-cip$') { $Version += '-cip' }
if ($env:BWM_RESTAURANT -eq 'LaCarreta' -and $Version -notmatch '-lc$') { $Version += '-lc' }
$dirty = & git -C $Repo status --porcelain -- unity winterwalk tools/install
if ($dirty) { Write-Warning 'There are uncommitted changes in unity\, winterwalk\ or tools\install\: the version stamp names the last commit.' }

if ($Version -notmatch '^[a-zA-Z0-9][a-zA-Z0-9._-]*$') { throw 'Invalid release version' }
& python (Join-Path $Repo 'tools\pipeline.py') release
if ($LASTEXITCODE) { throw 'Build validation failed' }
$name = "BigChristmasWalk-$Version"
New-Item -ItemType Directory -Force -Path $Dist | Out-Null
$stage = Join-Path $Dist $name
$zip = Join-Path $Dist "$name.zip"
if ((Test-Path -LiteralPath $stage) -or (Test-Path -LiteralPath $zip)) { throw 'Release already exists. Use a new version.' }
$payload = Join-Path $stage 'payload'
New-Item -ItemType Directory -Path $payload | Out-Null

function Copy-Into($from, $to) {
    if (-not (Test-Path -LiteralPath $from)) { throw "Missing: $from" }
    $dest = Join-Path $payload $to
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $dest) | Out-Null
    Copy-Item -LiteralPath $from -Destination $dest -Recurse -Force
}

# the loader: Doorstop's proxy DLL and version marker, from the game folder this PC set up
Copy-Into (Join-Path $Game 'winhttp.dll') 'winhttp.dll'
Copy-Into (Join-Path $Game '.doorstop_version') '.doorstop_version'
$ini = Get-Content (Join-Path $Game 'doorstop_config.ini')
$ini = $ini -replace '^enabled\s*=.*$', 'enabled = true' `
            -replace '^target_assembly\s*=.*$', 'target_assembly = BepInEx\core\BepInEx.Unity.IL2CPP.dll' `
            -replace '^coreclr_path\s*=.*$', 'coreclr_path = dotnet\coreclr.dll' `
            -replace '^corlib_dir\s*=.*$', 'corlib_dir = dotnet'
Set-Content -Path (Join-Path $payload 'doorstop_config.ini') -Value $ini -Encoding ASCII
# BepInEx's settings, without the console window players do not need
$cfg = (Get-Content (Join-Path $Profile 'BepInEx\config\BepInEx.cfg') -Raw)
$cfg = [regex]::Replace($cfg, '(\[Logging\.Console\][\s\S]*?\r?\nEnabled = )true', '${1}false')
New-Item -ItemType Directory -Force -Path (Join-Path $payload 'BepInEx\config') | Out-Null
Set-Content -Path (Join-Path $payload 'BepInEx\config\BepInEx.cfg') -Value $cfg -NoNewline -Encoding UTF8

$release = Join-Path $Repo 'tools\release.py'
& python $release stage $stage $Version
if ($LASTEXITCODE) { throw 'Staging failed' }

Add-Type -AssemblyName System.IO.Compression.FileSystem
[IO.Compression.ZipFile]::CreateFromDirectory($stage, $zip, [IO.Compression.CompressionLevel]::Optimal, $true)
& python $release verify $zip
if ($LASTEXITCODE) { throw 'Package verification failed' }

$files = @(Get-ChildItem -Path $payload -Recurse -File)
$size = ($files | Measure-Object Length -Sum).Sum
Write-Output ("Packaged {0}: {1} files, {2:N0} MB unpacked, zip {3:N0} MB" -f $name, $files.Count, ($size / 1MB), ((Get-Item $zip).Length / 1MB))
Write-Output "  folder: $stage"
Write-Output "  zip:    $zip"
