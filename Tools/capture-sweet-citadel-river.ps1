$ErrorActionPreference='Stop'
$exe='E:\zbuilds\sunshore-vivid3\Zenonia.exe'
$out='D:\zenoniaClone\plans\reports\sweet-citadel-river-v3'
New-Item -Path $out -ItemType Directory -Force | Out-Null
$base='--map sweetCitadel1 --astral-hero warrior-lion --god'
function Save-RiverRun($name,$tile,$times,$extra) {
 $proc=Start-Process -FilePath $exe -WorkingDirectory 'E:\zbuilds\sunshore-vivid3' -ArgumentList "$base --offscreen-capture --class Warrior --tp $tile --shots $times --shot-path $out\$name -logFile $out\$name.log -screen-fullscreen 0 -screen-width 1280 -screen-height 720 $extra" -WindowStyle Hidden -Wait -PassThru
 if ($proc.ExitCode -ne 0) {throw "$name failed"}
 Select-String -Path "$out\$name.log" -Pattern 'shot \d+ t=|Exception|SweetCitadel ambience' | ForEach-Object {$_.Line}
}
Save-RiverRun north '49,20' '0.8,2' '--bot walk --zoom 145'
Save-RiverRun middle '35,43' '0.8,2' '--bot walk --zoom 145'
Save-RiverRun south '18,66' '0.8,2' '--bot walk --zoom 145'
Save-RiverRun bend '48,48' '2,6,12' '--zoom 175'
Save-RiverRun vista '53,45' '5' '--zoom 380'
Save-RiverRun plaza '53,45' '5' ''
