"""Read-only source-release privacy checks. Prints paths/categories, never values.
Optional external fingerprints stay outside the public tree. Upstream attribution
is preserved. This check does not replace manual review or license compliance.
"""
import argparse,hashlib,io,json,re,tarfile,zipfile
from pathlib import Path
SKIP={'.git','.gradle','build','dist','__pycache__','releases','jniLibs'}
BAD_EXT={'.apk','.ipa','.exe','.dll','.msi','.a','.so','.pem','.crt','.key','.keystore','.jks','.p12','.pfx'}
PATH_RX=re.compile(r'(?i)(?:[A-Z]:[\\/](?:Users|app[\\/]wechat)[\\/]|'+'wxid'+chr(95)+'|xwechat'+chr(95)+'files)')
IP_RX=re.compile(r'(?<![\d.])(?:\d{1,3}\.){3}\d{1,3}(?![\d.])')
SAFE_IP_PREFIX=('127.','0.0.0.','192.0.2.','198.51.100.','203.0.113.','10.203.0.')

def eligible(p,root):
    parts=p.relative_to(root).parts
    # A source/license package may legitimately have a module named "build".
    # These are attributed legal texts, not generated application build output.
    if parts[:2]==('third-party','licenses'):return True
    return not any(x in SKIP for x in parts)

def scan(root,needles=()):
    issues=[];count=0;archives=0
    trusted={}
    for lock,key,prefix in [('native-source-lock.json','sources',''),('android-source-lock.json','runtime_components',''),('go-module-source-lock.json','modules','go-modules/')]:
        p=root/'third-party'/lock
        if p.exists():
            for i in json.loads(p.read_text(encoding='utf8'))[key]:
                name=i.get('source_file',prefix+i.get('file',''))
                trusted['third-party/corresponding-source/'+name]=i.get('source_sha256',i.get('sha256'))
    def check(label,data,upstream=False):
        nonlocal count
        count+=1
        for secret in needles:
            if not secret:continue
            if re.fullmatch('[a-fA-F0-9]{1,8}',secret):
                # Short hex-looking account names can occur by chance inside
                # upstream crypto test vectors. Match a complete identifier.
                found=any(re.search(r'(?<![A-Za-z0-9_])'+re.escape(secret)+r'(?![A-Za-z0-9_])',data.decode(e,errors='ignore')) for e in ['utf8','utf-16le','utf-16be'])
            else:found=any(secret.encode(e) in data for e in ['utf8','utf-16le','utf-16be'])
            if found:issues.append({'path':label,'category':'external-private-fingerprint'});break
        if upstream:return  # retain upstream names/emails/public test fixtures
        texts=[data.decode('utf8',errors='ignore')]
        if b'\x00' in data:texts.append(data.decode('utf-16le',errors='ignore'))
        for text in texts:
            if PATH_RX.search(text):issues.append({'path':label,'category':'personal-path'})
            for ip in IP_RX.findall(text):
                # Numeric dependency versions and GUID fragments are not addresses.
                if ip.startswith(SAFE_IP_PREFIX) or not re.search(r'(?:https?://|Endpoint[^\n]{0,15}|host[^\n]{0,15}|\bAddress[^\n]{0,15})'+re.escape(ip),text,re.I):continue
                issues.append({'path':label,'category':'non-example-network-address'});break
            if re.search(r'-----BEGIN (?:RSA |EC |OPENSSH )?PRIVATE KEY-----[\r\n]+[A-Za-z0-9+/=]{32}',text):issues.append({'path':label,'category':'embedded-private-key'})
            if 'CONFIGURED = true' in text and label.endswith('MobileDeployment.java'):issues.append({'path':label,'category':'configured-deployment'})
    for p in sorted(root.rglob('*')):
        if not p.is_file() or not eligible(p,root):continue
        rel=p.relative_to(root).as_posix();up=rel.startswith(('vendor/','third-party/licenses/'))
        if p.name in ['local.properties','settings.json'] or p.suffix.lower() in BAD_EXT:issues.append({'path':rel,'category':'runtime-or-private-file'})
        data=p.read_bytes()
        locked=rel in trusted
        if locked and hashlib.sha256(data).hexdigest()!=trusted[rel]:issues.append({'path':rel,'category':'upstream-source-lock-mismatch'});continue
        is_tar=p.name.endswith(('.tar.gz','.tar.bz2','.tar.xz'))
        is_zip=p.suffix.lower() in {'.zip','.jar'} and locked
        if is_tar or is_zip:
            archives+=1
            try:
                if is_tar:
                    with tarfile.open(fileobj=io.BytesIO(data),mode='r:*') as t:
                        for member in t:
                            q=Path(member.name)
                            if q.is_absolute() or '..' in q.parts:issues.append({'path':rel,'category':'unsafe-archive-path'});continue
                            if not member.isfile():continue
                            if q.suffix.lower() in BAD_EXT and not locked:issues.append({'path':rel+'!'+member.name,'category':'unexpected-binary-or-credential-fixture'})
                            check(rel+'!'+member.name,t.extractfile(member).read(),True)
                else:
                    with zipfile.ZipFile(io.BytesIO(data)) as z:
                        for member in z.namelist():
                            if member.endswith('/'):continue
                            if Path(member).is_absolute() or '..' in Path(member).parts:issues.append({'path':rel,'category':'unsafe-archive-path'});continue
                            check(rel+'!'+member,z.read(member),True)
            except (tarfile.TarError,zipfile.BadZipFile,EOFError):issues.append({'path':rel,'category':'invalid-source-archive'})
        else:check(rel,data,up)
    unique=list({(x['path'],x['category']):x for x in issues}.values())
    return {'schema':1,'scope':'release-eligible files and top-level tar/locked ZIP member content; build/runtime directories excluded','files_and_members_checked':count,'archives_opened':archives,'findings':unique,'passed':not unique,'limitations':['No scan guarantees absence of all sensitive information.','Original, hash-locked upstream source archives retain public test certificates/keys and tool fixtures; these are not deployment identities.','Upstream attribution is retained; external fingerprints are checked inside archive members.','This is not a legal opinion or a functional device test.']}

if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('root',nargs='?',type=Path,default=Path(__file__).resolve().parents[1]);p.add_argument('--external-fingerprints',type=Path);p.add_argument('--report',type=Path);a=p.parse_args()
    needles=json.loads(a.external_fingerprints.read_text(encoding='utf8')) if a.external_fingerprints else []
    result=scan(a.root.resolve(),needles)
    if a.report:a.report.write_text(json.dumps(result,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
    print(json.dumps(result,ensure_ascii=True));raise SystemExit(not result['passed'])
