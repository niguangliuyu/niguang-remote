param([string]$OutputDirectory)
$ErrorActionPreference='Stop'
$projectDir=Split-Path -Parent $PSScriptRoot
if(-not $OutputDirectory){$OutputDirectory=Join-Path $env:TEMP ('niguang-ui-test-'+[Guid]::NewGuid().ToString('N'))}
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $projectDir 'dist\niguang.exe') -Destination (Join-Path $OutputDirectory 'niguang.exe') -Force
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo /target:exe /platform:x64 "/out:$OutputDirectory\Niguang.UiTests.exe" "/win32manifest:$projectDir\assets\niguang.manifest" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.ServiceProcess.dll "/r:$OutputDirectory\niguang.exe" (Join-Path $projectDir 'tests\LauncherUiTests.cs')
if($LASTEXITCODE -ne 0){throw 'UI test compilation failed'}
& (Join-Path $OutputDirectory 'Niguang.UiTests.exe')
if($LASTEXITCODE -ne 0){throw 'UI tests failed'}
Write-Output ('UI render artifacts: '+$OutputDirectory)
