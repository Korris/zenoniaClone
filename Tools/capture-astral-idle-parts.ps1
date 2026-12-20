# Astral Kin Warrior idle-down review capture (16/12/2026): one run per part with the part forced (--astral-idle-special: -1 = main loop only,
# 0 = "Kiếm nặng quá!", 1 = "Hắt xì"), fixed 60 Hz, a frame every $Every game frames, lion by default; then
# Tools/astral-kin-idle-contact-sheet.py builds the numbered 2x strips + GIF.
param([string]$Exe = 'D:\zbuilds\idle-lion\Zenonia.exe', [string]$Out = 'D:\zenoniaClone\plans\reports\warrior-lion-v20\idle-review',
      [string]$Race = 'lion', [int]$Seconds = 6, [int]$Every = 2)
$ErrorActionPreference = 'Stop'
$dir = Split-Path $Exe -Parent
foreach ($part in @(@('main', '-1'), @('heavy', '0'), @('sneeze', '1'))) {
  $o = Join-Path $Out "$Race-$($part[0])"
  New-Item -ItemType Directory -Force -Path $o | Out-Null
  Get-ChildItem $o -Filter *.png -ErrorAction SilentlyContinue | Remove-Item -Force
  $flags = "--map sweetCitadel2 --astral-hero warrior-$Race --class Warrior --god --tp 48,19 --face8 down --astral-idle-special $($part[1]) --record-frames $Seconds --record-every $Every --zoom 75 --offscreen-capture --shot-path $o -logFile $o\player.log -screen-fullscreen 0 -screen-width 960 -screen-height 540"
  $p = Start-Process -FilePath $Exe -WorkingDirectory $dir -ArgumentList $flags -WindowStyle Hidden -Wait -PassThru
  "$($part[0]) exit $($p.ExitCode) frames $((Get-ChildItem $o -Filter *.png).Count)"
}
