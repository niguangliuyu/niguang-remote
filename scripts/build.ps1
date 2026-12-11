$ErrorActionPreference='Stop'
$projectDir=Split-Path -Parent $PSScriptRoot
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$outputDir=Join-Path $projectDir 'dist'
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
$shared=@((Join-Path $projectDir 'src\Core.cs'),(Join-Path $projectDir 'src\Windows.cs'),(Join-Path $projectDir 'src\DesktopLayout.cs'),(Join-Path $projectDir 'src\Agent.cs'),(Join-Path $projectDir 'src\Relay.cs'),(Join-Path $projectDir 'src\Wallpaper.cs'),(Join-Path $projectDir 'src\DesktopIcons.cs'))
$shared+=Join-Path $projectDir 'src\DesktopControl.cs'
$shared+=Join-Path $projectDir 'src\SunshinePairing.cs'
$shared+=Join-Path $projectDir 'src\AdaptiveDisplay.cs'
$shared+=Join-Path $projectDir 'src\AdaptiveDisplayRuntime.cs'
$shared+=Join-Path $projectDir 'src\AudioRoute.cs'
$shared+=Join-Path $projectDir 'src\HostAudioRuntime.cs'
$shared+=Join-Path $projectDir 'src\AudioMixer.cs'
$shared+=Join-Path $projectDir 'src\RemoteMixer.cs'
$references=@('/r:System.Security.dll','/r:System.dll','/r:System.Core.dll','/r:System.ServiceProcess.dll','/r:System.Web.Extensions.dll','/r:System.Xml.dll','/r:System.Drawing.dll')
& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.Agent.exe" @references @shared
if($LASTEXITCODE -ne 0){throw 'Agent compilation failed'}
& $compiler /nologo /optimize+ /platform:x64 /target:winexe /main:Niguang.Launcher "/out:$outputDir\niguang.exe" "/win32manifest:$projectDir\assets\niguang.manifest" "/win32icon:$projectDir\assets\niguang.ico" "/resource:$projectDir\assets\niguang.ico,Niguang.AppIcon" "/resource:$projectDir\assets\i18n\ui-locales.json,Niguang.UiLocales" @references /r:System.Windows.Forms.dll /r:System.Drawing.dll @shared (Join-Path $projectDir 'src\Localization.cs') (Join-Path $projectDir 'src\Launcher.Localization.cs') (Join-Path $projectDir 'src\Reconnect.Ui.cs') (Join-Path $projectDir 'src\AudioMixer.Ui.cs') (Join-Path $projectDir 'src\Launcher.cs') (Join-Path $projectDir 'src\Launcher.Ui.cs') (Join-Path $projectDir 'src\Launcher.Pairing.Ui.cs') (Join-Path $projectDir 'src\Launcher.Display.Ui.cs') (Join-Path $projectDir 'src\Ui.Widgets.cs') (Join-Path $projectDir 'src\ComponentInfo.cs') (Join-Path $projectDir 'src\Tray.cs')
if($LASTEXITCODE -ne 0){throw 'Launcher compilation failed'}
& $compiler /nologo /optimize+ /platform:x64 /target:winexe /main:Niguang.WallpaperHost "/out:$outputDir\Niguang.Wallpaper.exe" "/win32manifest:$projectDir\assets\niguang.manifest" @references /r:System.Windows.Forms.dll (Join-Path $projectDir 'src\Core.cs') (Join-Path $projectDir 'src\AdaptiveDisplay.cs') (Join-Path $projectDir 'src\DesktopControl.cs') (Join-Path $projectDir 'src\Windows.cs') (Join-Path $projectDir 'src\DesktopLayout.cs') (Join-Path $projectDir 'src\WallpaperHost.cs') (Join-Path $projectDir 'src\AdaptiveDisplayRuntime.cs') (Join-Path $projectDir 'src\PagedDesktop.cs') (Join-Path $projectDir 'src\DesktopIconCache.cs') (Join-Path $projectDir 'src\AudioRoute.cs') (Join-Path $projectDir 'src\HostAudioRuntime.cs') (Join-Path $projectDir 'src\SunshinePairing.cs') (Join-Path $projectDir 'src\AudioMixer.cs') (Join-Path $projectDir 'src\RemoteMixer.cs') (Join-Path $projectDir 'src\DesktopIcons.cs') (Join-Path $projectDir 'src\Wallpaper.cs') (Join-Path $projectDir 'src\Agent.cs') (Join-Path $projectDir 'src\Relay.cs') (Join-Path $projectDir 'src\Localization.cs') "/resource:$projectDir\assets\i18n\ui-locales.json,Niguang.UiLocales"
if($LASTEXITCODE -ne 0){throw 'Wallpaper component compilation failed'}
Copy-Item -LiteralPath (Join-Path $outputDir 'niguang.exe') -Destination (Join-Path $outputDir 'niguang.Preview.exe') -Force
& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.Tests.exe" /r:System.Web.Extensions.dll (Join-Path $projectDir 'src\Core.cs') (Join-Path $projectDir 'src\AdaptiveDisplay.cs') (Join-Path $projectDir 'tests\StateTests.cs')
if($LASTEXITCODE -ne 0){throw 'Tests compilation failed'}
& (Join-Path $outputDir 'Niguang.Tests.exe')
if($LASTEXITCODE -ne 0){throw 'State tests failed'}
& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.VideoConfigurationTests.exe" /r:System.Web.Extensions.dll (Join-Path $projectDir 'src\Core.cs') (Join-Path $projectDir 'src\AdaptiveDisplay.cs') (Join-Path $projectDir 'tests\VideoConfigurationTests.cs')
if($LASTEXITCODE -ne 0){throw 'Video configuration tests compilation failed'}
& (Join-Path $outputDir 'Niguang.VideoConfigurationTests.exe')
if($LASTEXITCODE -ne 0){throw 'Video configuration tests failed'}
& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.PreferenceTests.exe" /r:System.dll /r:System.Core.dll /r:System.Security.dll "/r:$outputDir\Niguang.Agent.exe" (Join-Path $projectDir 'tests\PreferenceTests.cs')
if($LASTEXITCODE -ne 0){throw 'Preference tests compilation failed'}
& (Join-Path $outputDir 'Niguang.PreferenceTests.exe')
if($LASTEXITCODE -ne 0){throw 'Preference tests failed'}
& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.WallpaperTests.exe" /r:System.dll /r:System.Drawing.dll "/r:$outputDir\Niguang.Agent.exe" (Join-Path $projectDir 'tests\WallpaperAssetsTests.cs')
if($LASTEXITCODE -ne 0){throw 'Wallpaper test compilation failed'}
& (Join-Path $outputDir 'Niguang.WallpaperTests.exe')
if($LASTEXITCODE -ne 0){throw 'Wallpaper tests failed'}
& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.HostSwitchTests.exe" /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll "/r:$outputDir\Niguang.Agent.exe" (Join-Path $projectDir 'tests\HostSwitchTests.cs')
if($LASTEXITCODE -ne 0){throw 'Host switch tests compilation failed'}
& (Join-Path $outputDir 'Niguang.HostSwitchTests.exe')
if($LASTEXITCODE -ne 0){throw 'Host switch tests failed'}
& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.ControlPipeTests.exe" /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll "/r:$outputDir\Niguang.Agent.exe" (Join-Path $projectDir 'tests\ControlPipeTests.cs')
if($LASTEXITCODE -ne 0){throw 'Control pipe tests compilation failed'}
& (Join-Path $outputDir 'Niguang.ControlPipeTests.exe')
if($LASTEXITCODE -ne 0){throw 'Control pipe tests failed'}
Get-FileHash -LiteralPath (Join-Path $outputDir 'Niguang.Agent.exe'),(Join-Path $outputDir 'niguang.exe') -Algorithm SHA256 | Select-Object Path,Hash


& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.AudioRouteTests.exe" /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll "/r:$outputDir\Niguang.Agent.exe" (Join-Path $projectDir 'tests\AudioRouteTests.cs')
if($LASTEXITCODE -ne 0){throw 'Audio route test compilation failed'}
& (Join-Path $outputDir 'Niguang.AudioRouteTests.exe')
if($LASTEXITCODE -ne 0){throw 'Audio route tests failed'}

& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.HostAudioRuntimeTests.exe" /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll "/r:$outputDir\Niguang.Agent.exe" (Join-Path $projectDir 'tests\HostAudioRuntimeTests.cs')
if($LASTEXITCODE -ne 0){throw 'Host audio runtime test compilation failed'}
& (Join-Path $outputDir 'Niguang.HostAudioRuntimeTests.exe')
if($LASTEXITCODE -ne 0){throw 'Host audio runtime tests failed'}

& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.RemoteMixerTests.exe" /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll "/r:$outputDir\Niguang.Agent.exe" (Join-Path $projectDir 'tests\RemoteMixerTests.cs')
if($LASTEXITCODE -ne 0){throw 'Remote mixer test compilation failed'}
& (Join-Path $outputDir 'Niguang.RemoteMixerTests.exe')
if($LASTEXITCODE -ne 0){throw 'Remote mixer tests failed'}

& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.DesktopRecoveryTests.exe" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll "/r:$outputDir\Niguang.Agent.exe" (Join-Path $projectDir 'tests\DesktopRecoveryTests.cs')
if($LASTEXITCODE -ne 0){throw 'Desktop recovery test compilation failed'}
& (Join-Path $outputDir 'Niguang.DesktopRecoveryTests.exe')
if($LASTEXITCODE -ne 0){throw 'Desktop recovery tests failed'}

& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.DesktopControlTests.exe" /r:System.dll /r:System.Core.dll "/r:$outputDir\Niguang.Agent.exe" (Join-Path $projectDir 'tests\DesktopControlTests.cs')
if($LASTEXITCODE -ne 0){throw 'Desktop control test compilation failed'}
& (Join-Path $outputDir 'Niguang.DesktopControlTests.exe')
if($LASTEXITCODE -ne 0){throw 'Desktop control tests failed'}

& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.AdaptiveDisplayTests.exe" /r:System.dll /r:System.Core.dll "/r:$outputDir\Niguang.Agent.exe" (Join-Path $projectDir 'tests\AdaptiveDisplayTests.cs')
if($LASTEXITCODE -ne 0){throw 'Adaptive test compilation failed'}
& (Join-Path $outputDir 'Niguang.AdaptiveDisplayTests.exe')
if($LASTEXITCODE -ne 0){throw 'Adaptive display tests failed'}

& $compiler /nologo /optimize+ /platform:x64 /target:exe "/out:$outputDir\Niguang.SunshinePairingTests.exe" /r:System.dll /r:System.Core.dll /r:System.Web.Extensions.dll "/r:$outputDir\Niguang.Agent.exe" (Join-Path $projectDir 'tests\SunshinePairingTests.cs')
if($LASTEXITCODE -ne 0){throw 'Sunshine pairing tests compilation failed'}
& (Join-Path $outputDir 'Niguang.SunshinePairingTests.exe')
if($LASTEXITCODE -ne 0){throw 'Sunshine pairing tests failed'}
