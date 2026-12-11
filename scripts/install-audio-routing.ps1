param([string]$ResultPath)
$ErrorActionPreference='Stop'
$projectDir=Split-Path -Parent $PSScriptRoot
if(-not $ResultPath){$ResultPath=Join-Path $projectDir 'dist\audio-install-result.json'}
$utf8=New-Object Text.UTF8Encoding($false)
$agent=Join-Path $projectDir 'dist\Niguang.Agent.exe'
$driver=Join-Path ${env:CommonProgramFiles(x86)} 'Steam\drivers\Windows10\x64\SteamStreamingSpeakers.inf'
$driverInstalled=$false;$baselineSaved=$false;$updateResult=Join-Path $projectDir 'dist\audio-control-update-result.json'
function Run-Agent([string]$action){$value=& $agent $action;if($LASTEXITCODE -ne 0){throw ('Audio helper failed: '+$action)};return $value}
function Require-Idle{$s=(Run-Agent 'status')|ConvertFrom-Json;if($s.State -ne 'idle'){throw 'Remote control is active. No driver or service update was performed.'};return $s}
function Save-Result($value){[IO.File]::WriteAllText($ResultPath,($value|ConvertTo-Json -Depth 8),$utf8)}
try{
 $principal=New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
 if(-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Windows administrator approval is required.'}
 $null=Require-Idle
 $before=(Run-Agent 'audio-state')|ConvertFrom-Json
 $inventory=@(Get-WindowsDriver -Online -All | Where-Object {$_.OriginalFileName -like '*steamstreamingspeakers.inf'} | Select-Object Driver,OriginalFileName,Version)
 [IO.File]::WriteAllText((Join-Path $projectDir 'dist\audio-before.json'),(@{audio=$before;drivers=$inventory}|ConvertTo-Json -Depth 5),$utf8)
 if(-not $before.virtualId){
  if(-not (Test-Path -LiteralPath $driver)){throw 'Steam official driver files were not found. Existing audio was not changed.'}
  $directory=Split-Path -Parent $driver
  foreach($name in @('steamstreamingspeakers.cat','SteamStreamingSpeakers.sys')){
   $signature=Get-AuthenticodeSignature -LiteralPath (Join-Path $directory $name)
   if($signature.Status -ne 'Valid'){throw ('Driver signature verification failed: '+$name)}
  }
  $null=Run-Agent 'audio-driver-save';$baselineSaved=$true
  Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class NiguangAudioDriverInstall {
 [DllImport("newdev.dll",CharSet=CharSet.Unicode,SetLastError=true)]
 [return:MarshalAs(UnmanagedType.Bool)]
 public static extern bool DiInstallDriverW(IntPtr parent,string inf,uint flags,[MarshalAs(UnmanagedType.Bool)]out bool reboot);
}
'@
  $null=Require-Idle
  $reboot=$false
  if(-not [NiguangAudioDriverInstall]::DiInstallDriverW([IntPtr]::Zero,$driver,0,[ref]$reboot)){throw (New-Object ComponentModel.Win32Exception([Runtime.InteropServices.Marshal]::GetLastWin32Error()))}
  $driverInstalled=$true
  for($attempt=0;$attempt -lt 10;$attempt++){Start-Sleep -Milliseconds 500;$probe=(Run-Agent 'audio-probe')|ConvertFrom-Json;if($probe.virtualId){break}}
  $null=Run-Agent 'audio-driver-restore';$baselineSaved=$false
  if($reboot){throw 'Windows reports that the audio driver needs a restart. No restart was requested; the mute switch remains unavailable until then.'}
  if(-not $probe.virtualId){throw 'Virtual speaker endpoint did not become ready. No service update was performed.'}
 }
 # Exercise routing and restoration without starting Sunshine or changing display topology.
 $null=Require-Idle
 try{
  $null=Run-Agent 'audio-prepare'
  $routed=(Run-Agent 'audio-state')|ConvertFrom-Json
  if(@($routed.defaults|Where-Object {$_ -ne $routed.virtualId}).Count -ne 0){throw 'Virtual playback routing did not cover all roles.'}
  $null=Run-Agent 'audio-suspend'
  $null=Run-Agent 'audio-prepare'
 }finally{$null=Run-Agent 'audio-restore'}
 $null=Require-Idle
 & (Join-Path $PSScriptRoot 'update-control-reliability.ps1') -RequireIdle -ResultPath $updateResult
 $update=Get-Content -LiteralPath $updateResult -Raw|ConvertFrom-Json
 if(-not $update.ok){throw 'Control-panel update failed; see the update recovery result.'}
 $after=(Run-Agent 'audio-state')|ConvertFrom-Json
 $status=(Run-Agent 'status')|ConvertFrom-Json
 if($status.State -ne 'idle' -or $status.MuteHostOnRemote){throw 'Unexpected post-install session or audio preference.'}
 if(($before.defaults|ConvertTo-Json -Compress) -ne ($after.defaults|ConvertTo-Json -Compress)){throw 'Original playback defaults were not preserved.'}
 Save-Result @{ok=$true;version='0.7.2';driverInstalled=$driverInstalled;driverBefore=$inventory;backup=$update.backup;state=$status.State;virtualId=$after.virtualId;defaultsPreserved=$true;routingSmokeTest=$true;muteHost=$status.MuteHostOnRemote}
}catch{
 $reason=$_.Exception.Message;$restoreError=$null
 if($baselineSaved){try{$null=Run-Agent 'audio-driver-restore'}catch{$restoreError=$_.Exception.Message}}
 if($update -and $update.ok){try{& (Join-Path $PSScriptRoot 'update-control-reliability.ps1') -Mode Rollback -BackupDirectory $update.backup -RequireIdle -ResultPath (Join-Path $projectDir 'dist\audio-auto-rollback-result.json')}catch{$restoreError+='; Control rollback: '+$_.Exception.Message}}
 Save-Result @{ok=$false;error=$reason;driverInstalled=$driverInstalled;restoreError=$restoreError;updateResult=$updateResult}
 throw
}
