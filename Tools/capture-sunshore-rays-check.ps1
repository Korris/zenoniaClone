# Sunshore ray visibility check (16/12/2026): start + palm on beach 1 (normal and --atmo-debug x6), one beach 2 spot.
param([string]$Exe = 'D:\zbuilds\sunshore-light\Zenonia.exe', [string]$Out = 'D:\zenoniaClone\plans\reports\sunshore-light\rays-v3')
New-Item -Path $Out -ItemType Directory -Force | Out-Null
$runs = @(@('b1-start','sunshoreBeach1','20,9',''), @('b1-palm','sunshoreBeach1','49,12',''), @('b1-start-debug','sunshoreBeach1','20,9','--atmo-debug'), @('b1-field','sunshoreBeach1','46,40',''), @('b2-south','sunshoreBeach2','34,72',''), @('b1-start-old','sunshoreBeach1','20,9','--old-beach-light'))
foreach ($r in $runs) {
  $a = "--map $($r[1]) --god --class Warrior --tp $($r[2]) -logFile $Out\$($r[0]).log -screen-fullscreen 0 -screen-width 1600 -screen-height 900 --offscreen-capture --shots 5 --shot-path $Out\$($r[0]) $($r[3])"
  $p = Start-Process -FilePath $Exe -WorkingDirectory (Split-Path $Exe -Parent) -ArgumentList $a -WindowStyle Hidden -PassThru
  if (-not $p.WaitForExit(90000)) { $p.Kill() }
  (Select-String -Path "$Out\$($r[0]).log" -Pattern 'WorldLightRig' | Select-Object -Last 1).Line
}
