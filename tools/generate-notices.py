"""Reproduce the APK's offline notices from curated, hash-locked license texts."""
from pathlib import Path
import hashlib,html,json
ROOT=Path(__file__).resolve().parents[1]
L=ROOT/'third-party/licenses/android-release'
index=json.loads((ROOT/'third-party/license-index.json').read_text(encoding='utf8'))['components']
parts=['<!doctype html><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><style>body{background:#f6f7fb;color:#18212b;font:15px system-ui,sans-serif;margin:20px}h1{font-size:22px}details{background:white;border:1px solid #dde2ea;border-radius:12px;padding:12px;margin:10px 0}summary{color:#1558f6;font-weight:bold;cursor:pointer}pre{white-space:pre-wrap;overflow-wrap:anywhere;font-size:12px}p{line-height:1.6}</style>',(ROOT/'tools/license-intro.html').read_text(encoding='utf8').rstrip('\n')]
for item in index:
    parts.append('<details><summary>'+html.escape(item['component'])+'</summary>')
    for f in item['files']:
        p=ROOT/f['path']
        if hashlib.sha256(p.read_bytes()).hexdigest()!=f['sha256']:raise SystemExit('Notice hash mismatch: '+f['path'])
        parts.append('<h3>'+html.escape(p.relative_to(L).as_posix())+'</h3><pre>'+html.escape(p.read_text(encoding='utf8',errors='replace'))+'</pre>')
    parts.append('</details>')
target=ROOT/'android-integrated/app/src/main/assets/licenses/index.html';target.parent.mkdir(parents=True,exist_ok=True);target.write_text('\n'.join(parts),encoding='utf8')
print(json.dumps({'notice_components':len(index),'bytes':target.stat().st_size,'sha256':hashlib.sha256(target.read_bytes()).hexdigest()}))
