param([string]$OutputDirectory)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
if(-not $OutputDirectory){$OutputDirectory=Join-Path $env:TEMP ('niguang-pairing-ui-'+[Guid]::NewGuid().ToString('N'))}
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $root 'dist\Niguang.Agent.exe') -Destination (Join-Path $OutputDirectory 'Niguang.Agent.exe') -Force
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$sources=@('src\Launcher.Pairing.Ui.cs','src\Launcher.cs','src\Launcher.Ui.cs','src\Launcher.Display.Ui.cs','src\Launcher.Localization.cs','src\Ui.Widgets.cs','src\Localization.cs','src\Reconnect.Ui.cs','src\AudioMixer.Ui.cs','src\ComponentInfo.cs','src\Tray.cs','tests\GuardedTestProcess.cs','tests\PairingUiTests.cs') | ForEach-Object {Join-Path $root $_}
& $compiler /nologo /utf8output /nowarn:0436 /target:exe /platform:x64 /main:PairingUiTests "/out:$OutputDirectory\PairingUiTests.exe" "/win32manifest:$root\assets\niguang.manifest" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll "/r:$OutputDirectory\Niguang.Agent.exe" "/resource:$root\assets\i18n\ui-locales.json,Niguang.UiLocales" @sources
if($LASTEXITCODE -ne 0){throw 'Pairing UI test compilation failed'}
& (Join-Path $OutputDirectory 'PairingUiTests.exe')
if($LASTEXITCODE -ne 0){throw 'Pairing UI isolated worker failed; see pairing-ui.log'}
