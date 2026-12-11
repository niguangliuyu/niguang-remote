"""Package a checked source tree without build outputs, histories or private data."""
from pathlib import Path
import argparse,hashlib,importlib.util,json,zipfile
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('release_scan',ROOT/'tools/scan-release.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
p=argparse.ArgumentParser(description=__doc__);p.add_argument('--output-directory',type=Path,required=True);p.add_argument('--name',default='niguang-source-backup.zip');p.add_argument('--android-corresponding-source',action='store_true');a=p.parse_args()
if Path(a.name).name!=a.name or not a.name.endswith('.zip'):raise SystemExit('Use a ZIP filename only')
dest=a.output_directory.resolve()
if dest==ROOT or ROOT in dest.parents:raise SystemExit('Output directory must be outside the source tree')
if a.android_corresponding_source:
    for lock,key,prefix in [('native-source-lock.json','sources',''),('android-source-lock.json','runtime_components',''),('go-module-source-lock.json','modules','go-modules/')]:
        for item in json.loads((ROOT/'third-party'/lock).read_text(encoding='utf8'))[key]:
            rel=item.get('source_file',prefix+item.get('file',''));f=ROOT/'third-party/corresponding-source'/rel
            if not f.is_file() or hashlib.sha256(f.read_bytes()).hexdigest()!=item.get('source_sha256',item.get('sha256')):raise SystemExit('Required APK corresponding source missing/mismatched: '+rel)
result=m.scan(ROOT)
if not result['passed']:print(json.dumps(result));raise SystemExit('Source scan failed')
files=[f for f in sorted(ROOT.rglob('*')) if f.is_file() and m.eligible(f,ROOT) and f!=ROOT/'manifest.json']
if a.android_corresponding_source:files=[f for f in files if not f.relative_to(ROOT).as_posix().startswith('third-party/sources/') or f.name=='README.md']
selected={f.relative_to(ROOT).as_posix() for f in files}
legal_index=ROOT/'third-party/license-index.json'
if legal_index.is_file():
    for component in json.loads(legal_index.read_text(encoding='utf8'))['components']:
        for item in component['files']:
            if item['path'] not in selected:raise SystemExit('Packaging would omit a required legal notice: '+item['path'])
if a.android_corresponding_source:
    for name in ['native-build.json','android-build-inputs.json']:
        receipt=json.loads((ROOT/'reports'/name).read_text(encoding='utf8'));receipt=receipt.get('build_inputs',receipt)
        for item in receipt['inputs']:
            if item['path'] not in selected:raise SystemExit('Packaging would omit a recorded build input: '+item['path'])
manifest={'schema':1,'kind':'android-corresponding-source' if a.android_corresponding_source else 'sanitized-source-only','files':[{'path':f.relative_to(ROOT).as_posix(),'bytes':f.stat().st_size,'sha256':hashlib.sha256(f.read_bytes()).hexdigest()} for f in files]}
(ROOT/'manifest.json').write_text(json.dumps(manifest,indent=2)+'\n',encoding='utf8')
files.append(ROOT/'manifest.json');dest.mkdir(parents=True,exist_ok=True)
target=dest/a.name
with zipfile.ZipFile(target,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=6) as z:
    for f in files:
        info=zipfile.ZipInfo('niguang/'+f.relative_to(ROOT).as_posix(),date_time=(2026,12,10,0,0,0));info.compress_type=zipfile.ZIP_DEFLATED;info.external_attr=0o100644<<16;z.writestr(info,f.read_bytes())
with zipfile.ZipFile(target) as z:
    if z.testzip():raise SystemExit('Archive CRC verification failed')
    for item in manifest['files']:
        if hashlib.sha256(z.read('niguang/'+item['path'])).hexdigest()!=item['sha256']:raise SystemExit('Archive member mismatch')
digest=hashlib.sha256(target.read_bytes()).hexdigest();target.with_suffix('.zip.sha256').write_text(digest+'  '+target.name+'\n',encoding='ascii')
print(json.dumps({'file':target.name,'bytes':target.stat().st_size,'sha256':digest,'members':len(files),'crc_and_member_hashes_verified':True}))
