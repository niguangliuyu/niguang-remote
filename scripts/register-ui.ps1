param([switch]$Remove)
$ErrorActionPreference='Stop'
$installedExe=Join-Path $env:ProgramFiles 'niguang\niguang.exe'
$runPath='Software\Microsoft\Windows\CurrentVersion\Run'
$runValue='"'+$installedExe+'" --tray'
$links=@((Join-Path ([Environment]::GetFolderPath('Desktop')) 'niguang的远控.lnk'),(Join-Path ([Environment]::GetFolderPath('Programs')) 'niguang的远控.lnk'))
$shell=New-Object -ComObject WScript.Shell
# Retire only our old shortcuts; never remove an unrelated link.
foreach($folder in @([Environment]::GetFolderPath('Desktop'),[Environment]::GetFolderPath('Programs'))){$old=Join-Path $folder 'niguang.lnk';if(Test-Path -LiteralPath $old){$shortcut=$shell.CreateShortcut($old);if($shortcut.TargetPath -eq $installedExe){Remove-Item -LiteralPath $old}}}
if($Remove){
    $runKey=[Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($runPath,$true)
    if($runKey){try{if($runKey.GetValue('niguang') -eq $runValue){$runKey.DeleteValue('niguang',$false)}}finally{$runKey.Dispose()}}
    foreach($linkPath in $links){if(Test-Path -LiteralPath $linkPath){$shortcut=$shell.CreateShortcut($linkPath);if($shortcut.TargetPath -eq $installedExe){Remove-Item -LiteralPath $linkPath}}}
    Write-Output 'Removed niguang user shortcuts and tray startup registration.'
    exit 0
}
if(-not (Test-Path -LiteralPath $installedExe)){throw 'Install niguang before registering the tray.'}
foreach($linkPath in $links){
    $shortcut=$shell.CreateShortcut($linkPath);$shortcut.TargetPath=$installedExe;$shortcut.Arguments='';$shortcut.WorkingDirectory=Split-Path -Parent $installedExe;$shortcut.IconLocation=$installedExe+',0';$shortcut.Description='niguang的远控';$shortcut.Save()
}
$runKey=[Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($runPath)
try{$runKey.SetValue('niguang',$runValue,[Microsoft.Win32.RegistryValueKind]::String)}finally{$runKey.Dispose()}
Write-Output 'Registered desktop/start-menu shortcuts and tray startup after sign-in.'
