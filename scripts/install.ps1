param([switch]$TakeOverExisting)
$ErrorActionPreference='Stop'
if(-not $TakeOverExisting){throw 'After display-recovery regression tests, run with -TakeOverExisting to replace the old lifecycle scripts.'}
$identity=[Security.Principal.WindowsIdentity]::GetCurrent()
if(-not [Security.Principal.WindowsPrincipal]::new($identity).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Run this installation from an administrator PowerShell.'}
$projectDir=Split-Path -Parent $PSScriptRoot
$installDir=Join-Path $env:ProgramFiles 'niguang'
$dataDir=Join-Path $env:ProgramData 'niguang'
$resultPath=Join-Path $projectDir 'dist\install-result.json'
if(Get-Service -Name NiguangAgent -ErrorAction SilentlyContinue){throw 'Agent already installed; stop it and use an explicit upgrade procedure.'}
$sunshine=Get-CimInstance Win32_Service -Filter "Name='SunshineService'"
if(-not $sunshine){throw 'SunshineService is required'}
$legacy=Get-ScheduledTask -TaskName RemoteControl-AutoLock -ErrorAction SilentlyContinue
foreach($name in @('Niguang.Agent.exe','niguang.exe','Niguang.Wallpaper.exe')){if(-not (Test-Path -LiteralPath (Join-Path $projectDir ('dist\'+$name)))){throw ('Build output missing: '+$name)}}
New-Item -ItemType Directory -Path $installDir,$dataDir -Force | Out-Null
# The SYSTEM service executes only files in the administrator-controlled directory.
foreach($dir in @($installDir,$dataDir)){
    $acl=New-Object Security.AccessControl.DirectorySecurity
    $acl.SetAccessRuleProtection($true,$false)
    foreach($sid in @('S-1-5-18','S-1-5-32-544')){
        $rule=New-Object Security.AccessControl.FileSystemAccessRule([Security.Principal.SecurityIdentifier]::new($sid),'FullControl','ContainerInherit,ObjectInherit','None','Allow')
        $acl.AddAccessRule($rule)
    }
    if($dir -eq $installDir){$acl.AddAccessRule([Security.AccessControl.FileSystemAccessRule]::new([Security.Principal.SecurityIdentifier]::new('S-1-5-32-545'),'ReadAndExecute','ContainerInherit,ObjectInherit','None','Allow'))}
    Set-Acl -LiteralPath $dir -AclObject $acl
}
Copy-Item -LiteralPath (Join-Path $projectDir 'dist\Niguang.Agent.exe'),(Join-Path $projectDir 'dist\niguang.exe'),(Join-Path $projectDir 'dist\Niguang.Wallpaper.exe') -Destination $installDir
$settings=@{OwnerSid=$identity.User.Value;Profile='balanced';ReconnectSeconds=60;TakeOverExisting=$true;SunshineDirectory=(Join-Path $env:ProgramFiles 'Sunshine')}
$settings | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $dataDir 'settings.json') -Encoding UTF8
$before=@{sunshineStartMode=$sunshine.StartMode;sunshineWasRunning=($sunshine.State -eq 'Running');legacyTaskWasEnabled=([bool]($legacy -and $legacy.State -ne 'Disabled'))}
$before | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $dataDir 'installation-before.json') -Encoding UTF8
$created=$false
try{
    if($legacy){Stop-ScheduledTask -TaskName RemoteControl-AutoLock;Disable-ScheduledTask -TaskName RemoteControl-AutoLock | Out-Null}
    Stop-Service -Name SunshineService -ErrorAction Stop
    Set-Service -Name SunshineService -StartupType Manual
    New-Service -Name NiguangAgent -DisplayName 'niguang standby agent' -BinaryPathName ('"'+(Join-Path $installDir 'Niguang.Agent.exe')+'" service') -StartupType Automatic -Description 'On-demand Sunshine and virtual-display lifecycle coordinator.' | Out-Null
    $created=$true
    & sc.exe failure NiguangAgent reset= 86400 actions= restart/15000/restart/30000/restart/60000 | Out-Null
    if($LASTEXITCODE -ne 0){throw 'Failed to configure service recovery'}
    Start-Service -Name NiguangAgent
    @{status='installed';service='NiguangAgent';sunshine='manual-on-demand';reconnectSeconds=60} | ConvertTo-Json | Set-Content -LiteralPath $resultPath -Encoding UTF8
    $shell=New-Object -ComObject WScript.Shell
    $shortcut=$shell.CreateShortcut((Join-Path ([Environment]::GetFolderPath('Desktop')) 'niguang的远控.lnk'))
    $shortcut.TargetPath=Join-Path $installDir 'niguang.exe';$shortcut.WorkingDirectory=$installDir;$shortcut.Save()
    Write-Output 'Installed. Open niguang.exe to test local activation and display recovery.'
}catch{
    $failureMessage=$_.Exception.Message
    if($created){Stop-Service -Name NiguangAgent -ErrorAction SilentlyContinue;& sc.exe delete NiguangAgent | Out-Null}
    Set-Service -Name SunshineService -StartupType $(if($before.sunshineStartMode -eq 'Auto'){'Automatic'}else{'Manual'})
    if($before.sunshineWasRunning){Start-Service -Name SunshineService -ErrorAction SilentlyContinue}
    if($before.legacyTaskWasEnabled){Enable-ScheduledTask -TaskName RemoteControl-AutoLock | Out-Null;Start-ScheduledTask -TaskName RemoteControl-AutoLock}
    @{status='failed';error=$failureMessage;rollback='previous service startup and auto-lock task restored'} | ConvertTo-Json | Set-Content -LiteralPath $resultPath -Encoding UTF8
    throw
}


