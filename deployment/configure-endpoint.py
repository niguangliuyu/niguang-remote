"""Generate an app import file OUTSIDE the public tree; never edit source identities."""
import argparse,hashlib,ipaddress,json,ssl
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
def configure(root,host,ca):
    ip=ipaddress.IPv4Address(host)
    if not ip.is_global:raise ValueError('Supply your own globally routable IPv4 address')
    certificate=Path(ca).read_text(encoding='ascii')
    if 'PRIVATE KEY' in certificate or certificate.count('BEGIN CERTIFICATE')!=1:raise ValueError('Supply exactly one public relay leaf certificate')
    der=ssl.PEM_cert_to_DER_cert(certificate)
    target=Path(root)/'private/android-deployment.json'
    target.parent.mkdir(parents=True,exist_ok=True)
    target.write_text(json.dumps({'ControlUrl':'https://'+str(ip)+':18443','CertificateSha256':hashlib.sha256(der).hexdigest(),'PcHost':'10.203.0.2','TunnelEndpoint':str(ip)+':51820'},indent=2)+'\n',encoding='utf8')
    return target
if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__);p.add_argument('--public-ip',required=True);p.add_argument('--ca',required=True,type=Path);p.add_argument('--output-directory',required=True,type=Path);a=p.parse_args()
    output=a.output_directory.resolve()
    if output==ROOT or ROOT in output.parents:raise SystemExit('Choose an output directory outside the public source tree')
    configure(output,a.public_ip,a.ca)
    print('Deployment import file generated outside the public tree. Transfer privately; no source edits made.')
