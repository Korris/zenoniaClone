param(
    [ValidateSet('Sharp','Harmony','Split','Anime')][string]$Preset = 'Sharp',
    [switch]$Wildlife
)
$ErrorActionPreference = 'Stop'
$folder = (Resolve-Path "$PSScriptRoot/../Build/lion-idle-v4").Path
$scene = '--tp 42,40 --zoom 95 --freeze-monsters'
if ($Wildlife) {
    $scene = '--tp 39,54 --zoom 116 --god'
    if (-not $PSBoundParameters.ContainsKey('Preset')) { $Preset = 'Harmony' }
}
$options = "--map sunshoreBeach1 --class Warrior --astral-hero warrior-fox --face8 down $scene --visual-preset $Preset -screen-fullscreen 0 -screen-width 1600 -screen-height 900"
Start-Process -FilePath "$folder/Zenonia.exe" -WorkingDirectory $folder -ArgumentList $options
