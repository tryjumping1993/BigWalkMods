$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path "$PSScriptRoot\..\..").Path
$base = Join-Path $repo ('logs\installer-' + [guid]::NewGuid().ToString('N'))
$game = Join-Path $base 'test game'
$payload = Join-Path $base 'payload'
New-Item -ItemType Directory -Path "$game\BepInEx\plugins","$payload\BepInEx\config" -Force | Out-Null
Copy-Item -Path "$repo\tools\install\*.ps1" -Destination $base
Set-Content "$game\Big Walk.exe" 'fixture'
Set-Content "$game\winhttp.dll" 'original'
Set-Content "$game\BepInEx\plugins\other.dll" 'another mod'
Set-Content "$payload\BepInEx\config\BepInEx.cfg" 'defaults'
function Set-FixtureVersion($n) {
    Set-Content "$base\version.txt" "$n"
    Set-Content "$payload\winhttp.dll" "version $n"
    $entries = @{}
    foreach ($f in Get-ChildItem $payload -File -Recurse) {
        $entries[$f.FullName.Substring($base.Length+1).Replace('\','/')] = (Get-FileHash -LiteralPath $f.FullName).Hash
    }
    @{schema=1;version="$n";files=$entries} | ConvertTo-Json | Set-Content "$base\manifest.json"
}
function Invoke-Fixture($name,$ok=$true) {
    $output = & powershell -NoProfile -File "$base\$name.ps1" -GameDir $game -Yes
    if (($LASTEXITCODE -eq 0) -ne $ok) { throw "$name unexpected result $LASTEXITCODE $output" }
}
function Assert-File($name,$expected) {
    if ((Get-Content -LiteralPath "$game\$name" -Raw).Trim() -ne $expected) { throw "$name should be $expected" }
}
Set-FixtureVersion 1
Invoke-Fixture Install
Assert-File winhttp.dll 'version 1'
Set-Content "$game\BepInEx\config\BepInEx.cfg" 'custom'
Set-FixtureVersion 2
Invoke-Fixture Install
Assert-File winhttp.dll 'version 2'
Assert-File BepInEx\config\BepInEx.cfg 'custom'
Set-Content "$payload\winhttp.dll" 'corrupted'
Invoke-Fixture Install $false
Assert-File winhttp.dll 'version 2'
$tx = Join-Path $game '.BigChristmasWalk.transaction'
New-Item -ItemType Directory -Path "$tx\old" -Force | Out-Null
Set-Content "$tx\owner.bcw" 1
Copy-Item "$game\winhttp.dll" "$tx\old"
Set-Content "$tx\pending.json" '[{"name":"winhttp.dll","existed":true}]'
Set-Content "$game\winhttp.dll" 'interrupted'
Invoke-Fixture Install $false
Assert-File winhttp.dll 'version 2'
Set-FixtureVersion 1
Invoke-Fixture Install
Assert-File winhttp.dll 'version 1'
Invoke-Fixture Uninstall
Assert-File winhttp.dll 'original'
Assert-File BepInEx\config\BepInEx.cfg 'custom'
Assert-File BepInEx\plugins\other.dll 'another mod'
if (Test-Path "$game\BepInEx\BigChristmasWalk.installed.txt") { throw 'Stale receipt' }
. "$base\Transaction.ps1"
$refused = $false
try { Get-BcwPath $game 'BepInEx\core\..\..\Big Walk.exe' } catch { $refused=$true }
if (-not $refused) { throw 'Traversal not rejected' }
Write-Output "Installer scenarios passed in $base"
