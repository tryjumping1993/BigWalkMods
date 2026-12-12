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
} catch { Quit 1 $_.Exception.Message } finally { $lock.Dispose() }
Quit 0 'Big Christmas Walk removed. Saved games, configuration and loader caches were retained.'
