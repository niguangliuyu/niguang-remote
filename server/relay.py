"""Single-owner authenticated control relay. Video never enters this process."""
import argparse
from collections import OrderedDict, deque
import hashlib
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
import hmac
import json
import os
from pathlib import Path
import re
import secrets
import socket
import ssl
import threading
import time
from urllib.parse import urlsplit, parse_qs

ROOT=Path(os.environ.get('NIGUANG_DATA','/var/lib/niguang'))
def digest(value):return hashlib.sha256(value.encode()).hexdigest()
def write_json(path,value):
    tmp=path.with_suffix('.tmp');tmp.write_text(json.dumps(value));os.chmod(tmp,0o600);tmp.replace(path)

class Relay:
    def __init__(self,root):
        self.root=Path(root);self.config=json.loads((self.root/'config.json').read_text())
        self.condition=threading.Condition();self.commands=OrderedDict();self.queue=deque()
        self.last_poll=None;self.status=None;self.pair_attempts={};self.pair_global=deque();self.last_command={}
    def authorize(self,token,role):
        if not token or len(token)>256:return False
        value=digest(token)
        if role=='agent':return hmac.compare_digest(value,self.config['agent_hash'])
        phones=json.loads((self.root/'phones.json').read_text()) if (self.root/'phones.json').exists() else []
        return any(hmac.compare_digest(value,p['hash']) for p in phones)
    def open_pairing(self):
        with self.condition:
            code=str(secrets.randbelow(10**8)).zfill(8)
            write_json(self.root/'pairing.json',{'hash':digest(code),'expires':int(time.time())+900})
            return {'Code':code,'ExpiresIn':900}
    def pair(self,code,address):
        with self.condition:
            if not isinstance(code,str) or not re.fullmatch('[0-9]{8}',code):raise ValueError('Invalid pairing code')
            now=time.monotonic();attempts=self.pair_attempts.setdefault(address,deque())
            while self.pair_global and now-self.pair_global[0]>600:self.pair_global.popleft()
            while attempts and now-attempts[0]>600:attempts.popleft()
            if len(attempts)>=8 or len(self.pair_global)>=32:raise ValueError('配对尝试过多，请稍后重试')
            attempts.append(now);self.pair_global.append(now)
            if len(self.pair_attempts)>2048:self.pair_attempts={address:attempts}
            file=self.root/'pairing.json'
            if not file.exists():raise ValueError('配对未开放，请在电脑生成配对码')
            pair=json.loads(file.read_text())
            if pair['expires']<time.time() or not hmac.compare_digest(digest(code),pair['hash']):raise ValueError('配对码无效或已过期')
            token=secrets.token_urlsafe(32)
            phones=json.loads((self.root/'phones.json').read_text()) if (self.root/'phones.json').exists() else []
            if len(phones)>=8:raise ValueError('已达到设备数量限制')
            phones.append({'hash':digest(token),'created':int(time.time())});write_json(self.root/'phones.json',phones)
            file.unlink();return {'Token':token,'DeviceId':self.config['device_id']}
    def online(self):
        # The monotonic clock may start near zero; no heartbeat is not a timestamp.
        return self.last_poll is not None and 0<=time.monotonic()-self.last_poll<35
    def snapshot(self):
        return {'Online':self.online(),'Status':self.status,'DeviceId':self.config['device_id']}
    def command(self,data,token):
        command=data.get('Action');profile=data.get('Profile');rid=data.get('RequestId','')
        width=data.get('MobileWidth');height=data.get('MobileHeight')
        if command not in ['activate','activate_mobile','activate_adaptive','get_display_options','deactivate','set_profile','set_session_switch','get_audio_mixer','set_audio_mixer','desktop_control']:raise ValueError('不支持的操作')
        allowed={'Action','RequestId','Profile','MobileWidth','MobileHeight'}
        extra={}
        if command=='get_display_options':
            allowed={'Action','RequestId'}
        elif command=='activate_adaptive':
            allowed={'Action','RequestId','MobileWidth','MobileHeight'}
        elif command=='set_session_switch':
            allowed={'Action','RequestId','Switch','Enabled'}
            if data.get('Switch') not in ['black','lock','mute_host','mute_after','paged_desktop'] or type(data.get('Enabled')) is not bool:raise ValueError('无效的会话开关')
            extra={'Switch':data['Switch'],'Enabled':data['Enabled']}
        elif command=='desktop_control':
            allowed={'Action','RequestId','Switch','Enabled'}
            if data.get('Switch') not in ['show','client','desktop','windows']:raise ValueError('无效的桌面操作')
            if data['Switch']=='client' and type(data.get('Enabled')) is not bool:raise ValueError('缺少桌面入口状态')
            if data['Switch']!='client' and 'Enabled' in data:raise ValueError('返回桌面不接受入口状态')
            extra={'Switch':data['Switch']}
            if 'Enabled' in data:extra['Enabled']=data['Enabled']
        elif command in ['get_audio_mixer','set_audio_mixer']:
            allowed={'Action','RequestId','MixerOffset'};offset=data.get('MixerOffset',0)
            if type(offset) is not int or offset<0 or offset>4096 or offset%24:raise ValueError('无效的音量页码')
            extra={'MixerOffset':offset}
            if command=='set_audio_mixer':
                allowed|={'MixerKey','Volume','Muted'}
                if not isinstance(data.get('MixerKey'),str) or not re.fullmatch('[0-9a-f]{64}',data['MixerKey']):raise ValueError('无效的音量目标')
                if 'Volume' not in data and 'Muted' not in data:raise ValueError('缺少音量操作')
                if 'Volume' in data and (type(data['Volume']) is not int or not 0<=data['Volume']<=100):raise ValueError('无效音量')
                if 'Muted' in data and type(data['Muted']) is not bool:raise ValueError('无效静音状态')
                extra.update({k:data[k] for k in ['MixerKey','Volume','Muted'] if k in data})
        if set(data)-allowed:raise ValueError('操作包含不支持的参数')
        if command=='set_profile' and profile not in ['balanced','sharp','native']:raise ValueError('不支持的分辨率')
        if not re.fullmatch(r'[a-fA-F0-9-]{16,64}',rid):raise ValueError('无效的请求标识')
        if command=='activate_adaptive':
            if type(width) is not int or type(height) is not int or not (960<=width<=2560 and 608<=height<=1920 and width>=height and width%2==0 and height%2==0 and width*height<=4194304 and width<=height*3):raise ValueError('不支持的自动适配尺寸')
        elif command=='activate_mobile' and (width is not None or height is not None):
            if type(width) is not int or type(height) is not int or not (width==1280 and 544<=height<=848 and height%16==0):raise ValueError('不支持的手机显示尺寸')
        elif command=='activate_mobile':command='activate'
        with self.condition:
            self.prune()
            existing=self.commands.get(rid)
            if existing:
                if existing['owner']!=digest(token) or existing['Action']!=command or existing.get('Profile')!=profile or existing.get('MobileWidth')!=width or existing.get('MobileHeight')!=height or existing.get('extra',{})!=extra:raise ValueError('请求标识重复')
                return rid
            if data.get('Action') in ['activate_mobile','activate_adaptive'] and self.status and self.status.get('State')=='connected':raise ValueError('另一台设备正在远控，请先退出')
            if not self.online():raise ValueError('电脑离线；命令未保存，请在电脑联网后重新操作')
            owner=digest(token);previous=self.last_command.get(owner)
            # A visible mixer polls read-only snapshots. Those reads must not
            # consume the cooldown for the user's next actual adjustment.
            cooldown=0.15 if command in ['set_session_switch','set_audio_mixer','desktop_control'] else 0.5
            if command not in ['get_audio_mixer','get_display_options'] and previous is not None and time.monotonic()-previous<cooldown:raise ValueError('操作过于频繁')
            active=[x for x in self.commands.values() if x.get('result') is None]
            if active:raise ValueError('上一个操作仍在处理，请先刷新状态')
            if command not in ['get_audio_mixer','get_display_options']:self.last_command[owner]=time.monotonic()
            item={'RequestId':rid,'Action':command,'Profile':profile,'MobileWidth':width,'MobileHeight':height,'Expires':int(time.time())+30,'owner':owner,'created':time.monotonic(),'dispatched':False,'result':None,'extra':extra}
            self.commands[rid]=item;self.queue.append(rid);self.condition.notify_all();return rid
    def prune(self):
        for rid,item in list(self.commands.items()):
            if item['result'] is None and item['Expires']<time.time() and not item['dispatched']:
                item['result']={'Ok':False,'Message':'命令已过期，未执行'}
            if item['result'] is None and time.monotonic()-item['created']>90:
                item['result']={'Ok':False,'Message':'没有收到执行结果，请刷新电脑状态确认；不会自动重复执行'}
            if time.monotonic()-item['created']>600:self.commands.pop(rid,None)
        while len(self.commands)>256:self.commands.popitem(last=False)
    def result(self,rid,token,wait=0):
        with self.condition:
            item=self.commands.get(rid)
            if item is None or item['owner']!=digest(token):raise ValueError('请求不存在')
            self.condition.wait_for(lambda:item['result'] is not None,timeout=wait)
            return {'RequestId':rid,'Pending':item['result'] is None,'Result':item['result']}
    def poll(self,status):
        with self.condition:
            self.last_poll=time.monotonic();self.status=status;self.prune()
            desktop=status.get('DesktopControl') if isinstance(status,dict) else None
            observing=isinstance(desktop,dict) and status.get('State') in ['ready','connected']
            deadline=time.monotonic()+(0.75 if observing else 1.0)
            while True:
                while self.queue:
                    rid=self.queue.popleft();item=self.commands.get(rid)
                    if not item or item['result'] is not None:continue
                    if item['Expires']<time.time():item['result']={'Ok':False,'Message':'命令已过期，未执行'};continue
                    item['dispatched']=True
                    payload={k:item[k] for k in ['RequestId','Action','Profile','MobileWidth','MobileHeight','Expires']};payload.update(item.get('extra',{}));return {'Command':payload}
                remaining=deadline-time.monotonic()
                if remaining<=0:return {'Command':None}
                self.condition.wait(remaining)
    def complete(self,data):
        with self.condition:
            item=self.commands.get(data.get('RequestId'))
            if item is None or not item['dispatched']:raise ValueError('未知命令结果')
            if item['result'] is None:item['result']=data['Result']
            self.status=data['Result'];self.last_poll=time.monotonic();self.condition.notify_all()
            return {'Ok':True}

