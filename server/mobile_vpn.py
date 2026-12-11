"""Privileged, local-only WireGuard peer registrar. Accepts public keys, never shell commands."""
import base64,json,os,re,socket,struct,subprocess
from pathlib import Path

ROOT=Path('/var/lib/niguang-vpn')
CONFIG=Path('/etc/wireguard/wg-remote.conf')
SOCKET=Path('/run/niguang-vpn/control.sock')
def validate(request):
    if not isinstance(request,dict) or set(request)!={'Owner','PublicKey'} or not isinstance(request['Owner'],str) or not re.fullmatch('[0-9a-f]{64}',request['Owner']):raise ValueError('Invalid owner')
    key=request['PublicKey']
    if not isinstance(key,str) or len(key)!=44 or len(base64.b64decode(key,validate=True))!=32:raise ValueError('Invalid public key')
    if base64.b64encode(base64.b64decode(key)).decode()!=key:raise ValueError('Non-canonical public key')
    if base64.b64decode(key)==bytes(32):raise ValueError('Zero public key')
    return request['Owner'],key
def save(path,data):
    temp=path.with_suffix(path.suffix+'.new');temp.write_text(data);os.chmod(temp,0o600);temp.replace(path)
def register(request):
    owner,key=validate(request);ROOT.mkdir(mode=0o700,exist_ok=True);stateFile=ROOT/'peers.json'
    state=json.loads(stateFile.read_text()) if stateFile.exists() else {}
    active=dict(line.split('\t',1) for line in subprocess.check_output(['wg','show','wg-remote','allowed-ips'],text=True).splitlines())
    if key in active and state.get(owner,{}).get('PublicKey')!=key:raise ValueError('Public key already assigned')
    if owner in state:
        entry=state[owner]
        if entry['PublicKey']!=key:raise ValueError('Device key changed; revoke old peer before registering again')
    else:
        if len(state)>=8:raise ValueError('Mobile peer limit reached')
        used={entry['Address'] for entry in state.values()}
        address=next((f'10.203.0.{n}' for n in range(4,12) if f'10.203.0.{n}' not in used and all(f'10.203.0.{n}/32' not in ips.split() for ips in active.values())),None)
        if not address:raise ValueError('No mobile address available')
        entry={'Address':address,'PublicKey':key};before=CONFIG.read_text();backup=ROOT/'wg-remote.before-mobile.conf'
        if not backup.exists():save(backup,before)
        addition='\n# niguang mobile peer '+owner[:12]+'\n[Peer]\nPublicKey = '+key+'\nAllowedIPs = '+address+'/32\n'
        try:
            save(CONFIG,before.rstrip()+'\n'+addition)
            subprocess.run(['wg','set','wg-remote','peer',key,'allowed-ips',address+'/32'],check=True,capture_output=True)
            state[owner]=entry;save(stateFile,json.dumps(state))
        except Exception:
            save(CONFIG,before)
            subprocess.run(['wg','set','wg-remote','peer',key,'remove'],capture_output=True)
            raise
    serverKey=subprocess.check_output(['wg','show','wg-remote','public-key'],text=True).strip()
    return {'Address':entry['Address']+'/32','ServerPublicKey':serverKey,'Endpoint':os.environ.get('NIGUANG_PUBLIC_HOST','192.0.2.10')+':51820','AllowedIPs':['10.203.0.2/32'],'MTU':1440,'PersistentKeepalive':25}
def main():
    import pwd
    user=pwd.getpwnam('niguang');SOCKET.parent.mkdir(exist_ok=True)
    if SOCKET.exists():SOCKET.unlink()
    with socket.socket(socket.AF_UNIX,socket.SOCK_STREAM) as listener:
        listener.bind(str(SOCKET));os.chown(SOCKET,0,user.pw_gid);os.chmod(SOCKET,0o660);listener.listen(8)
        while True:
            conn,_=listener.accept()
            with conn:
                conn.settimeout(5)
                try:
                    _,uid,_=struct.unpack('3i',conn.getsockopt(socket.SOL_SOCKET,socket.SO_PEERCRED,12))
                    if uid not in [0,user.pw_uid]:raise ValueError('Caller denied')
                    data=b''
                    while b'\n' not in data:
                        part=conn.recv(2048)
                        if not part:raise ValueError('Incomplete request')
                        data+=part
                        if len(data)>4096:raise ValueError('Request too large')
                    result={'Ok':True,'Config':register(json.loads(data))}
                except Exception:result={'Ok':False,'Message':'Mobile VPN registration failed'}
                try:conn.sendall(json.dumps(result).encode()+b'\n')
                except OSError:pass
if __name__=='__main__':main()
