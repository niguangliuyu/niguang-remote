"""Retrieve and reproduce the filtered third-party snapshots from source-lock."""
from pathlib import Path
import gzip,hashlib,io,json,shutil,tarfile,tempfile,urllib.request
ROOT=Path(__file__).resolve().parents[1]
for item in json.loads((ROOT/'third-party/source-lock.json').read_text(encoding='utf8')):
    dest=ROOT/'third-party/sources'/item['file']
    if dest.exists() and hashlib.sha256(dest.read_bytes()).hexdigest()==item['sha256']:
        print('Verified',dest.name);continue
    with tempfile.TemporaryDirectory(prefix='niguang-upstream-') as directory:
        archive=Path(directory)/'download'
        req=urllib.request.Request(item['url'],headers={'User-Agent':'niguang-source/1'})
        with urllib.request.urlopen(req,timeout=45) as s,archive.open('wb') as out:shutil.copyfileobj(s,out)
        if hashlib.sha256(archive.read_bytes()).hexdigest()!=item['upstream_sha256']:raise SystemExit('Upstream hash mismatch: '+item['file'])
        excluded={e['path'] for e in item['excluded_files']}
        result=Path(directory)/'filtered.tar.gz'
        with tarfile.open(archive) as src,result.open('wb') as raw,gzip.GzipFile(fileobj=raw,mode='wb',mtime=0,filename='') as gz,tarfile.open(fileobj=gz,mode='w') as target:
            for m in src:
                if not m.isfile() or m.name in excluded:continue
                if Path(m.name).is_absolute() or '..' in Path(m.name).parts:raise SystemExit('Unsafe upstream path')
                data=src.extractfile(m).read();m.uid=m.gid=0;m.uname=m.gname='';m.pax_headers={};target.addfile(m,io.BytesIO(data))
        if hashlib.sha256(result.read_bytes()).hexdigest()!=item['sha256']:raise SystemExit('Filtered snapshot hash mismatch: '+item['file'])
        dest.parent.mkdir(parents=True,exist_ok=True);shutil.copyfile(result,dest)
        print('Prepared',dest.name)
