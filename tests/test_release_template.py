import importlib.util,tempfile,unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
class ReleaseTemplateTests(unittest.TestCase):
    def test_checkout_is_disconnected(self):
        text=(ROOT/'android/src/cn/niguang/launcher/MobileDeployment.java').read_text(encoding='utf8')
        self.assertIn('getString("json","")',text)
        self.assertIn('if(json.isEmpty())throw',text)
        api=(ROOT/'android/src/cn/niguang/launcher/MobileApi.java').read_text(encoding='utf8')
        self.assertLess(api.index('MobileDeployment.load(context)'),api.index('openConnection()'))
        self.assertIn('RelayTrust.sockets',api)
    def test_documentation_address_cannot_become_live_configuration(self):
        spec=importlib.util.spec_from_file_location('configure',ROOT/'deployment/configure-endpoint.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
        with tempfile.TemporaryDirectory() as d:
            with self.assertRaises(ValueError):m.configure(Path(d),'192.0.2.10',Path(d)/'no-cert.pem')
            self.assertEqual(list(Path(d).iterdir()),[])
    def test_no_private_ca(self):
        self.assertFalse((ROOT/'android/res/raw/niguang_ca.pem').exists())
        self.assertFalse((ROOT/'android-integrated/app/src/main/res/raw/niguang_ca.pem').exists())
    def test_fresh_server_preflight(self):
        import subprocess,sys,json
        p=subprocess.run([sys.executable,str(ROOT/'deployment/server-bootstrap.py'),'--public-ip','192.0.2.10','--check'],capture_output=True,text=True)
        self.assertEqual(p.returncode,0,p.stderr);self.assertIn('No changes',json.loads(p.stdout)['action'])
if __name__=='__main__':unittest.main()
