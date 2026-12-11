param([switch]$Offline,[switch]$Unsigned)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
if(-not $env:JAVA_HOME -or -not (Test-Path (Join-Path $env:JAVA_HOME 'bin\javac.exe'))){throw 'Set JAVA_HOME to JDK 17.'}
$sdk=if($env:ANDROID_HOME){$env:ANDROID_HOME}else{$env:ANDROID_SDK_ROOT}
if(-not $sdk -or -not (Test-Path (Join-Path $sdk 'platforms\android-36\android.jar'))){throw 'Install Android SDK 36 and build-tools 35.0.0, accept its licenses in Android Studio, then set ANDROID_HOME.'}
$sdkPath=$sdk.Replace('\','/')
[IO.File]::WriteAllText((Join-Path $root 'android-integrated\local.properties'),('sdk.dir='+$sdkPath+"`n"),(New-Object Text.UTF8Encoding($false)))
Push-Location $root
try{
    $arguments=@('-p','android-integrated',':app:assembleRelease','--console=plain','--no-daemon')
    if($Offline){$arguments+=@('--offline','-Pandroid.builder.sdkDownload=false')}
    & (Join-Path $root 'vendor\moonlight-android\gradlew.bat') @arguments
    if($LASTEXITCODE -ne 0){throw 'Android build failed'}
    if($Unsigned){Write-Output 'Unsigned APK: android-integrated/app/build/outputs/apk/release/app-release-unsigned.apk';return}
    if(-not $env:NIGUANG_KEYSTORE -or -not $env:NIGUANG_STORE_PASSWORD){throw 'Unsigned build complete. For your own signed APK set NIGUANG_KEYSTORE, NIGUANG_KEY_ALIAS and NIGUANG_STORE_PASSWORD; original signing keys are intentionally not in the backup.'}
    $alias=if($env:NIGUANG_KEY_ALIAS){$env:NIGUANG_KEY_ALIAS}else{'niguang'}
    New-Item -ItemType Directory -Path (Join-Path $root 'releases\android') -Force | Out-Null
    $signer=Join-Path $sdk 'build-tools\35.0.0\apksigner.bat'
    $aligner=Join-Path $sdk 'build-tools\35.0.0\zipalign.exe'
    $aligned=Join-Path $root 'android-integrated\app\build\outputs\apk\release\app-release-aligned.apk'
    & $aligner -f -P 16 4 (Join-Path $root 'android-integrated\app\build\outputs\apk\release\app-release-unsigned.apk') $aligned
    if($LASTEXITCODE -ne 0){throw 'APK alignment failed'}
    & $signer sign --ks $env:NIGUANG_KEYSTORE --ks-key-alias $alias --ks-pass env:NIGUANG_STORE_PASSWORD --out (Join-Path $root 'releases\android\niguang-public.apk') $aligned
    if($LASTEXITCODE -ne 0){throw 'APK signing failed'}
    & $signer verify --verbose (Join-Path $root 'releases\android\niguang-public.apk')
    if($LASTEXITCODE -ne 0){throw 'APK verification failed'}
    & $aligner -c -P 16 4 (Join-Path $root 'releases\android\niguang-public.apk')
    if($LASTEXITCODE -ne 0){throw 'Signed APK alignment verification failed'}
}finally{Pop-Location}
