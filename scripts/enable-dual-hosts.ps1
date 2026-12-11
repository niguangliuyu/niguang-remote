param([Parameter(Mandatory=$true)][string]$OriginalSourceDirectory,[string]$FoundationDirectory=(Join-Path $env:ProgramFiles 'Sunshine'),[ValidateSet('original','foundation')][string]$InitialEdition='original',[switch]$ActivateAfter,[string]$ResultPath)
$ErrorActionPreference='Stop'
$projectDir=Split-Path -Parent $PSScriptRoot
$installDir=Join-Path $env:ProgramFiles 'niguang'
$dataDir=Join-Path $env:ProgramData 'niguang'
$originalDir=Join-Path $installDir 'hosts\original'
$backupDir=Join-Path $dataDir ('dual-host-upgrade-backup-'+[DateTime]::Now.ToString('yyyyMMdd-HHmmss-fff'))
if(-not $ResultPath){$ResultPath=Join-Path $projectDir 'dist\dual-host-install-result.json'}
$utf8=New-Object System.Text.UTF8Encoding($false)
$replaced=$false;$savedSettings=$false;$savedService=$null
function Control([hashtable]$command){
 $pipe=New-Object IO.Pipes.NamedPipeClientStream('.', 'niguang-control-v1',[IO.Pipes.PipeDirection]::InOut)
 try{$pipe.Connect(5000);$writer=New-Object IO.StreamWriter($pipe,$utf8,1024,$true);$reader=New-Object IO.StreamReader($pipe,$utf8,$false,1024,$true);try{$writer.AutoFlush=$true;$writer.WriteLine(($command|ConvertTo-Json -Compress));$r=$reader.ReadLine()|ConvertFrom-Json;if(-not $r.Ok){throw $r.Message};return $r}finally{$reader.Dispose();$writer.Dispose()}}finally{$pipe.Dispose()}
}
function Stop-ControlledHost {
 $s=Control @{Action='status'}
 if($s.LockOnEnd){$null=Control @{Action='set_runtime_preferences';BlackScreenOnRemote=[bool]$s.BlackScreenOnRemote;LockOnEnd=$false}}
 $null=Control @{Action='deactivate'}
}
function Copy-Retry([string]$source,[string]$target){for($n=0;$n -lt 40;$n++){try{Copy-Item -LiteralPath $source -Destination $target -Force;return}catch{if($n -eq 39){throw};Start-Sleep -Milliseconds 250}}}
function Save-Result($data){[IO.File]::WriteAllText($ResultPath,($data|ConvertTo-Json -Depth 8),$utf8)}
try {
 $identity=[Security.Principal.WindowsIdentity]::GetCurrent();$principal=New-Object Security.Principal.WindowsPrincipal($identity)
 if(-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Run this upgrade from an administrator PowerShell.'}
 $programRoot=[IO.Path]::GetFullPath($env:ProgramFiles).TrimEnd('\')+'\'
 if(-not [IO.Path]::GetFullPath($FoundationDirectory).StartsWith($programRoot,[StringComparison]::OrdinalIgnoreCase)){throw 'The service host must reside under the administrator-controlled Program Files directory.'}
 foreach($directory in @($OriginalSourceDirectory,$FoundationDirectory)){
  foreach($file in @('sunshine.exe','tools\sunshinesvc.exe','config\sunshine.conf')){if(-not [IO.File]::Exists((Join-Path $directory $file))){throw ('Incomplete host directory: '+$directory)}}
 }
 if([IO.Path]::GetFullPath($originalDir) -eq [IO.Path]::GetFullPath($OriginalSourceDirectory)){throw 'The preserved source must differ from the managed original profile.'}
 if(-not [IO.Path]::GetFullPath($originalDir).StartsWith([IO.Path]::GetFullPath($installDir).TrimEnd('\')+'\',[StringComparison]::OrdinalIgnoreCase)){throw 'Managed original directory escaped installation root.'}
 foreach($name in @('Niguang.Agent.exe','niguang.exe','Niguang.Wallpaper.exe')){if(-not [IO.File]::Exists((Join-Path $projectDir ('dist\'+$name)))){throw ('Build output missing: '+$name)}}
 $savedService=Get-CimInstance Win32_Service -Filter "Name='SunshineService'"
 New-Item -ItemType Directory -Path $backupDir -Force|Out-Null
 Copy-Item -LiteralPath (Join-Path $dataDir 'settings.json') -Destination (Join-Path $backupDir 'settings.json');$savedSettings=$true
 $savedService | Select-Object Name,PathName,StartMode | Export-Clixml -LiteralPath (Join-Path $backupDir 'sunshine-service.xml')
 Stop-ControlledHost
 $agent=Get-Service NiguangAgent;Stop-Service NiguangAgent;$agent.WaitForStatus('Stopped',[TimeSpan]::FromSeconds(30))
 foreach($p in @(Get-Process -Name niguang -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq (Join-Path $installDir 'niguang.exe')})){$p|Stop-Process;if(-not $p.WaitForExit(10000)){throw 'Desktop panel did not exit.'}}
 foreach($name in @('Niguang.Agent.exe','niguang.exe','Niguang.Wallpaper.exe')){Copy-Item -LiteralPath (Join-Path $installDir $name) -Destination (Join-Path $backupDir $name)}
 Copy-Item -LiteralPath (Join-Path $FoundationDirectory 'config') -Destination (Join-Path $backupDir 'foundation-config') -Recurse
 if(-not (Test-Path -LiteralPath $originalDir)){
  New-Item -ItemType Directory -Path (Split-Path -Parent $originalDir) -Force|Out-Null
  Copy-Item -LiteralPath $OriginalSourceDirectory -Destination $originalDir -Recurse
  foreach($file in Get-ChildItem -LiteralPath $OriginalSourceDirectory -File -Recurse -Force){
   $relative=$file.FullName.Substring($OriginalSourceDirectory.TrimEnd('\').Length+1);$target=Join-Path $originalDir $relative
   if((Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash){throw ('Original profile copy mismatch: '+$relative)}
  }
 }
 # Keep key files at the same restricted ACL as the preserved original.
 foreach($directory in @($originalDir,$FoundationDirectory)){
  foreach($file in @('cacert.pem','cakey.pem')){Set-Acl -LiteralPath (Join-Path $directory ('config\credentials\'+$file)) -AclObject (Get-Acl -LiteralPath (Join-Path $OriginalSourceDirectory ('config\credentials\'+$file)))}
 }
 $replaced=$true
 foreach($name in @('Niguang.Agent.exe','niguang.exe','Niguang.Wallpaper.exe')){Copy-Retry (Join-Path $projectDir ('dist\'+$name)) (Join-Path $installDir $name)}
 $config=Get-Content -LiteralPath (Join-Path $backupDir 'settings.json') -Raw|ConvertFrom-Json
 foreach($entry in @{HostEdition='foundation';SunshineDirectory=$FoundationDirectory;SunshineOriginalDirectory=$originalDir;SunshineFoundationDirectory=$FoundationDirectory}.GetEnumerator()){$config|Add-Member -NotePropertyName $entry.Key -NotePropertyValue $entry.Value -Force}
 [IO.File]::WriteAllText((Join-Path $dataDir 'settings.json'),($config|ConvertTo-Json -Depth 8),$utf8)
 Start-Service NiguangAgent;$agent.WaitForStatus('Running',[TimeSpan]::FromSeconds(20))
 $status=Control @{Action='status'}
 if(-not $status.OriginalHostAvailable -or -not $status.FoundationHostAvailable){throw 'Both host editions were not available after upgrade.'}
 if($InitialEdition -ne 'foundation'){$status=Control @{Action='set_host_edition';HostEdition=$InitialEdition}}
 if($ActivateAfter){$status=Control @{Action='activate'}}
 Save-Result @{ok=$true;version='0.7.1';backup=$backupDir;edition=$status.HostEdition;state=$status.State;originalAvailable=$status.OriginalHostAvailable;foundationAvailable=$status.FoundationHostAvailable;black=$status.BlackScreenOnRemote;lock=$status.LockOnEnd;firewallChanged=$false;time=[DateTime]::Now.ToString('o')}
} catch {
 $reason=$_.Exception.Message;$rollback=@()
 if($replaced){
  try{Stop-ControlledHost}catch{}
  Stop-Service NiguangAgent -ErrorAction SilentlyContinue
  foreach($name in @('Niguang.Agent.exe','niguang.exe','Niguang.Wallpaper.exe')){try{Copy-Retry (Join-Path $backupDir $name) (Join-Path $installDir $name)}catch{$rollback+=$_.Exception.Message}}
 }
 if($savedSettings){try{Copy-Item -LiteralPath (Join-Path $backupDir 'settings.json') -Destination (Join-Path $dataDir 'settings.json') -Force}catch{$rollback+=$_.Exception.Message}}
 if($savedService){try{Stop-Service SunshineService -ErrorAction SilentlyContinue;$changed=Invoke-CimMethod -InputObject (Get-CimInstance Win32_Service -Filter "Name='SunshineService'") -MethodName Change -Arguments @{PathName=$savedService.PathName};if($changed.ReturnValue -ne 0){throw 'Could not restore Sunshine service executable.'}}catch{$rollback+=$_.Exception.Message}}
 try{Start-Service NiguangAgent -ErrorAction Stop}catch{$rollback+=$_.Exception.Message}
 Save-Result @{ok=$false;error=$reason;rollbackErrors=$rollback;backup=$backupDir;time=[DateTime]::Now.ToString('o')}
 throw
}
