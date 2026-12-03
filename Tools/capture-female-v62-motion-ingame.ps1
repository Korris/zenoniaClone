<#
.SYNOPSIS
  Female V6.2 walk / attack in game (Wizard, Assassin, Cleric x 8 dirs), 02/12/2026 (Tools/female_v62_motion.py), from a test build whose
  dev-start.json has "classTestSkin": "trickster-baked".
  walk:   --bot walk8 DIR, 4 shots 0.07 s apart (different walk frames) at --zoom 22 -> <Out>\<cls>-walk-<dir>_<n>.png
          left / down-left / up-left start at tile 40,30 (walking left from the spawn runs into the village wall)
  attack: --record-attack8 (60 fps, the 8 dirs in turn, 40 frames after the press) -> <Out>\<cls>-attack\d<dir>_f<nn>.png
.EXAMPLE
  .\Tools\capture-female-v62-motion-ingame.ps1 -Exe D:\temp\v62-female-walk\Zenonia.exe -Out D:\temp\fv62\cap -Anim walk
#>
param(
  [Parameter(Mandatory = $true)][string]$Exe,
  [Parameter(Mandatory = $true)][string]$Out,
  [ValidateSet("walk", "attack")][string]$Anim = "walk",
  [string[]]$Classes = @("wizard", "assassin", "cleric")
)
New-Item -ItemType Directory -Force -Path $Out | Out-Null
$dirs = "down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"
foreach ($cls in $Classes) {
  if ($Anim -eq "attack") {
    $p = Join-Path $Out "$cls-attack"
    New-Item -ItemType Directory -Force -Path $p | Out-Null
    $proc = Start-Process -FilePath $Exe -PassThru -ArgumentList @("--class", $cls, "--record-attack8", "--shot-path", $p, "--zoom", "22",
      "-screen-width", "1280", "-screen-height", "720", "-screen-fullscreen", "0", "-logFile", (Join-Path $Out "$cls-attack.log"))
    if (-not $proc.WaitForExit(240000)) { Write-Host "$cls attack: timeout" }
    Write-Host "$cls attack: $((Get-ChildItem $p -Filter *.png).Count) frames"
    continue
  }
  foreach ($d in $dirs) {
    $name = Join-Path $Out "$cls-walk-$d"
    $args_ = @("--class", $cls, "--bot", "walk8", $d, "--god", "--shots", "3,3.07,3.14,3.21,3.28,3.35,3.42,3.49", "--shot-path", $name, "--zoom", "22",
      "-screen-width", "1280", "-screen-height", "720", "-screen-fullscreen", "0", "-logFile", "$name.log")
    if ($d -like "*left*") { $args_ += @("--tp", "40,30") }
    $proc = Start-Process -FilePath $Exe -PassThru -ArgumentList $args_
    if (-not $proc.WaitForExit(60000)) { Write-Host "$cls $d timeout" }
    if (-not (Test-Path "${name}_1.png")) { Write-Host "$cls $d MISSING" }
  }
}
