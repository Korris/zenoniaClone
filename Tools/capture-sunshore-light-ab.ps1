# Sunshore Beach world-light trial A/B (16/12/2026): same build, old beach light (--old-beach-light) vs the new world-light rig, at several beach spots.
# Usage: .\Tools\capture-sunshore-light-ab.ps1 -Exe D:\zbuilds\sunshore-light\Zenonia.exe
param([Parameter(Mandatory = $true)][string]$Exe, [string]$Out = 'D:\zenoniaClone\plans\reports\sunshore-light')
$spots = @(@('shore-west', '14,40'), @('shore-south', '14,60'), @('palm-front', '49,12'), @('hermit-field', '46,40'), @('puffle-cove', '28,20'), @('start', '20,9'))
function Run($dir, $name, $tile, $extra) {
  New-Item -Path $dir -ItemType Directory -Force | Out-Null
  $a = "--map sunshoreBeach1 --god --class Warrior --tp $tile -logFile $dir\$name.log -screen-fullscreen 0 -screen-width 1600 -screen-height 900 --offscreen-capture --shots 5 --shot-path $dir\$name $extra"
  $p = Start-Process -FilePath $Exe -WorkingDirectory (Split-Path $Exe -Parent) -ArgumentList $a -WindowStyle Hidden -PassThru
  if (-not $p.WaitForExit(90000)) { $p.Kill() }
}
foreach ($s in $spots) {
  Run "$Out\before" $s[0] $s[1] '--old-beach-light'
  Run "$Out\after" $s[0] $s[1] ''
  python -c "
from PIL import Image, ImageDraw
a=Image.open(r'$Out\before\$($s[0])_1.png').convert('RGB'); b=Image.open(r'$Out\after\$($s[0])_1.png').convert('RGB')
W=Image.new('RGB',(1600,480),(20,20,28)); d=ImageDraw.Draw(W)
W.paste(a.resize((796,448)),(0,30)); W.paste(b.resize((796,448)),(804,30))
d.text((8,8),'anh sang bai bien cu  $($s[0])',fill=(255,255,255)); d.text((812,8),'he anh sang moi (thu)  $($s[0])',fill=(255,255,255))
W.save(r'$Out\ab-$($s[0]).jpg',quality=88)"
  $f = (Select-String -Path "$Out\after\$($s[0]).log" -Pattern 'unit light' | Select-Object -Last 1).Line -replace '.*factor',''
  "$($s[0]): $f"
}
foreach ($b in @(@('before','--old-beach-light'), @('after',''))) {
  $p = Start-Process -FilePath $Exe -WorkingDirectory (Split-Path $Exe -Parent) -ArgumentList "--map sunshoreBeach1 --god --class Warrior --tp 46,40 -logFile $Out\fps-$($b[0]).log -screen-fullscreen 0 -screen-width 1600 -screen-height 900 --fps-log --run-seconds 22 $($b[1])" -WindowStyle Hidden -PassThru
  $p.WaitForExit(60000) | Out-Null
  (Select-String -Path "$Out\fps-$($b[0]).log" -Pattern 'FPS ' | Select-Object -Last 1).Line
}
