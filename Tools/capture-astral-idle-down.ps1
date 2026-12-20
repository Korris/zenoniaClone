# Astral Kin Warrior layered idle-down (16/12/2026): record the standing hero facing down for each race at Sweet Citadel 2 and build a frame strip
# per race (every recorded frame, to check neck / layer seams / tail / sword while the idle moves).
# Usage: .\Tools\capture-astral-idle-down.ps1 [-Exe C:\zbuilds\sweet-citadel2-v53b\Zenonia.exe] [-Out plans\reports\warrior-lion-v20\ingame-idle-anim]
param([string]$Exe = 'C:\zbuilds\sweet-citadel2-v53b\Zenonia.exe', [string]$Out = 'D:\zenoniaClone\plans\reports\warrior-lion-v20\ingame-idle-anim',
      [int]$Seconds = 11, [int]$Every = 6)
$ErrorActionPreference = 'Stop'
$dir = Split-Path $Exe -Parent
foreach ($race in 'lion', 'rabbit', 'fox') {
  $o = Join-Path $Out $race
  New-Item -ItemType Directory -Force -Path $o | Out-Null
  $flags = "--map sweetCitadel2 --astral-hero warrior-$race --class Warrior --god --tp 48,19 --face8 down --record-frames $Seconds --record-every $Every --zoom 75 --offscreen-capture --shot-path $o -logFile $o\player.log -screen-fullscreen 0 -screen-width 960 -screen-height 540"
  $p = Start-Process -FilePath $Exe -WorkingDirectory $dir -ArgumentList $flags -WindowStyle Hidden -Wait -PassThru
  "$race exit $($p.ExitCode) frames $((Get-ChildItem $o -Filter *.png).Count)"
  Select-String -Path "$o\player.log" -Pattern 'Exception|astral idle' | Select-Object -First 3 | ForEach-Object { $_.Line }
}
