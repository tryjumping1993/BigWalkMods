# Makes winterwalk\WinterIsle.tickets: every network id the base game uses at any lobby size (see SdkSpeedups.cs,
# "the network ids the SDK passes over"). Starts the dev game three times, hosting the test save for 2, 3 and 4
# players (the SDK reads the game's ids once a start), and joins what each start wrote. Run it again after a game update.
# The game must be closed. About four minutes.
$ErrorActionPreference = 'Stop'
$Repo = Split-Path $PSScriptRoot -Parent
$bwm = Join-Path $PSScriptRoot 'bwm.ps1'
$plugin = Join-Path $Repo 'profile\BepInEx\plugins\WinterWalk'
$work = 'Z:\Temp\claude\BigWalkMods\tickets'
New-Item -ItemType Directory -Force -Path $work | Out-Null
$ask = Join-Path $plugin 'tickets-dump.txt'
$all = New-Object 'System.Collections.Generic.SortedSet[int]'
$game = ''
try {
    foreach ($players in 2, 3, 4) {
        $out = Join-Path $work "lobby$players.txt"
        Remove-Item $out -ErrorAction SilentlyContinue
        Set-Content -Path $ask -Value $out -Encoding ASCII
        & $bwm launch | Out-Null
        $deadline = (Get-Date).AddSeconds(120)
        while ((Get-Date) -lt $deadline) { try { $s = (Invoke-WebRequest -Uri 'http://127.0.0.1:17361/status' -UseBasicParsing -TimeoutSec 5).Content; if ($s) { break } } catch { Start-Sleep 2 } }
        (Invoke-WebRequest -Uri "http://127.0.0.1:17361/host?players=$players" -UseBasicParsing -TimeoutSec 240).Content | Select-Object -Last 1 | Out-Null
        $deadline = (Get-Date).AddSeconds(90)
        while (-not (Test-Path $out) -and (Get-Date) -lt $deadline) { Start-Sleep 2 }
        if (-not (Test-Path $out)) { throw "no dump for a lobby of $players" }
        Start-Sleep 3
        $lines = Get-Content $out
        $game = ($lines | Where-Object { $_ -like 'game *' } | Select-Object -First 1)
        $n = 0; foreach ($l in $lines) { if ($l -match '^\d+$') { [void]$all.Add([int]$l); $n++ } }
        Write-Output "lobby of ${players}: $n ids; $($all.Count) in all"
        & $bwm game quit | Out-Null
        $deadline = (Get-Date).AddSeconds(40)
        while ((Get-Process 'Big Walk' -ErrorAction SilentlyContinue) -and (Get-Date) -lt $deadline) { Start-Sleep 2 }
        Start-Sleep 4
    }
} finally { Remove-Item $ask -ErrorAction SilentlyContinue }
$file = Join-Path $Repo 'winterwalk\WinterIsle.tickets'
Set-Content -Path $file -Value (@($game) + @($all | ForEach-Object { "$_" })) -Encoding ASCII
Copy-Item $file (Join-Path $plugin 'WinterIsle.tickets') -Force
Write-Output "wrote $file ($($all.Count) ids, $game)"
