$ErrorActionPreference = 'Stop'
$lock = 'E:\zbuilds\zu-unity.lock'
$outDir = 'D:\zenoniaClone\Build\sweet-citadel-preview-v2'
$outExe = Join-Path $outDir 'Zenonia.exe'
$log = Join-Path $outDir 'build.log'

New-Item -Path $outDir -ItemType Directory -Force | Out-Null
New-Item -Path $lock -ItemType Directory | Out-Null
try {
    foreach ($part in 'Scripts','Resources','Plugins','Editor') {
        robocopy "D:\zenoniaClone\Assets\$part" "E:\zu-unity\Assets\$part" /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
        if ($LASTEXITCODE -ge 8) { throw "copy $part failed" }
    }
    $proc = Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.9f1\Editor\Unity.exe' -ArgumentList "-batchmode -nographics -quit -projectPath E:\zu-unity -executeMethod ZenoniaProto.EditorTools.PlayerBuildScript.BuildWindows -buildOut $outExe -logFile $log" -PassThru -WindowStyle Hidden -Wait
    if ($proc.ExitCode -ne 0) { throw "Unity exited with $($proc.ExitCode); see $log" }
    Start-Process -FilePath $outExe -ArgumentList '--map sweetCitadel1 --astral-hero warrior-lion --god'
} finally {
    Remove-Item -LiteralPath $lock -Force
}
