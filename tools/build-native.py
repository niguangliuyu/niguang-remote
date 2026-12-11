"""Build Android native libraries from locked source. No official APK extraction.
Requires Python 3.12+, NDK 28.2.13676358, CMake 3.31.6, Ninja and Go 1.24.3.
All tool installations are operator-owned. Work directory must be outside source.
"""
from pathlib import Path
import argparse,hashlib,json,os,shutil,subprocess,tarfile
from build_inputs import collect
ROOT=Path(__file__).resolve().parents[1]
ABIS={'arm64-v8a':('aarch64-linux-android','arm64',None),'armeabi-v7a':('armv7a-linux-androideabi','arm','7'),'x86_64':('x86_64-linux-android','amd64',None),'x86':('i686-linux-android','386',None)}
def run(args,**kw):subprocess.run(list(map(str,args)),check=True,**kw)
def unpack(archive,dest):
    if (dest/'.source-ready').exists():
        if (dest/'.source-ready').read_text()!=hashlib.sha256(archive.read_bytes()).hexdigest():raise ValueError('Stale source work directory; use a new work directory')
        return
    dest.mkdir(parents=True,exist_ok=True)
    with tarfile.open(archive) as t:
        for m in t:
            parts=Path(m.name).parts
            if not parts or '..' in parts or Path(m.name).is_absolute():raise ValueError('Unsafe source path')
            if not m.isfile():continue
            q=dest/Path(*parts[1:]);q.parent.mkdir(parents=True,exist_ok=True);q.write_bytes(t.extractfile(m).read())
    (dest/'.source-ready').write_text(hashlib.sha256(archive.read_bytes()).hexdigest())

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--work-dir',type=Path,required=True);p.add_argument('--ndk',type=Path,default=os.environ.get('ANDROID_NDK_HOME'));p.add_argument('--go-root',type=Path,default=os.environ.get('GOROOT'));p.add_argument('--cmake',default='cmake');p.add_argument('--ninja',default='ninja');p.add_argument('--abis',default=','.join(ABIS));p.add_argument('--jobs',type=int,default=2);p.add_argument('--output-root',type=Path);p.add_argument('--report',type=Path);a=p.parse_args()
    work=a.work_dir.resolve()
    if work==ROOT or ROOT in work.parents:raise SystemExit('Use a short work path outside the source tree')
    if not a.ndk or not a.go_root:raise SystemExit('Set --ndk and --go-root')
    ndk=a.ndk.resolve();go_root=a.go_root.resolve();work.mkdir(parents=True,exist_ok=True)
    build_inputs=collect(ROOT,'native')
    if '28.2.13676358' not in (ndk/'source.properties').read_text():raise SystemExit('Use the pinned NDK version')
    if 'go1.24.3' not in subprocess.check_output([str(go_root/'bin'/('go.exe' if os.name=='nt' else 'go')),'version'],text=True):raise SystemExit('Use the pinned Go 1.24.3 toolchain')
    sources=work/'sources'
    # Some Windows CMake/NDK combinations fail on non-ASCII source paths.
    # Build a byte-for-byte source mirror in the caller's short work directory.
    project=work/'project'
    for name in ['native','vendor/moonlight-android/app/src/main/jni/moonlight-core/moonlight-common-c','vendor/android-cpufeatures']:
        shutil.copytree(ROOT/name,project/name,dirs_exist_ok=True)
    core='vendor/moonlight-android/app/src/main/jni/moonlight-core'
    for f in (ROOT/core).iterdir():
        if f.is_file() and f.suffix in {'.c','.h'}:shutil.copyfile(f,project/core/f.name)
    lock=json.loads((ROOT/'third-party/native-source-lock.json').read_text(encoding='utf8'))
    for item in lock['sources']:
        archive=ROOT/'third-party/corresponding-source'/item['file']
        if hashlib.sha256(archive.read_bytes()).hexdigest()!=item['sha256']:raise SystemExit('Source hash mismatch: '+item['file'])
        if item['name'] in ['mbedtls','opus','wireguard-android']:unpack(archive,sources/item['name'])
    wg=sources/'wireguard-android/tunnel/tools/libwg-go'
    vendor=next((i for i in lock['sources'] if i['name']=='wireguard-go-vendor'),None)
    if vendor and not (wg/'vendor/modules.txt').exists():unpack(ROOT/'third-party/corresponding-source'/vendor['file'],wg/'vendor')
    # Dedicated copied toolchain: never patch an operator's shared installation.
    patched=work/'go-patched'
    if not (patched/'.boottime-ready').exists():
        shutil.copytree(go_root,patched,dirs_exist_ok=True)
        run(['git','apply','--check',wg/'goruntime-boottime-over-monotonic.diff'],cwd=patched)
        run(['git','apply',wg/'goruntime-boottime-over-monotonic.diff'],cwd=patched)
        (patched/'.boottime-ready').write_text('Go 1.24.3 + upstream Android CLOCK_BOOTTIME patch\n')
    go=patched/'bin'/('go.exe' if os.name=='nt' else 'go')
    env=os.environ.copy();env.update(GOROOT=str(patched),GOTOOLCHAIN='local',GOMAXPROCS=str(a.jobs),GOPROXY='https://proxy.golang.org',GOSUMDB='sum.golang.org')
    # Full module ZIPs are archived separately; the vendor tree makes rebuilds offline.
    if not (wg/'vendor/modules.txt').exists():run([go,'mod','vendor'],cwd=wg,env=env)
    output=a.output_root or ROOT/'android-integrated/app/src/main/jniLibs'
    host='windows-x86_64' if os.name=='nt' else 'linux-x86_64'
    llvm=ndk/'toolchains/llvm/prebuilt'/host/'bin';clang=llvm/('clang.exe' if os.name=='nt' else 'clang')
    records=[]
    for abi in a.abis.split(','):
        triple,arch,arm=ABIS[abi];dest=work/'artifacts'/abi;dest.mkdir(parents=True,exist_ok=True)
        build=work/'cmake'/abi
        run([a.cmake,'-S',project/'native','-B',build,'-G','Ninja','-DCMAKE_MAKE_PROGRAM='+a.ninja,'-DCMAKE_TOOLCHAIN_FILE='+str(ndk/'build/cmake/android.toolchain.cmake'),'-DANDROID_ABI='+abi,'-DANDROID_PLATFORM=android-26','-DANDROID_SUPPORT_FLEXIBLE_PAGE_SIZES=ON','-DCMAKE_BUILD_TYPE=Release','-DNATIVE_SOURCES='+str(sources),'-DNATIVE_OUTPUT='+str(dest)],cwd=work)
        run([a.cmake,'--build',build,'--target','moonlight-core','-j',a.jobs],cwd=work)
        goenv=env.copy();goenv.update(GOOS='android',GOARCH=arch,CGO_ENABLED='1',CC=str(clang)+' --target='+triple+'26',CGO_CFLAGS='-O2 -g0',CGO_LDFLAGS='-Wl,-soname=libwg-go.so -Wl,-z,max-page-size=16384 -Wl,--build-id=none')
        if arm:goenv['GOARM']=arm
        run([go,'build','-mod=vendor','-p',a.jobs,'-tags','linux','-ldflags=-s -w -X golang.zx2c4.com/wireguard/ipc.socketDirectory=/data/data/cn.niguang.launcher.opensource/cache/wireguard -buildid=','-trimpath','-buildvcs=false','-o',dest/'libwg-go.so','-buildmode','c-shared'],cwd=wg,env=goenv)
        (dest/'libwg-go.h').unlink(missing_ok=True)
        for lib in ['libmoonlight-core.so','libwg-go.so']:
            q=dest/lib;records.append({'abi':abi,'file':lib,'sha256':hashlib.sha256(q.read_bytes()).hexdigest(),'bytes':q.stat().st_size})
            (output/abi).mkdir(parents=True,exist_ok=True);shutil.copyfile(q,output/abi/lib)
        print('NATIVE_ABI_READY '+abi,flush=True)
    report={'schema':1,'built_from_source':True,'crypto':'Mbed TLS 3.6.8 / Apache-2.0','opus':'1.6.1','wireguard_android':'1.0.20260102','go':'1.24.3 + upstream CLOCK_BOOTTIME patch','android_api':26,'ndk':'28.2.13676358','libraries':records}
    if build_inputs!=collect(ROOT,'native'):raise SystemExit('Build inputs changed during compilation; rebuild before release')
    report['build_inputs']=build_inputs
    report_path=a.report or ROOT/'reports/native-build.json'
    report_path.parent.mkdir(parents=True,exist_ok=True);report_path.write_text(json.dumps(report,indent=2)+'\n',encoding='utf8')
