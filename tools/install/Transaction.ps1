# Windows PowerShell 5.1. Copy-on-write rollback log kept beside the game.
function Get-BcwPath([string]$Root, [string]$Relative) {
    $rel = $Relative.Replace('/', '\')
    if ($rel -notmatch '^(winhttp\.dll|\.doorstop_version|doorstop_config\.ini|dotnet\\[^\\]+|BepInEx\\(core\\[^\\]+|config\\BepInEx\.cfg|plugins\\(BigChristmasWalk|BigPuzzleSDK|markviews-BigPuzzleSDK|WinterWalk)\\.+|BigChristmasWalk\.installed\.txt|BigChristmasWalk\.backup\\.+))$' -or
        $rel -match '[:*?"<>|]|(^|\\)\.{1,2}($|\\)|[. ](\\|$)') { throw "Unexpected mod path $rel" }
    $path = [IO.Path]::GetFullPath([IO.Path]::Combine($Root, $rel))
    if (-not $path.StartsWith($Root.TrimEnd('\') + '\',[StringComparison]::OrdinalIgnoreCase)) { throw "Outside installation: $rel" }
    $part = $Root
    foreach ($piece in $rel.Split('\')) {
        $part = [IO.Path]::Combine($part, $piece)
        if ([IO.File]::Exists($part) -or [IO.Directory]::Exists($part)) {
            if ([IO.File]::GetAttributes($part) -band [IO.FileAttributes]::ReparsePoint) { throw "Linked folder or file: $part" }
        }
    }
    return $path
}

function Copy-BcwFile($Source, $Destination) {
    [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($Destination)) | Out-Null
    [IO.File]::Copy($Source, $Destination, $true)
}

function Get-BcwHash($Path) { (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash }

function Repair-BcwTransaction($Root) {
    $work = Join-Path $Root '.BigChristmasWalk.transaction'
    if (-not (Test-Path -LiteralPath $work)) { return }
    if (((Get-Item -Force -LiteralPath $work).Attributes -band [IO.FileAttributes]::ReparsePoint) -or
        -not (Test-Path -LiteralPath (Join-Path $work 'owner.bcw'))) { throw "Unrecognized transaction folder: $work" }
    $journal = Join-Path $work 'pending.json'
    if (Test-Path -LiteralPath $journal) {
        Say 'Restoring interrupted installation...' Yellow
        foreach ($entry in (Get-Content -Raw -LiteralPath $journal | ConvertFrom-Json)) {
            $target = Get-BcwPath $Root $entry.name
            if ($entry.existed) {
                Copy-BcwFile (Get-BcwPath (Join-Path $work 'old') $entry.name) $target
            } elseif ([IO.File]::Exists($target)) { [IO.File]::Delete($target) }
        }
        [IO.File]::Delete($journal)
    }
    # Only our own scratch directory, directly under the verified game folder.
    if ((Resolve-Path -LiteralPath $work).Path -ne [IO.Path]::Combine($Root,'.BigChristmasWalk.transaction')) { throw 'Invalid recovery path' }
    Remove-Item -LiteralPath $work -Recurse -Force
}

function Invoke-BcwTransaction($Root, [hashtable]$Changes) {
    $work = Join-Path $Root '.BigChristmasWalk.transaction'
    New-Item -ItemType Directory -Path $work -ErrorAction Stop | Out-Null
    [IO.File]::WriteAllText((Join-Path $work 'owner.bcw'), '1')
    $journal = Join-Path $work 'pending.json'
    $entries = @()
    try {
        foreach ($name in $Changes.Keys) {
            $dst = Get-BcwPath $Root $name
            $exists = [IO.File]::Exists($dst)
            if ($exists) { Copy-BcwFile $dst (Get-BcwPath (Join-Path $work 'old') $name) }
            if ($Changes[$name]) {
                $staged = Get-BcwPath (Join-Path $work 'new') $name
                Copy-BcwFile $Changes[$name] $staged
                if ((Get-BcwHash $staged) -ne (Get-BcwHash $Changes[$name])) { throw "Staging failed for $name" }
            }
            $entries += @{name=$name; existed=$exists}
        }
        # Before this rename no live file has changed. Until the journal is retired
        # the next install or uninstall can always return to the previous version.
        [IO.File]::WriteAllText("$journal.tmp", (ConvertTo-Json -InputObject $entries -Compress))
        [IO.File]::Move("$journal.tmp", $journal)
        foreach ($name in $Changes.Keys) {
            $dst = Get-BcwPath $Root $name
            if ($Changes[$name]) {
                $staged = Get-BcwPath (Join-Path $work 'new') $name
                Copy-BcwFile $staged $dst
                if ((Get-BcwHash $dst) -ne (Get-BcwHash $staged)) { throw "Verification failed for $name" }
            } elseif ([IO.File]::Exists($dst)) { [IO.File]::Delete($dst) }
        }
        [IO.File]::Delete($journal)
    } finally { Repair-BcwTransaction $Root }
}

function Install-BcwPayload($Root, $Payload, $Version, $Previous) {
    $meta = Get-Content -LiteralPath (Join-Path $Here 'manifest.json') -Raw | ConvertFrom-Json
    if ($meta.schema -ne 1 -or $meta.version -ne $Version) { throw 'Unexpected release manifest or version' }
    $expected = @($meta.files.PSObject.Properties | Where-Object { $_.Name.StartsWith('payload/') })
    $files = @(Get-ChildItem -LiteralPath $Payload -File -Force -Recurse)
    if (-not $expected.Count -or $files.Count -ne $expected.Count) { throw 'Incomplete or modified payload' }
    $total = ($files | Measure-Object -Property Length -Sum).Sum
    $drive = New-Object IO.DriveInfo ([IO.Path]::GetPathRoot($Root))
    if ($drive.AvailableFreeSpace -lt (3*$total + 128MB)) { throw 'Insufficient space for an update and rollback copy' }
    $changes = @{}
    $installed = @{}
    foreach ($entry in $expected) {
        $rel = $entry.Name.Substring(8).Replace('/', '\')
        if ($rel -like 'BepInEx\BigChristmasWalk.*') { throw 'Reserved installer path' }
        $src = Get-BcwPath $Payload $rel
        $dest = Get-BcwPath $Root $rel
        if ((Get-BcwHash $src) -ne $entry.Value) { throw "Corrupt file $rel. Extract a fresh download." }
        # Leave existing settings with their owner, including on upgrade from older releases.
        if ($rel -eq 'BepInEx\config\BepInEx.cfg' -and [IO.File]::Exists($dest)) { continue }
        if ([IO.File]::Exists($dest) -and $Previous -notcontains $rel) {
            $keep = "$BackupName\$rel"
            if (-not [IO.File]::Exists((Get-BcwPath $Root $keep))) { $changes[$keep] = $dest }
        }
        $changes[$rel] = $src
        $installed[$rel] = $true
    }
    foreach ($rel in $Previous) {
        if ($installed.ContainsKey($rel) -or $rel -eq 'BepInEx\config\BepInEx.cfg') { continue }
        $saved = Get-BcwPath $Root "$BackupName\$rel"
        if ([IO.File]::Exists($saved)) {
            $changes[$rel] = $saved
            $changes["$BackupName\$rel"] = $null
        } else { $changes[$rel] = $null }
    }
    $list = Join-Path $Root ('.bcw-' + [guid]::NewGuid().ToString('N'))
    try {
        $lines = @("# version $Version", "# installed $(Get-Date -Format 'yyyy-MM-dd HH:mm')") + @($installed.Keys | Sort-Object)
        Set-Content -LiteralPath $list -Value $lines -Encoding UTF8
        $changes[$ManifestName] = $list
        Invoke-BcwTransaction $Root $changes
    } finally { if ([IO.File]::Exists($list)) { [IO.File]::Delete($list) } }
}
