$ErrorActionPreference='Stop'
$taskRoot=Split-Path -Parent $PSScriptRoot
$taskLab=Join-Path ([IO.Path]::GetTempPath()) ('niguang-languages-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $taskLab|Out-Null
Copy-Item -LiteralPath (Join-Path $taskRoot 'dist\niguang.exe') -Destination (Join-Path $taskLab 'niguang.exe')
$taskCompiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $taskCompiler /nologo /target:exe /platform:x64 "/win32manifest:$taskRoot\assets\niguang.manifest" "/out:$taskLab\LocalizationUiTests.exe" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "/r:$taskLab\niguang.exe" (Join-Path $taskRoot 'tests\LocalizationUiTests.cs')
if($LASTEXITCODE -ne 0){throw 'UI language test compilation failed'}
& $taskCompiler /nologo /target:exe /platform:x64 "/out:$taskLab\IsolatedCommandRunner.exe" /r:System.dll /r:System.Core.dll (Join-Path $taskRoot 'tests\GuardedTestProcess.cs') (Join-Path $taskRoot 'tests\IsolatedCommandRunner.cs')
if($LASTEXITCODE -ne 0){throw 'Private test supervisor compilation failed'}
$taskWorker=Join-Path $taskLab 'worker.ps1'
[IO.File]::WriteAllText($taskWorker,"& (Join-Path `$PSScriptRoot 'LocalizationUiTests.exe') (Join-Path `$PSScriptRoot 'screenshots')`r`nexit `$LASTEXITCODE",(New-Object Text.UTF8Encoding($false)))
& (Join-Path $taskLab 'IsolatedCommandRunner.exe') $taskWorker (Join-Path $taskLab 'worker.log') 60000
if($LASTEXITCODE -ne 0){Get-Content -LiteralPath (Join-Path $taskLab 'worker.log') -Tail 30;throw 'Isolated PC language checks failed'}
Get-Content -LiteralPath (Join-Path $taskLab 'worker.log') -Tail 4
Write-Output ('Preview directory: '+$taskLab)