class Handler(BaseHTTPRequestHandler):
    server_version='niguang';sys_version='';protocol_version='HTTP/1.1'
    def log_message(self,*args):pass
    def setup(self):super().setup();self.connection.settimeout(5)
    def send(self,code,data):
        payload=json.dumps(data,ensure_ascii=False).encode()
        self.send_response(code);self.send_header('Content-Type','application/json; charset=utf-8');self.send_header('Content-Length',str(len(payload)));self.send_header('Cache-Control','no-store');self.send_header('Connection','close');self.end_headers();self.wfile.write(payload);self.close_connection=True
    def token(self):
        auth=self.headers.get('Authorization','');return auth[7:] if auth.startswith('Bearer ') else ''
    def handle_request(self):
        relay=self.server.relay;path=urlsplit(self.path)
        if self.command=='GET' and path.path=='/health':self.send(200,{'service':'niguang','version':'1.0.0'});return
        role='agent' if path.path.startswith('/agent/') else 'phone'
        if len(self.headers.get_all('Authorization',[]))>1:self.send(400,{'Message':'Invalid authorization framing'});return
        if path.path!='/pair' and not relay.authorize(self.token(),role):self.send(401,{'Message':'未授权'});return
        sizes=self.headers.get_all('Content-Length',[])
        if self.headers.get_all('Transfer-Encoding') or len(sizes)>1 or (sizes and not re.fullmatch('[0-9]{1,6}',sizes[0])):
            self.send(400,{'Message':'Invalid request framing'});return
        length=int(sizes[0]) if sizes else 0
        if length>8192 or length<0:self.send(413,{'Message':'请求过大'});return
        def unique(pairs):
            value={}
            for key,item in pairs:
                if key in value:raise ValueError('Duplicate JSON property')
                value[key]=item
            return value
        data=json.loads(self.rfile.read(length),object_pairs_hook=unique) if length else {}
        if not isinstance(data,dict):raise ValueError('Expected JSON object')
        self.connection.settimeout(35)
        if self.command=='POST' and path.path=='/pair':
            if set(data)!={'Code'}:raise ValueError('Invalid pairing fields')
            result=relay.pair(data['Code'],self.client_address[0])
        elif self.command=='GET' and path.path=='/phone/status':result=relay.snapshot()
        elif self.command=='POST' and path.path=='/phone/vpn':
            if set(data)!={'PublicKey'}:raise ValueError('Invalid VPN fields')
            with socket.socket(socket.AF_UNIX,socket.SOCK_STREAM) as helper:
                helper.settimeout(8);helper.connect('/run/niguang-vpn/control.sock')
                helper.sendall(json.dumps({'Owner':digest(self.token()),'PublicKey':data.get('PublicKey')}).encode()+b'\n')
                reply=b''
                while b'\n' not in reply:
                    part=helper.recv(4096)
                    if not part or len(reply)>8192:raise ValueError('VPN helper response invalid')
                    reply+=part
                value=json.loads(reply)
                if not value.get('Ok'):raise ValueError('VPN registration rejected')
                result=value['Config']
        elif self.command=='POST' and path.path=='/phone/command':
            rid=relay.command(data,self.token());result=relay.result(rid,self.token(),wait=25)
        elif self.command=='GET' and path.path=='/phone/result':result=relay.result(parse_qs(path.query).get('id',[''])[0],self.token())
        elif self.command=='POST' and path.path=='/agent/poll':
            if set(data)!={'Status'} or not isinstance(data['Status'],dict):raise ValueError('Invalid status')
            result=relay.poll(data['Status'])
        elif self.command=='POST' and path.path=='/agent/pair':
            if data:raise ValueError('Invalid pairing request')
            result=relay.open_pairing()
        elif self.command=='POST' and path.path=='/agent/result':
            if set(data)!={'RequestId','Result'} or not isinstance(data['RequestId'],str) or not isinstance(data['Result'],dict):raise ValueError('Invalid result')
            result=relay.complete(data)
        else:self.send(404,{'Message':'接口不存在'});return
        self.send(200,result)
    def do_GET(self):self.run_request()
    def do_POST(self):self.run_request()
    def run_request(self):
        try:self.handle_request()
        except (ValueError,KeyError,TypeError,RecursionError):
            try:self.send(400,{'Message':'请求无效、电脑离线或操作尚未完成，请刷新状态后重试'})
            except OSError:pass
        except (OSError,socket.timeout):pass
        except Exception:
            try:self.send(500,{'Message':'服务内部错误'})
            except OSError:pass

