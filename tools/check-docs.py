"""Offline first-party documentation links and GitHub metadata checks. No deployment."""
from pathlib import Path
import json,re,urllib.parse

ROOT=Path(__file__).resolve().parents[1]

def check(root):
    root=root.resolve();failures=[];links=0;files=[]
    for folder in [root,root/'docs',root/'deployment',root/'.github']:
        files.extend(folder.glob('*.md') if folder==root else folder.rglob('*.md'))
    for path in sorted(set(files)):
        content=path.read_text(encoding='utf-8-sig')
        targets=re.findall(r'!?\[[^\]]*\]\(([^)]+)\)',content)
        targets+=re.findall(r'<img\b[^>]*\bsrc=[\"\']([^\"\']+)',content,re.I)
        for value in targets:
            value=value.strip().split(' "',1)[0].strip('<>')
            if not value or value.startswith('#') or urllib.parse.urlsplit(value).scheme:continue
            value=urllib.parse.unquote(value.split('#',1)[0].split('?',1)[0])
            target=(path.parent/value).resolve();links+=1
            if not target.is_relative_to(root) or not target.exists():
                failures.append({'file':path.relative_to(root).as_posix(),'category':'missing-or-outside-link','target':value})
    metadata=root/'.github/repository-metadata.json'
    if metadata.exists():
        info=json.loads(metadata.read_text(encoding='utf-8'));topics=info.get('topics',[])
        if not topics or len(topics)>20 or len(topics)!=len(set(topics)) or any(not re.fullmatch('[a-z0-9-]{1,50}',t) for t in topics):failures.append({'file':'.github/repository-metadata.json','category':'invalid-topics'})
    return {'passed':not failures,'markdown_files':len(set(files)),'local_links_checked':links,'findings':failures}

if __name__=='__main__':
    result=check(ROOT);print(json.dumps(result,ensure_ascii=True));raise SystemExit(not result['passed'])
