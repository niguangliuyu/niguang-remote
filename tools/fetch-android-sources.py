"""Fetch exact corresponding-source archives; preserve upstream fixtures/notices."""
from pathlib import Path
import hashlib,json,shutil,urllib.request
ROOT=Path(__file__).resolve().parents[1]
for lock,key,prefix in [('native-source-lock.json','sources',''),('android-source-lock.json','runtime_components',''),('go-module-source-lock.json','modules','go-modules/')]:
    for i in json.loads((ROOT/'third-party'/lock).read_text(encoding='utf8'))[key]:
        rel=i.get('source_file',prefix+i.get('file',''));target=ROOT/'third-party/corresponding-source'/rel
        expected=i.get('source_sha256',i.get('sha256'));url=i.get('source_url',i.get('url'))
        if target.is_file() and hashlib.sha256(target.read_bytes()).hexdigest()==expected:
            print('Verified',rel);continue
        if not url:raise SystemExit('Required locally generated archive missing: '+rel+'; obtain the matching corresponding-source ZIP from the same release')
        target.parent.mkdir(parents=True,exist_ok=True);temp=target.with_suffix(target.suffix+'.part')
        with urllib.request.urlopen(urllib.request.Request(url,headers={'User-Agent':'niguang-corresponding-source/1'}),timeout=45) as s,temp.open('wb') as o:shutil.copyfileobj(s,o)
        if hashlib.sha256(temp.read_bytes()).hexdigest()!=expected:raise SystemExit('Source checksum mismatch: '+rel)
        temp.replace(target);print('Prepared',rel)
