"""Fresh Ubuntu/Debian server setup. No existing service/key is overwritten.
Run --check first; --apply explicitly installs packages and enables niguang.
Generated secrets stay in /root/niguang-bootstrap-private, never in this repo.
"""
import argparse,base64,hashlib,ipaddress,json,os,secrets,shutil,ssl,subprocess
from pathlib import Path

PROJECT=Path(__file__).resolve().parents[1]
def run(*args,**kwargs):return subprocess.run(args,check=True,**kwargs)
def private(path,text,owner=None):
    path.parent.mkdir(parents=True,exist_ok=True);path.write_text(text,encoding='utf8');path.chmod(0o600)
    if owner:os.chown(path,owner.pw_uid,owner.pw_gid)
def deployment_inventory(paths):
    existing=[];unchecked=[]
    for path in paths:
        try:path.lstat()  # A dangling symlink also blocks a fresh installation.
        except FileNotFoundError:continue
        except OSError:unchecked.append(str(path))
        else:existing.append(str(path))
    return existing,unchecked

def main():
    parser=argparse.ArgumentParser();parser.add_argument('--public-ip',required=True);parser.add_argument('--apply',action='store_true');parser.add_argument('--check',action='store_true');args=parser.parse_args()
    host=str(ipaddress.IPv4Address(args.public_ip))
    existing,unchecked=deployment_inventory([Path('/etc/wireguard/wg-remote.conf'),Path('/var/lib/niguang/config.json'),Path('/root/niguang-bootstrap-private')])
    if existing:raise SystemExit('Refusing to overwrite existing deployment: '+', '.join(existing))
    if not (PROJECT/'server/relay.py').is_file():raise SystemExit('Run from the complete project tree')
    if not args.apply:
        print(json.dumps({'check':'incomplete' if unchecked else 'ok','target':host,'ports':{'udp':51820,'tcp':18443},'privateOutput':'/root/niguang-bootstrap-private','uncheckedPaths':unchecked,'action':'No changes. Some deployment paths could not be inspected; rerun --check with sudo/root before reviewing --apply.' if unchecked else 'No changes. Pass --apply to install.'}));return
    if not hasattr(os,'geteuid') or os.geteuid()!=0:raise SystemExit('Run with sudo/root on Linux')
    if unchecked:raise SystemExit('Refusing to install: cannot inspect deployment paths: '+', '.join(unchecked))
    import pwd
    os.umask(0o077)
    run('apt-get','update');run('apt-get','install','-y','python3','wireguard-tools','openssl','qrencode')
    try:user=pwd.getpwnam('niguang')
    except KeyError:run('useradd','--system','--home','/var/lib/niguang','--shell','/usr/sbin/nologin','niguang');user=pwd.getpwnam('niguang')
    root=Path('/var/lib/niguang');root.mkdir(mode=0o700,exist_ok=True);os.chown(root,user.pw_uid,user.pw_gid)
    output=Path('/root/niguang-bootstrap-private');output.mkdir(mode=0o700)
    keys={}
    for name in ['server','windows','ipad']:
        key=subprocess.check_output(['wg','genkey'],text=True).strip()
        public=subprocess.check_output(['wg','pubkey'],input=key+'\n',text=True).strip();keys[name]=(key,public)
    shared={name:subprocess.check_output(['wg','genpsk'],text=True).strip() for name in ['windows','ipad']}
    wg='[Interface]\nAddress = 10.203.0.1/24\nListenPort = 51820\nMTU = 1440\nPrivateKey = '+keys['server'][0]+'\n'
    for name,last in [('windows',2),('ipad',3)]:
        wg+='\n[Peer]\nPublicKey = '+keys[name][1]+'\nPresharedKey = '+shared[name]+'\nAllowedIPs = 10.203.0.'+str(last)+'/32\n'
        route='10.203.0.0/24' if name=='windows' else '10.203.0.2/32'
        private(output/('remote-'+name+'.conf'),'[Interface]\nPrivateKey = '+keys[name][0]+'\nAddress = 10.203.0.'+str(last)+'/32\nMTU = 1440\n\n[Peer]\nPublicKey = '+keys['server'][1]+'\nPresharedKey = '+shared[name]+'\nAllowedIPs = '+route+'\nEndpoint = '+host+':51820\nPersistentKeepalive = 25\n')
    private(Path('/etc/wireguard/wg-remote.conf'),wg)
    run('openssl','req','-x509','-newkey','rsa:3072','-nodes','-days','825','-keyout',str(root/'server.key'),'-out',str(root/'server.crt'),'-subj','/CN=niguang-private-relay','-addext','subjectAltName=IP:'+host+',IP:10.203.0.1','-addext','basicConstraints=critical,CA:TRUE',stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
    for name in ['server.crt','server.key']:os.chown(root/name,user.pw_uid,user.pw_gid);(root/name).chmod(0o600)
    token=secrets.token_urlsafe(32);private(root/'config.json',json.dumps({'device_id':'niguang-pc','agent_hash':hashlib.sha256(token.encode()).hexdigest()}),user);private(root/'phones.json','[]',user)
    cert=(root/'server.crt').read_bytes();private(output/'server.crt',cert.decode())
    private(output/'agent-bootstrap.json',json.dumps({'Url':'https://'+host+':18443','DeviceId':'niguang-pc','Token':token,'CertificateSha256':hashlib.sha256(ssl.PEM_cert_to_DER_cert(cert.decode())).hexdigest()}))
    private(output/'android-deployment.json',json.dumps({'ControlUrl':'https://'+host+':18443','CertificateSha256':hashlib.sha256(ssl.PEM_cert_to_DER_cert(cert.decode())).hexdigest(),'PcHost':'10.203.0.2','TunnelEndpoint':host+':51820'}))
    opt=Path('/opt/niguang');opt.mkdir(mode=0o755,exist_ok=True);opt.chmod(0o755)
    for name in ['relay.py','mobile_vpn.py']:shutil.copy2(PROJECT/'server'/name,opt/name);(opt/name).chmod(0o644)
    for name in ['niguang-relay','niguang-mobile-vpn']:
        content=(PROJECT/'deployment/systemd'/(name+'.service')).read_text().replace('__PUBLIC_IPV4__',host)
        unit=Path('/etc/systemd/system')/(name+'.service');unit.write_text(content);unit.chmod(0o644)
    Path('/etc/sysctl.d/90-niguang-forward.conf').write_text('net.ipv4.ip_forward = 1\n');run('sysctl','-w','net.ipv4.ip_forward=1')
    run('qrencode','-r',str(output/'remote-ipad.conf'),'-o',str(output/'ipad-wireguard.png'))
    run('systemctl','daemon-reload')
    for name in ['wg-quick@wg-remote','niguang-mobile-vpn','niguang-relay']:run('systemctl','enable','--now',name)
    print('Installed. Fetch private bootstrap files securely from '+str(output)+'. Configure server/cloud firewall using docs/SERVER.md. Secrets were not printed.')
if __name__=='__main__':main()
