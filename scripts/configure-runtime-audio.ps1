param([string]$CredentialsPath,[string]$AgentPath)
$ErrorActionPreference='Stop'
$principal=New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if(-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)){throw 'Administrator approval is required to protect audio runtime credentials.'}
Add-Type -AssemblyName System.Security
$dataDir=Join-Path $env:ProgramData 'niguang'
$target=Join-Path $dataDir 'sunshine-runtime.bin'
if(-not $AgentPath){$AgentPath=Join-Path (Split-Path -Parent $PSScriptRoot) 'dist\Niguang.Agent.exe'}
if(-not (Test-Path -LiteralPath $AgentPath)){throw 'Build the matching agent before configuring runtime audio.'}
$previous=$null;if(Test-Path -LiteralPath $target){$previous=[IO.File]::ReadAllBytes($target)}
$changed=$false
try{
 if($CredentialsPath){
  $raw=[IO.File]::ReadAllText((Resolve-Path -LiteralPath $CredentialsPath));$credentials=$raw|ConvertFrom-Json
  if(-not $credentials.username -or -not $credentials.password){throw 'The selected private credentials file is incomplete.'}
  $clear=[Text.Encoding]::UTF8.GetBytes(($credentials|Select-Object username,password|ConvertTo-Json -Compress))
  try{$protected=[Security.Cryptography.ProtectedData]::Protect($clear,[Text.Encoding]::UTF8.GetBytes('niguang-runtime-v1'),[Security.Cryptography.DataProtectionScope]::LocalMachine)}finally{[Array]::Clear($clear,0,$clear.Length);$raw=$null;$credentials=$null}
  # Restrict before writing. Never place a plaintext credential in the package.
  $acl=New-Object Security.AccessControl.FileSecurity
  $acl.SetAccessRuleProtection($true,$false)
  foreach($sid in @('S-1-5-18','S-1-5-32-544')){$identity=New-Object Security.Principal.SecurityIdentifier($sid);$acl.AddAccessRule((New-Object Security.AccessControl.FileSystemAccessRule($identity,'FullControl','Allow')))}
  $changed=$true
  if(-not (Test-Path -LiteralPath $target)){$stream=[IO.File]::Create($target);$stream.Dispose()}
  Set-Acl -LiteralPath $target -AclObject $acl
  [IO.File]::WriteAllBytes($target,$protected);$changed=$true
 }
 if(-not (Test-Path -LiteralPath $target)){throw 'Select the existing local Sunshine private credentials file to configure runtime audio.'}
 if((Get-Service SunshineService).Status -eq 'Stopped'){Write-Output 'Runtime audio credentials protected; host is stopped, live API verification deferred until next connection.';return}
 $result=& $AgentPath audio-runtime-probe 2>&1
 if($LASTEXITCODE -ne 0){throw 'Read-only audio API verification failed. The stream was not restarted or changed.'}
 $probe=($result|Out-String)|ConvertFrom-Json
 if(-not $probe.available){throw 'The current Sunshine host does not expose the expected runtime API.'}
 Write-Output 'Runtime audio credentials protected; read-only API verified; current stream unchanged.'
}catch{
 if($changed){if($previous){[IO.File]::WriteAllBytes($target,$previous)}else{Remove-Item -LiteralPath $target -Force}}
 throw
}
