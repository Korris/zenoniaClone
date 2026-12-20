# Sweet Citadel 2 V6 ground restyle, in-game shots per region (16/12/2026). Lion hero (default), 1600x900, + an A/B sheet against -Before.
# Usage: .\Tools\capture-sweet-citadel2-v6-regions.ps1 -Exe D:\zbuilds\sweet-citadel2-v56\Zenonia.exe -Region 1 [-Before C:\zbuilds\sweet-citadel2-v53b\Zenonia.exe]
param([Parameter(Mandatory = $true)][string]$Exe, [Parameter(Mandatory = $true)][int]$Region, [string]$Before = 'C:\zbuilds\sweet-citadel2-v53b\Zenonia.exe',
      [string]$Out = 'D:\zenoniaClone\plans\reports\sweet-citadel2-v6-ground')
$ErrorActionPreference = 'Stop'
$spots = @{
  1 = @(@('boss-plaza', '47,30'), @('castle-front', '48,19'), @('reward-garden', '82,18'), @('east-road', '70,32'))
  2 = @(@('knight-f5a', '70,70'), @('knight-f5b', '50,70'), @('south-road', '60,86'))
  3 = @(@('macaron-f4a', '25,72'), @('macaron-f4b', '8,82'), @('west-entry', '4,65'))
  4 = @(@('golem-f6a', '14,33'), @('golem-f6b', '13,14'), @('north-west', '24,6'))
  5 = @(@('south-clearing', '60,90'), @('east-pad', '92,36'), @('behind-grove', '76,43'), @('mid-meadow', '45,48'))
}
function Shot($exe, $dir, $name, $tile) {
  New-Item -Path $dir -ItemType Directory -Force | Out-Null
  $a = "--map sweetCitadel2 --god --class Warrior --offscreen-capture --tp $tile --shots 4 --shot-path $dir\$name -logFile $dir\$name.log -screen-fullscreen 0 -screen-width 1600 -screen-height 900"
  $p = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe -Parent) -ArgumentList $a -WindowStyle Hidden -PassThru
  if (-not $p.WaitForExit(90000)) { $p.Kill(); Write-Host "timeout $name" }
}
foreach ($s in $spots[$Region]) {
  if (-not (Test-Path "$Out\v51\$($s[0])_1.png")) { Shot $Before "$Out\v51" $s[0] $s[1] }
  Shot $Exe "$Out\v6" $s[0] $s[1]
  python -c "
from PIL import Image, ImageDraw
a=Image.open(r'$Out\v51\$($s[0])_1.png').convert('RGB'); b=Image.open(r'$Out\v6\$($s[0])_1.png').convert('RGB')
W=Image.new('RGB',(1600,480),(20,20,28)); d=ImageDraw.Draw(W)
W.paste(a.resize((796,448)),(0,30)); W.paste(b.resize((796,448)),(804,30))
d.text((8,8),'V5.1 (truoc)  $($s[0])',fill=(255,255,255)); d.text((812,8),'V6 nen moi  $($s[0])',fill=(255,255,255))
W.save(r'$Out\ab-r$Region-$($s[0]).jpg',quality=88)"
}
