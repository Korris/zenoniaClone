# Capture an unobstructed walk across the middle bridge. Fixed simulation
# time tests pose cadence, independent of screenshot encoding and GPU speed.
$ErrorActionPreference = 'Stop'
$folder = 'E:\zbuilds\sunshore-vivid3'
$out = 'D:\zenoniaClone\Logs\astral-walk-60'
New-Item -ItemType Directory -Force -Path $out | Out-Null
$flags = "--map sweetCitadel1 --astral-hero warrior-lion --class Warrior --god --tp 30,43 --bot walk --astral-walk-log --offscreen-capture --record-frames 3 --record-every 1 --shot-path $out -logFile $out\walk.log -screen-fullscreen 0 -screen-width 960 -screen-height 540"
$game = Start-Process -FilePath (Join-Path $folder 'Zenonia.exe') -WorkingDirectory $folder -ArgumentList $flags -WindowStyle Hidden -Wait -PassThru
if ($game.ExitCode -ne 0) { throw "Player exited with $($game.ExitCode)" }
$ticks = @(Select-String -Path "$out\walk.log" -Pattern 'Astral walk .*pose=(\d+).*render=(\d+)' | ForEach-Object {
    $groups = $_.Matches[0].Groups
    [PSCustomObject]@{ Pose = [int]$groups[1].Value; Frame = [int]$groups[2].Value }
})
if ($ticks.Count -lt 44 -or $ticks.Count -gt 46) { throw "Unexpected pose count $($ticks.Count)" }
for ($i = 1; $i -lt $ticks.Count; $i++) {
    if ($ticks[$i].Pose -ne (($ticks[$i-1].Pose + 1) % 8)) { throw "Skipped pose $i" }
    $gap = $ticks[$i].Frame - $ticks[$i-1].Frame
    if ($gap -lt 3 -or $gap -gt 5) { throw "Unexpected interval of $gap frames" }
}
"$($ticks.Count) pose changes in 3 seconds"
