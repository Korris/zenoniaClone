$ErrorActionPreference = 'Stop'
$folder = 'E:\zbuilds\sunshore-vivid3-headfix2'
if (Test-Path -LiteralPath 'E:\zbuilds\zu-unity.lock') {
    throw 'Unity is building the player.'
}
$game = Start-Process -FilePath (Join-Path $folder 'Zenonia.exe') -WorkingDirectory $folder -ArgumentList '--map sweetCitadel1 --astral-hero warrior-rabbit --god -screen-fullscreen 0 -screen-width 1600 -screen-height 900' -PassThru
$game.Id
