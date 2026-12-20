# Sweet Citadel 2 V5.0 (96 x 96) in-game shots (16/12/2026): west entry, boss plaza, castle + stairs, the six fields, the east pad, walking behind tree
# masses, collision overlay, zoomed-out vistas.
# Usage: .\Tools\capture-sweet-citadel2.ps1 [-Exe E:\zbuilds\sweet-citadel2\Zenonia.exe] [-Out plans\reports\sweet-citadel2-v5] [-Only name1,name2]
param([string]$Exe = 'C:\zbuilds\sweet-citadel2-v52\Zenonia.exe', [string]$Out = 'D:\zenoniaClone\plans\reports\sweet-citadel2-v52', [string[]]$Only = @())
$ErrorActionPreference = 'Stop'
New-Item -Path $Out -ItemType Directory -Force | Out-Null
$dir = Split-Path $Exe -Parent
$base = '--map sweetCitadel2 --astral-hero warrior-lion --god --class Warrior --offscreen-capture'
function Save-Shot($name, $tile, $times, $extra) {
  if ($Only.Count -gt 0 -and -not ($Only -contains $name)) { return }
  $proc = Start-Process -FilePath $Exe -WorkingDirectory $dir -ArgumentList "$base --tp $tile --shots $times --shot-path $Out\$name -logFile $Out\$name.log -screen-fullscreen 0 -screen-width 1600 -screen-height 900 $extra" -WindowStyle Hidden -Wait -PassThru
  if ($proc.ExitCode -ne 0) { throw "$name failed" }
  Select-String -Path "$Out\$name.log" -Pattern 'Exception|Missing prop art|missing map data' | ForEach-Object { $_.Line } | Select-Object -First 5
}
Save-Shot west-entry '4,65' '4' ''
Save-Shot boss-plaza '47,30' '4' ''
Save-Shot castle-front '48,19' '4' ''
Save-Shot castle-stairs-top '48,14' '4' ''
Save-Shot field-f6b-golem '13,14' '4' ''
Save-Shot field-f6a-golem '14,33' '4' ''
Save-Shot field-f4a-macaron '25,72' '4' ''
Save-Shot field-f4b-macaron '8,82' '4' ''
Save-Shot field-f5b-knight '50,70' '4' ''
Save-Shot field-f5a-knight '70,70' '4' ''
Save-Shot east-pad '92,36' '4' ''
Save-Shot reward-garden '82,18' '4' ''
Save-Shot behind-hedge '40,45' '4' ''
Save-Shot behind-grove '76,43' '4' ''
Save-Shot south-clearing '60,90' '4' ''
Save-Shot solids-west '4,65' '4' '--solids'
Save-Shot solids-castle '48,18' '4' '--solids --zoom 170'
Save-Shot solids-east '86,40' '4' '--solids --zoom 170'
Save-Shot vista-north '48,24' '4' '--zoom 300'
Save-Shot vista-south '48,72' '4' '--zoom 300'
