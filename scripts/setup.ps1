$ErrorActionPreference='Stop'
$installScript=Join-Path $PSScriptRoot 'install.ps1'
$process=Start-Process -FilePath 'powershell.exe' -ArgumentList @('-NoProfile','-ExecutionPolicy','Bypass','-File',('"'+$installScript+'"'),'-TakeOverExisting') -Verb RunAs -WindowStyle Hidden -Wait -PassThru
if($process.ExitCode -ne 0){Write-Host 'Installation failed. See dist\install-result.json for details.';exit $process.ExitCode}
& (Join-Path $PSScriptRoot 'register-ui.ps1')
Start-Process -FilePath (Join-Path $env:ProgramFiles 'niguang\niguang.exe')
