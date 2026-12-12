# Big Christmas Walk: installs the mod into Big Walk (Steam). Run Install.cmd (double-click) rather than this file.
#
# What it does:
#  1. finds Big Walk through Steam (or asks where it is), and stops if the game is running;
#  2. copies the mod (the BepInEx loader, its .NET runtime, the Big Puzzle SDK, the Winter Isle packs and the Winter Walk
#     plugin) from the "payload" folder beside this script into the game's folder;
#  3. remembers every file it put there (BepInEx\BigChristmasWalk.installed.txt), and keeps a copy of any file it
#     replaced (BepInEx\BigChristmasWalk.backup\), so Uninstall.cmd can put the game back exactly as it was;
#  4. installing a newer version over an older one updates it, and removes files the new version no longer has.
# After installing, start Big Walk from Steam as usual. The first start takes a few minutes (BepInEx prepares itself, and
# needs the internet once); later starts are quick.
param([string]$GameDir = '', [switch]$Yes, [switch]$Force)

$ErrorActionPreference = 'Stop'
$Here = Split-Path -Parent $MyInvocation.MyCommand.Path
. (Join-Path $Here 'Install-Common.ps1')
$Payload = Join-Path $Here 'payload'

Say ''
Say '=== Big Christmas Walk: install ==='
$versionFile = Join-Path $Here 'version.txt'
$version = if (Test-Path $versionFile) { (Get-Content $versionFile -TotalCount 1).Trim() } else { 'unknown' }
Say "Version $version"
if (-not (Test-Path $Payload)) { Quit 1 'The "payload" folder is missing. Unzip the whole download first, then run Install.cmd from inside it.' }

$GameDir = Resolve-Game $GameDir
. (Join-Path $Here 'Transaction.ps1')
if (-not $GameDir) { throw 'Missing game directory' }
$lock = [IO.File]::Open((Join-Path $GameDir 'Big Walk.exe'), 'Open', 'Read', 'None')
try {
Repair-BcwTransaction $GameDir
Say "Big Walk is in: $GameDir"

# The modder's own machine launches from a profile elsewhere (doorstop pointing outside the game folder): leave it alone
$ini = Join-Path $GameDir 'doorstop_config.ini'
if ((Test-Path $ini) -and -not $Force) {
    $target = (Select-String -Path $ini -Pattern '^\s*target_assembly\s*=\s*(.+)$' | Select-Object -First 1)
    if ($target -and [IO.Path]::IsPathRooted($target.Matches[0].Groups[1].Value.Trim())) {
        Quit 1 ("This game folder loads mods from another folder ($($target.Matches[0].Groups[1].Value.Trim())): it is a modding setup. " +
            'Nothing was changed. (Run with -Force to install over it anyway.)')
    }
}

# ---- another BepInEx there already? ----
$manifestPath = Join-Path $GameDir $ManifestName
$previous = @()
if (Test-Path $manifestPath) {
    $previous = @(Get-Content $manifestPath | Where-Object { $_ -and -not $_.StartsWith('#') })
    $old = (Get-Content $manifestPath -TotalCount 1) -replace '^# version ', ''
    Say "Updating the installed version ($old) to $version."
} elseif (Test-Path (Join-Path $GameDir 'BepInEx\core')) {
    Say ''
    Say 'This game folder already has BepInEx (another mod or mod manager put it there).' Yellow
    Say 'Installing replaces its loader files (they are backed up, and Uninstall.cmd puts them back).'
    if (-not (Ask 'Install anyway?')) { Quit 1 'Nothing was changed.' }
}

Install-BcwPayload $GameDir $Payload $version $previous
} catch { Quit 1 $_.Exception.Message } finally { $lock.Dispose() }

Quit 0 ("Installed Big Christmas Walk $version.`n`nStart Big Walk from Steam as usual. The first start takes a few minutes while BepInEx " +
    "prepares itself (it needs the internet that once).`nEveryone you play with needs this same version. To remove it, run Uninstall.cmd.")
