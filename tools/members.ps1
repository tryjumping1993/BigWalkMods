# Lists a game type's properties and methods from the BepInEx interop assembly (how the game's own code is shaped, without
# running the game): run with PowerShell 7, which can load the interop's .NET 6 assemblies.
#   Z:\pb\pwsh\pwsh.exe -NoProfile -File tools\members.ps1 TrackedPeckState "LobbyNetworking.TicketOffice"
# (a nested type is "Outer+Inner"; the game's types are mostly in no namespace)
param([string[]]$Types)
$root = Split-Path -Parent $PSScriptRoot
$dirs = @((Join-Path $root 'profile\BepInEx\interop'), (Join-Path $root 'profile\BepInEx\core'))
[AppDomain]::CurrentDomain.add_AssemblyResolve({ param($s, $e)
  $n = (New-Object Reflection.AssemblyName($e.Name)).Name
  foreach ($d in $dirs) { $p = Join-Path $d ($n + '.dll'); if (Test-Path $p) { return [Reflection.Assembly]::LoadFrom($p) } }
  return $null })
$asm = [Reflection.Assembly]::LoadFrom((Join-Path $dirs[0] 'Assembly-CSharp.dll'))
$f = [Reflection.BindingFlags]'Public,NonPublic,Instance,Static,DeclaredOnly'
foreach ($tn in $Types) {
  $t = $asm.GetType($tn)
  if (-not $t) { "no type $tn"; continue }
  "== $tn : $($t.BaseType.FullName)"
  foreach ($p in $t.GetProperties($f)) { if ($p.Name -notmatch 'NativeFieldInfoPtr|NativeMethodInfoPtr') { "  P $($p.PropertyType.Name) $($p.Name)" } }
  foreach ($m in $t.GetMethods($f)) { if (-not $m.IsSpecialName -and $m.Name -notmatch '_Injected$') { "  M $($m.Name)(" + (($m.GetParameters() | % { $_.ParameterType.Name + ' ' + $_.Name }) -join ', ') + ")" } }
}
