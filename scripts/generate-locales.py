"""Build the shared, checked-in UI catalog; never call a translation service."""
from pathlib import Path
import argparse, ctypes, json, re, sys
ROOT=Path(__file__).resolve().parents[1]
DIR=ROOT/'assets/i18n'
LANGS=['en','fr','ja','de','es','ko','pt-BR']
def read():
    sources=json.loads((DIR/'source-strings.json').read_text(encoding='utf-8'))
    rows={}
    for line in (DIR/'translations.tsv').read_text(encoding='utf-8').splitlines():
        if not line or line.startswith('#'):continue
        if '=@' in line:
            index,target=map(int,line.split('=@'));rows[index]=target;continue
        fields=line.split('¦')
        if len(fields)!=8:raise ValueError(f'Expected 7 languages in row {fields[0]}, got {len(fields)-1}')
        index=int(fields[0])
        if index in rows:raise ValueError(f'Duplicate row {index}')
        rows[index]=[v.replace(r'\r','\r').replace(r'\n','\n') for v in fields[1:]]
    if set(rows)!=set(range(len(sources))):raise ValueError(f'Missing or extra rows: {set(range(len(sources)))^set(rows)}')
    def resolve(i,seen=()):
        if i in seen:raise ValueError('Cyclic translation alias')
        return resolve(rows[i],seen+(i,)) if isinstance(rows[i],int) else rows[i]
    result={code:{source:resolve(i)[n] for i,source in enumerate(sources)} for n,code in enumerate(LANGS)}
    result['zh-Hans']={s:s for s in sources}
    return sources,result
def traditional(s):
    # Build-time conversion only; no system settings or runtime dependency.
    api=ctypes.WinDLL('kernel32',use_last_error=True).LCMapStringEx
    api.argtypes=[ctypes.c_wchar_p,ctypes.c_uint,ctypes.c_wchar_p,ctypes.c_int,ctypes.c_wchar_p,ctypes.c_int,ctypes.c_void_p,ctypes.c_void_p,ctypes.c_void_p]
    size=len(s.encode('utf-16-le'))//2
    out=ctypes.create_unicode_buffer(size*2+8)
    count=api('zh-TW',0x04000000,s,size,out,len(out),None,None,None)
    if not count:raise ctypes.WinError(ctypes.get_last_error())
    return out[:count]
def main():
    parser=argparse.ArgumentParser();parser.add_argument('--check',action='store_true');args=parser.parse_args()
    sources,result=read();target=DIR/'ui-locales.json'
    if args.check:
        actual=json.loads(target.read_text(encoding='utf-8'))
        for lang,values in result.items():
            if actual.get(lang)!=values:raise ValueError(f'Stale catalog: {lang}')
        if set(actual.get('zh-Hant',{}))!=set(sources):raise ValueError('Incomplete Traditional Chinese')
    else:
        result['zh-Hant']={s:traditional(s) for s in sources}
        if result['zh-Hant']['语言']!='語言':raise ValueError('Traditional Chinese conversion check failed')
        target.write_text(json.dumps(result,ensure_ascii=False,separators=(',',':')),encoding='utf-8')
    print(f'PASS: {len(sources)} UI entries in 9 locales; all keys and aliases verified; no external translation requests')
if __name__=='__main__':main()
