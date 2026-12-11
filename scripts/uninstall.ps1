$ErrorActionPreference='Stop'
$dataDir=Join-Path $env:ProgramData 'niguang'
& (Join-Path $PSScriptRoot 'register-ui.ps1') -Remove
Get-Process -Name niguang -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq (Join-Path $env:ProgramFiles 'niguang\niguang.exe')} | Stop-Process
Stop-Service -Name NiguangAgent -ErrorAction Stop
& sc.exe delete NiguangAgent
if($LASTEXITCODE -ne 0){throw 'Could not unregister the service'}
$before=Get-Content -LiteralPath (Join-Path $dataDir 'installation-before.json') -Raw | ConvertFrom-Json
Set-Service -Name SunshineService -StartupType $(if($before.sunshineStartMode -eq 'Auto'){'Automatic'}else{'Manual'})
if($before.sunshineWasRunning){Start-Service -Name SunshineService}
if($before.legacyTaskWasEnabled){Enable-ScheduledTask -TaskName RemoteControl-AutoLock | Out-Null;Start-ScheduledTask -TaskName RemoteControl-AutoLock}
Write-Output 'Service removed; configuration and recovery files retained in ProgramData\niguang.'