class Server(ThreadingHTTPServer):
    daemon_threads=True;request_queue_size=32
    def __init__(self,address,relay):
        self.slots=threading.BoundedSemaphore(32);self.relay=relay;super().__init__(address,Handler)
    def process_request(self,request,address):
        if not self.slots.acquire(blocking=False):request.close();return
        try:super().process_request(request,address)
        except Exception:self.slots.release();raise
    def process_request_thread(self,request,address):
        try:
            # Bound TLS work in the same worker slots as HTTP. A peer that never
            # sends ClientHello cannot block the main accept loop.
            request.settimeout(5)
            try:secure=self.tls.wrap_socket(request,server_side=True)
            except (OSError,ssl.SSLError):request.close();return
            super().process_request_thread(secure,address)
        finally:self.slots.release()
    def get_request(self):
        sock,address=self.socket.accept();sock.settimeout(5)
        return sock,address

if __name__=='__main__':
    parser=argparse.ArgumentParser();parser.add_argument('action',choices=['serve','pair']);args=parser.parse_args()
    if args.action=='pair':
        code=str(secrets.randbelow(10**8)).zfill(8);write_json(ROOT/'pairing.json',{'hash':digest(code),'expires':int(time.time())+900});print(json.dumps({'code':code,'expires_in':900}));raise SystemExit
    relay=Relay(ROOT);server=Server(('0.0.0.0',18443),relay)
    server.tls=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER);server.tls.minimum_version=ssl.TLSVersion.TLSv1_2
    server.tls.load_cert_chain(ROOT/'server.crt',ROOT/'server.key')
    print('niguang control relay listening on TLS port 18443',flush=True);server.serve_forever()
