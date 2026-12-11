$ErrorActionPreference='Stop'
$projectDir=Split-Path -Parent $PSScriptRoot
$outputDir=Join-Path $projectDir 'dist'
New-Item -ItemType Directory -Path $outputDir -Force|Out-Null
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources=@('Core','Windows','DesktopLayout','Agent','Relay','Wallpaper','DesktopIcons','AudioRoute','HostAudioRuntime','RemoteMixer','Launcher','Launcher.Ui','Ui.Widgets','ComponentInfo','Tray','AudioMixer','AudioMixer.Ui')|ForEach-Object {Join-Path $projectDir ('src\'+$_+'.cs')}
& $compiler /nologo /optimize+ /platform:x64 /target:winexe /main:Niguang.Launcher "/out:$outputDir\niguang.exe" "/win32manifest:$projectDir\assets\niguang.manifest" "/win32icon:$projectDir\assets\niguang.ico" "/resource:$projectDir\assets\niguang.ico,Niguang.AppIcon" /r:System.Security.dll /r:System.dll /r:System.Core.dll /r:System.ServiceProcess.dll /r:System.Web.Extensions.dll /r:System.Xml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll @sources
if($LASTEXITCODE -ne 0){throw 'Launcher compilation failed'}
Copy-Item -LiteralPath (Join-Path $outputDir 'niguang.exe') -Destination (Join-Path $outputDir 'niguang.Preview.exe') -Force
Get-FileHash -LiteralPath (Join-Path $outputDir 'niguang.exe')
