param([string]$OutputDirectory)
$ErrorActionPreference='Stop'
$projectDir=Split-Path -Parent $PSScriptRoot
if(-not $OutputDirectory){$OutputDirectory=Join-Path $env:TEMP ('niguang-wallpaper-safety-'+[Guid]::NewGuid().ToString('N'))}
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $projectDir 'dist\Niguang.Agent.exe') -Destination (Join-Path $OutputDirectory 'Niguang.Agent.exe')
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
& $compiler /nologo /target:exe /platform:x64 "/out:$OutputDirectory\WallpaperStartupTests.exe" /r:System.dll "/r:$OutputDirectory\Niguang.Agent.exe" (Join-Path $projectDir 'tests\WallpaperStartupTests.cs')
if($LASTEXITCODE -ne 0){throw 'Startup policy tests compilation failed'}
& (Join-Path $OutputDirectory 'WallpaperStartupTests.exe')
if($LASTEXITCODE -ne 0){throw 'Startup policy tests failed'}
& $compiler /nologo /utf8output /nowarn:0436 /target:exe /platform:x64 /main:WallpaperSafetyTests "/out:$OutputDirectory\WallpaperSafetyTests.exe" "/win32manifest:$projectDir\assets\niguang.manifest" /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll "/r:$OutputDirectory\Niguang.Agent.exe" (Join-Path $projectDir 'src\DesktopLayout.cs') (Join-Path $projectDir 'src\WallpaperHost.cs') (Join-Path $projectDir 'src\PagedDesktop.cs') (Join-Path $projectDir 'src\DesktopIconCache.cs') (Join-Path $projectDir 'src\Localization.cs') /r:System.Web.Extensions.dll "/resource:$projectDir\assets\i18n\ui-locales.json,Niguang.UiLocales" (Join-Path $projectDir 'tests\WallpaperSafetyTests.cs') (Join-Path $projectDir 'tests\GuardedTestProcess.cs')
if($LASTEXITCODE -ne 0){throw 'Wallpaper safety test compilation failed'}
& (Join-Path $OutputDirectory 'WallpaperSafetyTests.exe')
if($LASTEXITCODE -ne 0){throw 'Wallpaper safety tests failed'}
