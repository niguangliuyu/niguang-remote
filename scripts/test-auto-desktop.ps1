$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
$taskLab=Join-Path $env:TEMP ('niguang-auto-desktop-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $taskLab|Out-Null
Copy-Item -LiteralPath (Join-Path $taskRoot 'dist\Niguang.Agent.exe') -Destination $taskLab
$taskCompiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $taskCompiler /nologo /utf8output /platform:x64 /target:exe "/out:$taskLab\AutoDesktopTests.exe" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll "/r:$taskLab\Niguang.Agent.exe" (Join-Path $taskRoot 'tests\AutoDesktopTests.cs')
if($LASTEXITCODE -ne 0){throw 'Auto desktop test build failed'}
& (Join-Path $taskLab 'AutoDesktopTests.exe')
if($LASTEXITCODE -ne 0){throw 'Auto desktop tests failed'}
