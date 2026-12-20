# Captures of the painted Cleric rites (Divine Ascension = skill 7, Purification = 6, Sanctuary reference = 4).
# Usage: powershell -File capture-cleric-rites.ps1 <out-sub-folder> [asc|pur|san|all]
param([string]$Sub = "r1", [string]$Which = "all", [string]$Zoom = "60")
$exe = "D:\zbuilds\zenonia\Zenonia.exe"
$dir = Join-Path $PSScriptRoot $Sub
New-Item -ItemType Directory -Force $dir | Out-Null
function Run($name, $extra) {
  $argList = @("--class", "cleric", "--level", "50", "--god", "--zoom", $Zoom, "--skill-at", "3", "--shot-path", (Join-Path $dir $name)) + $extra
  $p = Start-Process -FilePath $exe -ArgumentList $argList -PassThru
  if (-not $p.WaitForExit(60000)) { $p.Kill() }
}
if ($Which -in "asc", "all") { Run "asc" @("--skill-index", "7", "--dead-allies", "2", "--shots", "3.25,3.6,3.85,3.95,4.15,4.5,4.9,5.3,5.7") }
if ($Which -in "pur", "all") { Run "pur" @("--skill-index", "6", "--afflict", "--shots", "3.1,3.22,3.3,3.38,3.5,3.7,3.95,4.4,5.5") }
if ($Which -in "san", "all") { Run "san" @("--skill-index", "4", "--shots", "3.5,4.2,5.0,6.0") }
