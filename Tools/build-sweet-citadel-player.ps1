param([string]$OutExe='E:\zbuilds\sunshore-vivid3\Zenonia.exe')
$ErrorActionPreference='Stop'
$lock='E:\zbuilds\zu-unity.lock'
if (Get-Process -Name Zenonia -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $OutExe }) {
    throw "Close the game at $OutExe before rebuilding."
}
New-Item -Path $lock -ItemType Directory | Out-Null
try {
 foreach ($part in 'Scripts','Resources','Plugins','Editor') {
 robocopy "D:\zenoniaClone\Assets\$part" "E:\zu-unity\Assets\$part" /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
 if ($LASTEXITCODE -ge 8) { throw "copy $part failed" }
 }
 $log=Join-Path (Split-Path -Parent $OutExe) 'build.log'
 $args=@('-batchmode','-nographics','-quit','-projectPath','E:\zu-unity','-executeMethod','ZenoniaProto.EditorTools.PlayerBuildScript.BuildWindows','-buildOut',$OutExe,'-logFile',$log)
 $proc=Start-Process -FilePath 'C:\Program Files\Unity\Hub\Editor\6000.3.9f1\Editor\Unity.exe' -ArgumentList $args -PassThru -WindowStyle Hidden -Wait
 if ($proc.ExitCode -ne 0) { throw "Unity exited with $($proc.ExitCode)" }
} finally { Remove-Item -LiteralPath $lock -ErrorAction SilentlyContinue }
