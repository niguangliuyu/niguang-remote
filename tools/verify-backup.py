"""Verify source ZIP sidecar, manifest and every member without extracting it."""
import argparse,hashlib,json,zipfile
from pathlib import Path
p=argparse.ArgumentParser(description=__doc__);p.add_argument('archive',type=Path);a=p.parse_args()
expected=a.archive.with_suffix('.zip.sha256').read_text().split()[0]
if hashlib.sha256(a.archive.read_bytes()).hexdigest()!=expected:raise SystemExit('ZIP SHA-256 mismatch')
with zipfile.ZipFile(a.archive) as z:
    if z.testzip():raise SystemExit('CRC failure')
    if len(z.namelist())!=len(set(z.namelist())):raise SystemExit('Duplicate ZIP entries')
    for name in z.namelist():
        if Path(name).is_absolute() or '..' in Path(name).parts:raise SystemExit('Unsafe ZIP path')
    manifest=json.loads(z.read('niguang/manifest.json'))
    expected_names={'niguang/manifest.json'}|{'niguang/'+i['path'] for i in manifest['files']}
    if set(z.namelist())!=expected_names:raise SystemExit('Unexpected/missing archive members')
    for item in manifest['files']:
        data=z.read('niguang/'+item['path'])
        if len(data)!=item['bytes'] or hashlib.sha256(data).hexdigest()!=item['sha256']:raise SystemExit('File hash mismatch: '+item['path'])
print(json.dumps({'verified':True,'files':len(manifest['files']),'sha256':expected}))
