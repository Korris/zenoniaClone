<#
.SYNOPSIS
  End-to-end check of account mounts + Star Gem on localhost (plans/261206-1545-star-gem-premium-currency-mount-shop, phases 00-01): a real mongod (server-api's dev-mongo), the real server-api,
  a headless zone server and scripted clients (DebugCapture.NetMounts.cs). Grants gems with scripts/dev-grant-gems.mjs (no real payment yet), buys Galebeak with gold and Leon with Star Gem,
  and judges everything from what the API / Mongo hold: account mounts, wallet, gem_ledger rows, the hero's mount pick, a second hero of the account, and a relog.
.EXAMPLE
  .\Tools\net-mount-gems-test.ps1 -Exe C:\temp\builds\stargem-p1\Zenonia.exe -OutDir C:\temp\mount-gems-out
#>
param(
  [Parameter(Mandatory = $true)][string]$Exe,
  [string]$OutDir = "mount-gems-test-out",
  [int]$ZonePort = 7796, [int]$ApiPort = 3196, [int]$MongoPort = 27196
)
$ErrorActionPreference = "Stop"
$Exe = (Resolve-Path $Exe).Path
$repo = Split-Path $PSScriptRoot -Parent
$apiDir = Join-Path $repo "server-api"
New-Item -ItemType Directory -Force -Path $OutDir | Out-Null
$OutDir = (Resolve-Path $OutDir).Path
Remove-Item "$OutDir\*" -Force -Recurse -ErrorAction SilentlyContinue
function New-Secret { -join ((1..48) | ForEach-Object { '{0:x}' -f (Get-Random -Maximum 16) }) }
$serviceKey = New-Secret; $jwtSecret = New-Secret; $password = "pw-" + (New-Secret)
$api = "http://127.0.0.1:$ApiPort"; $mongoUri = "mongodb://127.0.0.1:$MongoPort/?replicaSet=rs0"; $dbName = "mount_e2e"
$suffix = Get-Random -Maximum 99999
$script:passed = 0; $script:failed = 0; $script:apiProc = $null; $script:zoneProc = $null; $script:mongoProc = $null; $script:clients = @()

function Ok([string]$what, [bool]$cond, [string]$detail = "") { if ($cond) { $script:passed++; Write-Host "PASS $what" } else { $script:failed++; Write-Host "FAIL $what  $detail" } }
function Stop-Tree($p) { if ($null -ne $p -and -not $p.HasExited) { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue; try { $p.WaitForExit(5000) | Out-Null } catch {} } }
function Wait-Log([string]$path, [string]$pattern, [int]$seconds) {
  $until = (Get-Date).AddSeconds($seconds)
  while ((Get-Date) -lt $until) { if ((Test-Path $path) -and (Select-String -Path $path -Pattern $pattern -Quiet -ErrorAction SilentlyContinue)) { return $true }; Start-Sleep -Milliseconds 300 }
  return $false
}
function Api-Call([string]$method, [string]$path, $body = $null, [string]$token = $null) {
  $h = @{}; if ($token) { $h.Authorization = "Bearer $token" }
  $json = if ($null -ne $body) { $body | ConvertTo-Json -Depth 6 } elseif ($method -eq "POST") { "{}" } else { $null }
  try { $r = Invoke-WebRequest "$api$path" -Method $method -Headers $h -Body $json -ContentType "application/json" -UseBasicParsing -TimeoutSec 8; return @{ Status = [int]$r.StatusCode; Body = ($r.Content | ConvertFrom-Json) } }
  catch { return @{ Status = $(if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode } else { 0 }); Body = $null } }
}
function Register-Account([string]$name, [string]$class) {
  $r = Api-Call POST "/auth/register" @{ username = $name; email = "$name@example.com"; password = $password }
  if ($r.Status -ne 201) { throw "register $name -> $($r.Status)" }
  $c = Api-Call POST "/characters" @{ name = $name; classId = $class } $r.Body.accessToken
  if ($c.Status -ne 201) { throw "create $name -> $($c.Status)" }
}
function Add-Hero([string]$account, [string]$name, [string]$class) { # a second hero of the same account
  $t = (Api-Call POST "/auth/login" @{ login = $account; password = $password }).Body.accessToken
  $c = Api-Call POST "/characters" @{ name = $name; classId = $class } $t
  if ($c.Status -ne 201) { throw "create $name -> $($c.Status)" }
}
function Read-Character([string]$name) { $t = (Api-Call POST "/auth/login" @{ login = $name; password = $password }).Body.accessToken; $id = @((Api-Call GET "/characters" $null $t).Body.characters)[0].id; return (Api-Call GET "/characters/$id" $null $t).Body.character }
function Wait-Offline([string]$name, [int]$seconds) { $until = (Get-Date).AddSeconds($seconds); while ((Get-Date) -lt $until) { if (-not (Read-Character $name).online) { return $true }; Start-Sleep -Milliseconds 700 }; return $false }
function Seed([string[]]$a) { & node (Join-Path $apiDir "scripts\dev-seed.mjs") --uri $mongoUri --db $dbName @a | Out-Null }
function Read-Account([string]$name) { (& node (Join-Path $apiDir "scripts\dev-read-account.mjs") --uri $mongoUri --db $dbName --name $name) | ConvertFrom-Json }
function Grant([string]$user, [int]$amount, [string]$type, [string]$op) { (& node (Join-Path $apiDir "scripts\dev-grant-gems.mjs") --uri $mongoUri --db $dbName --user $user --amount $amount --type $type --op $op --reason "mount-gems-test") | ConvertFrom-Json }
function Node-Eval([string]$code, [string[]]$a) { Push-Location $apiDir; try { return (& node -e $code @a) } finally { Pop-Location } } # run inside server-api, where `mongodb` resolves
function Read-Ledger([string]$user) { Node-Eval "import('mongodb').then(async({MongoClient})=>{const c=await new MongoClient(process.argv[1]).connect();const d=c.db(process.argv[2]);const u=await d.collection('users').findOne({usernameLower:process.argv[3]});const r=await d.collection('gem_ledger').find({userId:String(u._id)}).sort({at:1}).toArray();console.log(JSON.stringify(r.map(x=>({kind:x.kind,paid:x.paid,free:x.free,after:x.after,sku:x.sku,actor:x.actor}))));await c.close();})" @($mongoUri, $dbName, $user) | ConvertFrom-Json }
function Read-Wallet([string]$user) { Node-Eval "import('mongodb').then(async({MongoClient})=>{const c=await new MongoClient(process.argv[1]).connect();const d=c.db(process.argv[2]);const u=await d.collection('users').findOne({usernameLower:process.argv[3]});const a=await d.collection('accounts').findOne({_id:String(u._id)});console.log(JSON.stringify(a.wallet??{}));await c.close();})" @($mongoUri, $dbName, $user) | ConvertFrom-Json }
function Start-Client([string]$name, [string]$account, [string]$role, [string[]]$extra = @(), [switch]$Window) { # -Window: a real (small) window, which is what makes a client draw other heroes and their mounts
  $log = "$OutDir\$name.log"; $env:ZENONIA_TEST_PASSWORD = $password
  $mode = if ($Window) { @("-screen-fullscreen", 0, "-screen-width", 640, "-screen-height", 420) } else { @("-batchmode", "-nographics") }
  $args2 = $mode + @("--mode", "client", "-logFile", "`"$log`"", "--api-url", $api, "--account", $account, "--name", $account, "--net-bot", "persist", "--persist-role", $role) + $extra
  $p = if ($Window) { Start-Process $Exe -PassThru -ArgumentList $args2 } else { Start-Process $Exe -PassThru -WindowStyle Hidden -ArgumentList $args2 }
  Remove-Item env:ZENONIA_TEST_PASSWORD; $script:clients += $p
  return @{ Proc = $p; Log = $log }
}
function Wait-Exit($c, [int]$seconds) { if (-not $c.Proc.WaitForExit($seconds * 1000)) { Stop-Tree $c.Proc; return $false }; return $true }
function Show-Lines($c) { Select-String -Path $c.Log -Pattern "persist-e2e: (PASS|FAIL|start|bought|mounts-final)" -ErrorAction SilentlyContinue | ForEach-Object { $m = $_.Line -replace "^.*persist-e2e: ", ""; if ($m -match "^PASS") { $script:passed++ } elseif ($m -match "^FAIL") { $script:failed++ }; Write-Host "  client: $m" } }
function Line-Of($c, [string]$pattern) { (Select-String -Path $c.Log -Pattern $pattern -ErrorAction SilentlyContinue | Select-Object -Last 1).Line }

try {
  Write-Host "=== stack"
  $script:mongoProc = Start-Process node -PassThru -WindowStyle Hidden -WorkingDirectory $apiDir -ArgumentList @("scripts/dev-mongo.mjs", "--port", $MongoPort, "--db-path", "`"$OutDir\mongo-data`"") -RedirectStandardOutput "$OutDir\mongo.out" -RedirectStandardError "$OutDir\mongo.err"
  if (-not (Wait-Log "$OutDir\mongo.out" "READY" 60)) { throw "mongod did not start" }
  $vars = @{ PORT = $ApiPort; HOST = "127.0.0.1"; MONGO_URI = $mongoUri; MONGO_DB = $dbName; JWT_SECRET = $jwtSecret; SERVICE_KEY = $serviceKey; ZONE_ID = "e2e-zone"; ZONE_HOST = "127.0.0.1"; ZONE_PORT = $ZonePort; ACCESS_TTL_SEC = 600; REGISTER_IP_MAX = 500; LOGIN_IP_MAX = 5000; BCRYPT_COST = 6 }
  foreach ($k in $vars.Keys) { Set-Item "env:$k" $vars[$k] }
  $script:apiProc = Start-Process node -PassThru -WindowStyle Hidden -WorkingDirectory $apiDir -ArgumentList @("src/server.js") -RedirectStandardOutput "$OutDir\api.out" -RedirectStandardError "$OutDir\api.err"
  foreach ($k in $vars.Keys) { Remove-Item "env:$k" }
  $until = (Get-Date).AddSeconds(20); $up = $false
  while ((Get-Date) -lt $until -and -not $up) { try { Invoke-RestMethod "$api/health" -TimeoutSec 2 | Out-Null; $up = $true } catch { Start-Sleep -Milliseconds 300 } }
  if (-not $up) { throw "server-api did not start" }
  $zoneLog = "$OutDir\zone.log"; $env:ZENONIA_SERVICE_KEY = $serviceKey
  $script:zoneProc = Start-Process $Exe -PassThru -WindowStyle Hidden -ArgumentList @("-batchmode", "-nographics", "--mode", "server", "--port", $ZonePort, "--api-url", $api, "--zone-id", "e2e-zone", "--save-interval", 5, "--save-spool", "`"$OutDir\spool`"", "-logFile", "`"$zoneLog`"")
  Remove-Item env:ZENONIA_SERVICE_KEY
  if (-not (Wait-Log $zoneLog "zone sessions reset" 40)) { throw "the zone never got ready, see $zoneLog" }
  Write-Host "mongod, server-api and zone are up"

  Write-Host "=== buy"
  $u = "mia$suffix"
  Register-Account $u "warrior"
  Seed @("--name", $u, "--gold", "120000")
  & node (Join-Path $apiDir "scripts\dev-boost-character.mjs") --uri $mongoUri --db $dbName --name $u --level 1 | Out-Null # makes the seeded state a version-7 save (the zone turns an older one into a new character)
  $g1 = Grant $u 500 "free" "g-free-$suffix"; $g2 = Grant $u 600 "paid" "g-paid-$suffix"; $g3 = Grant $u 500 "free" "g-free-$suffix"
  Ok "dev-grant-gems: 500 free + 600 paid, the repeated op is not counted twice" ($g2.after.free -eq 500 -and $g2.after.paid -eq 600 -and $g3.replayed -eq $true -and $g3.after.free -eq 500) ($g3 | ConvertTo-Json -Compress)
  $c = Start-Client "mia-1-buy" $u "mount-buy"
  Ok "the buy round finished" (Wait-Exit $c 90)
  Show-Lines $c
  Ok "left" (Wait-Offline $u 25)
  $acc = Read-Account $u; $char = Read-Character $u; $wallet = Read-Wallet $u
  Ok "the API account owns galebeak + leon (account data), not kirin" ((@($acc.state.mounts) -join ",") -eq "galebeak,leon") ($acc | ConvertTo-Json -Compress -Depth 4)
  Ok "the wallet is 110 paid / 0 free (free gems were spent first)" ($wallet.free -eq 0 -and $wallet.paid -eq 110) ($wallet | ConvertTo-Json -Compress)
  Ok "the hero's gold paid exactly 50,000 and the pick is Leon" ($char.state.gold -eq 70000 -and $char.state.mountPick -eq "leon") ("gold=" + $char.state.gold + " pick=" + $char.state.mountPick)
  $rows = @(Read-Ledger $u | ForEach-Object { $_ })
  Ok "the ledger: 2 grants + 1 spend, the spend 500 free + 490 paid for mount.leon" ($rows.Count -eq 3 -and $rows[2].kind -eq "spend" -and $rows[2].free -eq -500 -and $rows[2].paid -eq -490 -and $rows[2].sku -eq "mount.leon" -and $rows[2].after.paid -eq 110) ($rows | ConvertTo-Json -Compress -Depth 4)

  Write-Host "=== a second hero of the account and a relog"
  Add-Hero $u "$($u)b" "wizard"
  $c = Start-Client "mia-2-show" $u "mount-show"
  Wait-Exit $c 60 | Out-Null; Show-Lines $c
  $line = Line-Of $c "mounts-final"
  Ok "a relog still shows both mounts, the wallet and the pick" ($line -match "gems=110 " -and $line -match "mounts=\[galebeak,leon\]" -and $line -match "pick=leon" -and $line -match "speedMul=1.40") $line

  Write-Host "=== wallet refresh: gems granted while the player is online"
  $signal = "$OutDir\grant-done"
  $r = Start-Client "mia-4-refresh" $u "mount-refresh" @("--signal-file", "`"$signal`"")
  Ok "joined and read its wallet" (Wait-Log $r.Log "persist-e2e: gems-before 110" 60)
  Grant $u 300 "free" "g-online-$suffix" | Out-Null
  New-Item -ItemType File -Path $signal | Out-Null
  Ok "the refresh round finished" (Wait-Exit $r 60)
  Show-Lines $r
  Ok "left" (Wait-Offline $u 25)

  Write-Host "=== riding online: A rides, B (another account) watches"
  $ben = "ben$suffix"
  Register-Account $ben "warrior"
  $b = Start-Client "ben-1-see" $ben "mount-see" @("--partner", $u) -Window
  Start-Sleep -Seconds 3
  $a = Start-Client "mia-3-ride" $u "mount-ride" @("--partner", $ben)
  Ok "A's ride round finished" (Wait-Exit $a 120)
  Ok "B's watch round finished" (Wait-Exit $b 120)
  Show-Lines $a; Show-Lines $b
}
catch { $script:failed++; Write-Host "FAIL the script stopped: $_" }
finally {
  foreach ($p in $script:clients) { Stop-Tree $p }
  Stop-Tree $script:zoneProc; Stop-Tree $script:apiProc; Stop-Tree $script:mongoProc
  Get-CimInstance Win32_Process -Filter "Name LIKE 'mongod%'" -ErrorAction SilentlyContinue | Where-Object { $_.CommandLine -like "*--port $MongoPort*" } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
}
Write-Host ""
Write-Host "--- $($script:passed) passed, $($script:failed) failed"
if ($script:failed -gt 0) { exit 1 }
