import json,shutil,subprocess,sys,tempfile,unittest
from pathlib import Path

ROOT=Path(__file__).resolve().parents[1]
class DeploymentTests(unittest.TestCase):
    def test_fresh_server_check_does_not_install(self):
        p=subprocess.run([sys.executable,str(ROOT/'deployment/server-bootstrap.py'),'--public-ip','203.0.113.10','--check'],capture_output=True,text=True)
        self.assertEqual(p.returncode,0,p.stderr);data=json.loads(p.stdout)
        self.assertEqual(data['ports'],{'udp':51820,'tcp':18443});self.assertIn('No changes',data['action'])
    def test_server_address_must_be_ipv4(self):
        p=subprocess.run([sys.executable,str(ROOT/'deployment/server-bootstrap.py'),'--public-ip','example;rm -rf','--check'],capture_output=True,text=True)
        self.assertNotEqual(p.returncode,0)
    def test_android_import_does_not_modify_source(self):
        import importlib.util,hashlib
        spec=importlib.util.spec_from_file_location('endpoint',ROOT/'deployment/configure-endpoint.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
        with tempfile.TemporaryDirectory() as directory:
            root=Path(directory);ca=root/'fixture.txt'
            # Synthetic public PEM bytes for hashing only; no TLS connection.
            ca.write_text('-----BEGIN CERTIFICATE-----\nZmFrZQ==\n-----END CERTIFICATE-----\n')
            from unittest.mock import patch,PropertyMock
            # Unit-only global-address policy override; never makes a network request.
            with patch.object(m.ipaddress.IPv4Address,'is_global',new_callable=PropertyMock,return_value=True):output=m.configure(root,'203.0.113.10',ca)
            config=json.loads(output.read_text())
            self.assertEqual(config['CertificateSha256'],hashlib.sha256(b'fake').hexdigest())
            self.assertEqual(config['PcHost'],'10.203.0.2')
            self.assertEqual(config['TunnelEndpoint'],'203.0.113.10:51820')
            self.assertFalse((root/'android').exists())
if __name__=='__main__':unittest.main()
