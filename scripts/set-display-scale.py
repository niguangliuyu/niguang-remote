"""Set one active desktop source's scale; validates the Windows-reported range."""
import argparse
import ctypes as c
from ctypes import wintypes as w
import json
import struct

u=c.WinDLL('user32',use_last_error=True)
u.GetDisplayConfigBufferSizes.argtypes=[w.UINT,c.POINTER(w.UINT),c.POINTER(w.UINT)]
u.QueryDisplayConfig.argtypes=[w.UINT,c.POINTER(w.UINT),c.c_void_p,c.POINTER(w.UINT),c.c_void_p,c.c_void_p]
u.DisplayConfigGetDeviceInfo.argtypes=[c.c_void_p]
u.DisplayConfigSetDeviceInfo.argtypes=[c.c_void_p]
scales=[100,125,150,175,200,225,250,300,350,400,450,500]
def check(code):
    if code:raise OSError(code,'Display configuration API')
def sources():
    a=w.UINT();b=w.UINT();check(u.GetDisplayConfigBufferSizes(2,c.byref(a),c.byref(b)))
    paths=c.create_string_buffer(a.value*72);modes=c.create_string_buffer(b.value*64)
    check(u.QueryDisplayConfig(2,c.byref(a),paths,c.byref(b),modes,None))
    found={}
    for i in range(a.value):
        raw=bytes(paths)[i*72:(i+1)*72];source=raw[:12]
        target=c.create_string_buffer(420);struct.pack_into('II',target,0,2,420);target[8:20]=raw[20:32];check(u.DisplayConfigGetDeviceInfo(target))
        monitor=bytes(target)[164:420].decode('utf-16-le').split('\0')[0]
        q=c.create_string_buffer(32);struct.pack_into('iI',q,0,-3,32);q[8:20]=source;check(u.DisplayConfigGetDeviceInfo(q))
        lo,cur,hi=struct.unpack_from('iii',q,20);index=-lo+cur
        if not 0<=index<len(scales):raise RuntimeError('Unrecognized DPI steps')
        item=found.setdefault(source,{'monitors':[],'scale':scales[index],'minimum':lo,'maximum':hi,'recommended_index':-lo})
        item['monitors'].append(monitor)
    return found
if __name__=='__main__':
    p=argparse.ArgumentParser();p.add_argument('--percent',type=int,choices=scales);p.add_argument('--physical',action='store_true');args=p.parse_args()
    before=sources();print('BEFORE',json.dumps(list(before.values())))
    if args.percent:
        selected=[(s,x) for s,x in before.items() if not args.physical or any('CSO1612' in m.upper() for m in x['monitors'])]
        if len(selected)!=1:raise RuntimeError('Expected exactly one display source')
        s,x=selected[0];relative=scales.index(args.percent)-x['recommended_index']
        if not x['minimum']<=relative<=x['maximum']:raise RuntimeError('Requested scale is unsupported')
        packet=c.create_string_buffer(24);struct.pack_into('iI',packet,0,-4,24);packet[8:20]=s;struct.pack_into('i',packet,20,relative);check(u.DisplayConfigSetDeviceInfo(packet))
        print('AFTER',json.dumps(list(sources().values())))
