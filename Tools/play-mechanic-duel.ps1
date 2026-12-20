param([string]$Player = 'D:\zbuilds\zenonia\Zenonia.exe')
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Player)) { throw "Missing game build at $Player" }
$folder = Split-Path -Parent $Player
Start-Process -FilePath $Player -WorkingDirectory $folder -WindowStyle Normal -PassThru -ArgumentList @(
    '--classic-hero', '--map', 'sunshoreBeach1', '--class', 'Warrior', '--level', '9',
    '--visual-preset', 'Sharp', '--bot', 'mechanic-duel', '--zoom', '94',
    '-screen-width', '1600', '-screen-height', '900', '-screen-fullscreen', '0',
    '-logFile', 'mechanic-duel.log'
)
