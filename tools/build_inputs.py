"""Relative-path build input receipts; no machine paths or deployment secrets."""
from pathlib import Path
import hashlib,json
def collect(root,kind):
    if kind=='native':
        dirs=['native','vendor/android-cpufeatures','vendor/moonlight-android/app/src/main/jni/moonlight-core/moonlight-common-c']
        files=['tools/build-native.py','tools/build_inputs.py','third-party/native-source-lock.json','third-party/go-module-source-lock.json']
        core=root/'vendor/moonlight-android/app/src/main/jni/moonlight-core'
        files += [p.relative_to(root).as_posix() for p in core.iterdir() if p.is_file() and p.suffix in {'.c','.h'}]
    else:
        dirs=['android/src','android-integrated/app/src/main','vendor/moonlight-android/app/src/main/java','vendor/moonlight-android/app/src/main/res','vendor/wireguard-android/tunnel/src/main/java']
        files=['android-integrated/app/build.gradle','android-integrated/build.gradle','android-integrated/settings.gradle','android-integrated/gradle.properties','android-integrated/wireguard-tunnel/build.gradle','vendor/wireguard-android/tunnel/src/main/AndroidManifest.xml','android-integrated/app/gradle.lockfile','android-integrated/wireguard-tunnel/gradle.lockfile']
    candidates={root/f for f in files if (root/f).is_file()}
    for d in dirs:
        candidates.update(p for p in (root/d).rglob('*') if p.is_file() and not any(x in {'.git','__pycache__','build','jniLibs'} for x in p.relative_to(root).parts))
    inputs=[{'path':p.relative_to(root).as_posix(),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()} for p in sorted(candidates)]
    fingerprint=hashlib.sha256('\n'.join(i['path']+':'+i['sha256'] for i in inputs).encode('utf8')).hexdigest()
    return {'schema':1,'kind':kind,'fingerprint':fingerprint,'inputs':inputs}
if __name__=='__main__':
    root=Path(__file__).resolve().parents[1]
    native=json.loads((root/'reports/native-build.json').read_text())
    if native.get('build_inputs')!=collect(root,'native'):raise SystemExit('Native source/build inputs changed. Rebuild native libraries before packaging APK.')
    (root/'reports/android-build-inputs.json').write_text(json.dumps(collect(root,'android'),indent=2)+'\n',encoding='utf8')
    print('Native source receipt verified; Android source receipt recorded.')
