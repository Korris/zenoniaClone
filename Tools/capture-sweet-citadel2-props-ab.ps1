# Sweet Citadel 2 V6 PROP restyle A/B (16/12/2026): same spots on two builds (before = ground-only V6 build, after = with restyled props).
# Usage: .\Tools\capture-sweet-citadel2-props-ab.ps1 -Before D:\zbuilds\sweet-citadel2-v60\Zenonia.exe -After D:\zbuilds\sweet-citadel2-v61\Zenonia.exe -Tag p1
param([Parameter(Mandatory = $true)][string]$Before, [Parameter(Mandatory = $true)][string]$After, [string]$Tag = 'p1',
      [string]$Out = 'D:\zenoniaClone\plans\reports\sweet-citadel2-v6-props')
$ErrorActionPreference = 'Stop'
$spots = @(@('boss-plaza', '47,30'), @('behind-grove', '76,43'), @('reward-garden', '82,18'), @('west-entry', '4,65'), @('knight-f5a', '70,70'))
function Shot($exe, $dir, $name, $tile) {
  New-Item -Path $dir -ItemType Directory -Force | Out-Null
  $a = "--map sweetCitadel2 --god --class Warrior --offscreen-capture --tp $tile --shots 4 --shot-path $dir\$name -logFile $dir\$name.log -screen-fullscreen 0 -screen-width 1600 -screen-height 900"
  $p = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe -Parent) -ArgumentList $a -WindowStyle Hidden -PassThru
  if (-not $p.WaitForExit(90000)) { $p.Kill(); Write-Host "timeout $name" }
}
foreach ($s in $spots) {
  if (-not (Test-Path "$Out\before\$($s[0])_1.png")) { Shot $Before "$Out\before" $s[0] $s[1] }
  Shot $After "$Out\$Tag" $s[0] $s[1]
  python -c "
from PIL import Image, ImageDraw
a=Image.open(r'$Out\before\$($s[0])_1.png').convert('RGB'); b=Image.open(r'$Out\$Tag\$($s[0])_1.png').convert('RGB')
W=Image.new('RGB',(1600,930),(20,20,28)); d=ImageDraw.Draw(W)
W.paste(a.resize((796,448)),(0,30)); W.paste(b.resize((796,448)),(804,30))
w,h=a.size; box=(w//2-400,h//2-225,w//2+400,h//2+225)
W.paste(a.crop(box).resize((796,448)),(0,482)); W.paste(b.crop(box).resize((796,448)),(804,482))
d.text((8,8),'prop cu  $($s[0])',fill=(255,255,255)); d.text((812,8),'prop V6 ($Tag)  $($s[0])',fill=(255,255,255))
W.save(r'$Out\ab-$Tag-$($s[0]).jpg',quality=88)"
}
