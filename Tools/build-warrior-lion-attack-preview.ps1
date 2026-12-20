$ErrorActionPreference = 'Stop'
$lock = 'E:\zbuilds\zu-unity.lock'
$out = 'D:\zenoniaClone\Build\warrior-lion-attack-preview-v4\Zenonia.exe'
$log = 'D:\zenoniaClone\Build\warrior-lion-attack-preview-v4\build.log'
if (Test-Path -LiteralPath $lock) { throw 'Unity copy is already locked by another build.' }
New-Item -Path (Split-Path -Parent $out) -ItemType Directory -Force | Out-Null
New-Item -Path $lock -ItemType Directory | Out-Null
try {
    foreach ($part in 'Scripts','Resources','Plugins','Editor') {
        robocopy "D:\zenoniaClone\Assets\$part" "E:\zu-unity\Assets\$part" /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
        if ($LASTEXITCODE -ge 8) { throw "copy $part failed" }
    }
    $proc = Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.9f1\Editor\Unity.exe' -ArgumentList "-batchmode -nographics -quit -projectPath E:\zu-unity -executeMethod ZenoniaProto.EditorTools.PlayerBuildScript.BuildWindows -buildOut $out -logFile $log" -PassThru -WindowStyle Hidden -Wait
    if ($proc.ExitCode -ne 0) { throw "Unity exited with $($proc.ExitCode); see $log" }
} finally {
    Remove-Item -LiteralPath $lock -Force -ErrorAction SilentlyContinue
}
