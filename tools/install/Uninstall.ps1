# Removes owned payload files and restores originals. Keep player settings and caches.
param([string]$GameDir = '', [switch]$Yes)

$ErrorActionPreference = 'Stop'
$Here = Split-Path -Parent $MyInvocation.MyCommand.Path
. (Join-Path $Here 'Install-Common.ps1')

Write-Host ''
Write-Host '=== Big Christmas Walk: uninstall ==='
$GameDir = Resolve-Game $GameDir
. (Join-Path $Here 'Transaction.ps1')
if (-not $GameDir) { throw 'Missing game directory' }
$lock = [IO.File]::Open((Join-Path $GameDir 'Big Walk.exe'), 'Open', 'Read', 'None')
try {
Repair-BcwTransaction $GameDir

$manifestPath = Join-Path $GameDir $ManifestName
if (-not (Test-Path $manifestPath)) { Quit 1 "Big Christmas Walk is not installed in $GameDir (no $ManifestName)." }
$files = Get-Content $manifestPath | Where-Object { $_ -and -not $_.StartsWith('#') }
$changes = @{}
foreach ($rel in $files) {
    if ($rel -eq 'BepInEx\config\BepInEx.cfg') { continue }
    $saved = Get-BcwPath $GameDir "$BackupName\$rel"
    if ([IO.File]::Exists($saved)) {
        $changes[$rel] = $saved
        $changes["$BackupName\$rel"] = $null
    } else { $changes[$rel] = $null }
}
$changes[$ManifestName] = $null
Invoke-BcwTransaction $GameDir $changes
# The mod's own folders, once empty (the plugin folders, the backup, .NET's): only these, deepest first, and only if
# nothing is left in them (settings and the loader's caches stay where they are)
foreach ($dir in @('BepInEx\plugins\BigChristmasWalk', 'BepInEx\plugins\WinterWalk', 'BepInEx\plugins\markviews-BigPuzzleSDK',
                   'BepInEx\BigChristmasWalk.backup', 'dotnet', 'BepInEx\core')) {
    $path = Join-Path $GameDir $dir
    if (-not (Test-Path -LiteralPath $path -PathType Container)) { continue }
    if ((Get-Item -Force -LiteralPath $path).Attributes -band [IO.FileAttributes]::ReparsePoint) { continue }
    Get-ChildItem -LiteralPath $path -Recurse -Directory -Force | Sort-Object { $_.FullName.Length } -Descending |
        Where-Object { -not ($_.Attributes -band [IO.FileAttributes]::ReparsePoint) -and -not (Get-ChildItem -LiteralPath $_.FullName -Force) } |
        ForEach-Object { Remove-Item -LiteralPath $_.FullName -Force }
    if (-not (Get-ChildItem -LiteralPath $path -Force)) { Remove-Item -LiteralPath $path -Force }
}
} catch { Quit 1 $_.Exception.Message } finally { $lock.Dispose() }
Quit 0 'Big Christmas Walk removed. Saved games, configuration and loader caches were retained.'
