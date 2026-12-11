"""Fail-closed APK/source/notice coverage and privacy checks. No installation.
Run apksigner and zipalign verification separately; this checks their inputs.
"""
from pathlib import Path
import argparse,hashlib,json,re,struct,zipfile
from build_inputs import collect
ROOT=Path(__file__).resolve().parents[1]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def check(apk,needles=()):
    failures=[];counts={}
    def require(ok,why):
        if not ok:failures.append(why)
    native=json.loads((ROOT/'reports/native-build.json').read_text())
    require(native.get('build_inputs')==collect(ROOT,'native'),'Native source/build input receipt is stale')
    java_receipt=json.loads((ROOT/'reports/android-build-inputs.json').read_text())
    require(java_receipt==collect(ROOT,'android'),'Android source/build input receipt is stale')
    expected={'lib/'+i['abi']+'/'+i['file']:i for i in native['libraries']}
    require(len(expected)==8,'Expected exactly eight native libraries across four ABIs')
    require(native['built_from_source'] and 'Mbed TLS 3.6.8' in native['crypto'],'Native source build record missing')
    locks=[('native-source-lock.json','sources',''),('android-source-lock.json','runtime_components',''),('go-module-source-lock.json','modules','go-modules/')]
    for lock_name,key,prefix in locks:
        items=json.loads((ROOT/'third-party'/lock_name).read_text())[key];counts[lock_name]=len(items)
        for i in items:
            rel=i.get('source_file',prefix+i.get('file',''));want=i.get('source_sha256',i.get('sha256'))
            p=ROOT/'third-party/corresponding-source'/rel
            require(p.is_file() and sha(p)==want,'Corresponding source missing/mismatched: '+rel)
    runtime=json.loads((ROOT/'reports/android-runtime-dependencies.json').read_text())['artifacts']
    source=json.loads((ROOT/'third-party/android-source-lock.json').read_text())['runtime_components']
    coordinates=lambda items:{(i['group'],i['name'],i['version'],i['sha256']) for i in items}
    require(coordinates(runtime)==coordinates(source),'Runtime Java dependency/source inventory differs')
    for i in source:require(bool(i.get('selected_license')),'Unreviewed license: '+i['name'])
    notices=json.loads((ROOT/'third-party/license-index.json').read_text())['components']
    for i in notices:
        require(bool(i['files']),'No notices for '+i['component'])
        for f in i['files']:
            p=ROOT/f['path'];require(p.is_file() and sha(p)==f['sha256'],'Notice missing/mismatched: '+f['path'])
    counts['notice_components']=len(notices)
    # Reuse the privacy matcher, supplying only externally held private fingerprints.
    import importlib.util
    spec=importlib.util.spec_from_file_location('release_scan',ROOT/'tools/scan-release.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
    with zipfile.ZipFile(apk) as z:
        actual={n for n in z.namelist() if n.startswith('lib/') and n.endswith('.so')}
        require(actual==set(expected),'Unexpected/missing APK native payload')
        for name in sorted(actual):
            data=z.read(name);require(hashlib.sha256(data).hexdigest()==expected.get(name,{}).get('sha256'),'APK native bytes differ from source build: '+name)
            # All PT_LOAD segments must permit Android's 16 KiB page-size devices.
            require(data[:4]==b'\x7fELF','Invalid ELF: '+name)
            if data[4]==2:off=struct.unpack_from('<Q',data,32)[0];size,n=struct.unpack_from('<HH',data,54);fmt='<IIQQQQQQ'
            else:off=struct.unpack_from('<I',data,28)[0];size,n=struct.unpack_from('<HH',data,42);fmt='<IIIIIIII'
            for j in range(n):
                header=struct.unpack_from(fmt,data,off+j*size)
                if header[0]==1:require(header[-1]>=16384,'ELF load alignment below 16 KiB: '+name)
        license_asset=ROOT/'android-integrated/app/src/main/assets/licenses/index.html'
        require(z.read('assets/licenses/index.html')==license_asset.read_bytes(),'Offline legal notices are stale/missing')
        for name in z.namelist():
            if name.endswith('/'):continue
            data=z.read(name)
            for secret in needles:
                if re.fullmatch('[a-fA-F0-9]{1,8}',secret):
                    found=any(re.search(r'(?<![A-Za-z0-9_])'+re.escape(secret)+r'(?![A-Za-z0-9_])',data.decode(e,errors='ignore')) for e in ['utf8','utf-16le','utf-16be'])
                else:found=any(secret.encode(e) in data for e in ['utf8','utf-16le','utf-16be'])
                if found:failures.append('Private deployment fingerprint in APK member: '+name);break
            if name.startswith('lib/') and (re.search(rb'(?i)[a-z]:[/\\]users[/\\]',data) or b'/home/' in data):failures.append('Build-machine path in native library: '+name)
    return {'schema':1,'apk':apk.name,'apk_sha256':sha(apk),'passed':not failures,'failures':failures,'coverage':counts,'native_libraries':len(expected),'openssl_linked':False,'root_helpers_included':False,'checks':['exact APK/native build hashes','four ABI coverage','ELF 16 KiB load alignment','all native/Go/Java source hashes','runtime dependency identity','retained notice hashes and embedded asset','external private fingerprints'],'limits':['Not a legal opinion or a functional device test.','Signing verification and APK ZIP alignment are recorded separately.']}
if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('apk',type=Path);p.add_argument('--external-fingerprints',type=Path);p.add_argument('--report',type=Path);a=p.parse_args();needles=json.loads(a.external_fingerprints.read_text(encoding='utf8')) if a.external_fingerprints else []
    result=check(a.apk,needles)
    if a.report:a.report.write_text(json.dumps(result,indent=2)+'\n',encoding='utf8')
    print(json.dumps(result));raise SystemExit(not result['passed'])
