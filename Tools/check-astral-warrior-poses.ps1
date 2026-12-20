# Record from the player camera, with each idle direction in its own process.
$ErrorActionPreference = 'Stop'
$folder = 'E:\zbuilds\sunshore-vivid3'
$base = 'D:\zenoniaClone\Logs\astral-poses'
foreach ($direction in 'left', 'right', 'up', 'down', 'walk-left') {
    $out = Join-Path $base $direction
    New-Item -ItemType Directory -Force -Path $out | Out-Null
    $test = "--tp 53,45 --face8 $direction --record-frames 3 --record-every 6"
    if ($direction -eq 'walk-left') {
        $test = '--tp 54,43 --bot walk-left --astral-walk-log --record-frames 3 --record-every 1'
    }
    $flags = "--map sweetCitadel1 --astral-hero warrior-lion --class Warrior --god $test --zoom 75 --offscreen-capture --shot-path $out -logFile $out\player.log -screen-fullscreen 0 -screen-width 960 -screen-height 540"
    $game = Start-Process -FilePath (Join-Path $folder 'Zenonia.exe') -WorkingDirectory $folder -ArgumentList $flags -WindowStyle Hidden -Wait -PassThru
    if ($game.ExitCode -ne 0) { throw "$direction failed with $($game.ExitCode)" }
    $log = Get-Content "$out\player.log"
    if ($log -match 'Exception:|Invalid vertex|Invalid triangle|Failed to override') { throw "Check $out\player.log" }
    $frames = @($log -match 'recframe ').Count
    $poses = @($log -match 'Astral walk t=').Count
    "$direction frames=$frames poseChanges=$poses"
}
