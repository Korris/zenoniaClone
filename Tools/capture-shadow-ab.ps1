# Unified shadow A/B shots (World Integration V1.1 step 3, 16/12/2026): lion hero + monsters on Sweet Citadel 2 and Sunshore Beach 1, 1600x900.
# Usage: .\Tools\capture-shadow-ab.ps1 -Exe C:\zbuilds\sweet-citadel2-v54\Zenonia.exe -Out plans\reports\shadow-unify-v54\after
param([Parameter(Mandatory = $true)][string]$Exe, [Parameter(Mandatory = $true)][string]$Out, [string[]]$Only = @())
$ErrorActionPreference = 'Stop'
New-Item -Path $Out -ItemType Directory -Force | Out-Null
$dir = Split-Path $Exe -Parent
function Save-Shot($name, $map, $tile, $extra) {
  if ($Only.Count -gt 0 -and -not ($Only -contains $name)) { return }
  $args = "--map $map --god --class Warrior --offscreen-capture --tp $tile --shots 4 --shot-path $Out\$name -logFile $Out\$name.log -screen-fullscreen 0 -screen-width 1600 -screen-height 900 $extra"
  $proc = Start-Process -FilePath $Exe -WorkingDirectory $dir -ArgumentList $args -WindowStyle Hidden -PassThru
  if (-not $proc.WaitForExit(90000)) { $proc.Kill(); Write-Host "timeout $name" }
  Select-String -Path "$Out\$name.log" -Pattern 'Exception' | ForEach-Object { $_.Line } | Select-Object -First 3
}
Save-Shot sc2-knight-field sweetCitadel2 '50,70' ''
Save-Shot sc2-castle-front sweetCitadel2 '48,19' ''
Save-Shot sc2-behind-grove sweetCitadel2 '76,43' ''
Save-Shot sc2-macaron-field sweetCitadel2 '25,72' ''
Save-Shot sun-hermit-field sunshoreBeach1 '46,40' ''
Save-Shot sun-puffle-cove sunshoreBeach1 '28,20' ''
# occlusion: hero just north of a foot (crown / castle top should cover the hero)
Save-Shot sc2-behind-tree sweetCitadel2 '76,49' ''
Save-Shot sc2-castle-stairs-top sweetCitadel2 '48,14' ''
Save-Shot sun-behind-palm sunshoreBeach1 '49,9' ''
# V6 ground style sample windows (S6-a knight field, S6-b boss plaza)
Save-Shot sc2-v6-knight-field sweetCitadel2 '70,68' ''
Save-Shot sc2-v6-boss-plaza sweetCitadel2 '40,27' ''
