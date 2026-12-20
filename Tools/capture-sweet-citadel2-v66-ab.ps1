# Sweet Citadel 2 V6.6 lighting A/B (16/12/2026), copy of capture-sweet-citadel2-atmosphere-ab.ps1 with the V6.4 spots: stills at 4 spots on two builds, a motion strip (8 frames, 0.4 s apart)
# of the atmosphere on the new build, and an FPS check (--fps-log, 20 s, same spot) on both builds.
# Usage: .\Tools\capture-sweet-citadel2-atmosphere-ab.ps1 -Before D:\zbuilds\sweet-citadel2-v62\Zenonia.exe -After D:\zbuilds\sweet-citadel2-v63\Zenonia.exe
param([Parameter(Mandatory = $true)][string]$Before, [Parameter(Mandatory = $true)][string]$After, [string]$Out = 'D:\zenoniaClone\plans\reports\sweet-citadel2-v66')
$ErrorActionPreference = 'Stop'
$spots = @(@('castle-front', '48,19'), @('reward-garden', '82,18'), @('lamp-area', '60,33'), @('knight-f5a', '70,70'), @('lamp-south', '58,83'))
function Run($exe, $dir, $name, $tile, $extra, $wait = 90) {
  New-Item -Path $dir -ItemType Directory -Force | Out-Null
  $a = "--map sweetCitadel2 --god --class Warrior --tp $tile -logFile $dir\$name.log -screen-fullscreen 0 -screen-width 1600 -screen-height 900 $extra"
  $p = Start-Process -FilePath $exe -WorkingDirectory (Split-Path $exe -Parent) -ArgumentList $a -WindowStyle Hidden -PassThru
  if (-not $p.WaitForExit($wait * 1000)) { $p.Kill(); Write-Host "timeout $name" }
}
foreach ($s in $spots) {
  foreach ($b in @(@('before', $Before), @('after', $After))) { Run $b[1] "$Out\$($b[0])" $s[0] $s[1] "--offscreen-capture --shots 4 --shot-path $Out\$($b[0])\$($s[0])" }
  python -c "
from PIL import Image, ImageDraw
a=Image.open(r'$Out\before\$($s[0])_1.png').convert('RGB'); b=Image.open(r'$Out\after\$($s[0])_1.png').convert('RGB')
W=Image.new('RGB',(1600,930),(20,20,28)); d=ImageDraw.Draw(W)
W.paste(a.resize((796,448)),(0,30)); W.paste(b.resize((796,448)),(804,30))
w,h=a.size; box=(w//2-400,h//2-225,w//2+400,h//2+225)
W.paste(a.crop(box).resize((796,448)),(0,482)); W.paste(b.crop(box).resize((796,448)),(804,482))
d.text((8,8),'truoc (v65)  $($s[0])',fill=(255,255,255)); d.text((812,8),'sau (v66: tia diu hon, hat ro hon, nhan vat phan ung vua phai)  $($s[0])',fill=(255,255,255))
W.save(r'$Out\ab-$($s[0]).jpg',quality=88)"
}
# motion strip: 8 frames of the knight field on the new build
Run $After "$Out\motion" 'strip' '66,64' '--offscreen-capture --shots 3,3.4,3.8,4.2,4.6,5,5.4,5.8 --shot-path D:\zenoniaClone\plans\reports\sweet-citadel2-v66\motion\strip'
python -c "
from PIL import Image
fr=[Image.open(r'$Out\motion\strip_%d.png'%i).convert('RGB').resize((400,225)) for i in range(1,9)]
W=Image.new('RGB',(1600,450)); [W.paste(f,((i%4)*400,(i//4)*225)) for i,f in enumerate(fr)]; W.save(r'$Out\motion-strip.jpg',quality=88)"
# FPS: 20 s at the knight field, visible window (vsync off via --fps-log)
foreach ($b in @(@('before', $Before), @('after', $After))) {
  Run $b[1] "$Out\fps" $b[0] '70,70' '--fps-log --run-seconds 22' 60
  Select-String -Path "$Out\fps\$($b[0]).log" -Pattern 'FPS ' | Select-Object -Last 2 | ForEach-Object { "$($b[0]): $($_.Line)" }
}
# sun / shade hero pair (garden accent vs shade) and a run strip from the sun spot walking east into shade (--bot walk)
foreach ($c in @(@('sun','84,16',''),@('shade','80,21',''),@('run','84,16','--bot walk'))) {
  $sh = if ($c[0] -eq 'run') { '2,2.4,2.8,3.2,3.6,4,4.4,4.8' } else { '4' }
  Run $After "$Out\unit" $c[0] $c[1] "--offscreen-capture --shots $sh --shot-path $Out\unit\$($c[0]) $($c[2])"
}
