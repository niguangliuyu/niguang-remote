import importlib.util,io,tarfile,tempfile,unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
spec=importlib.util.spec_from_file_location('release_scan',ROOT/'tools/scan-release.py');m=importlib.util.module_from_spec(spec);spec.loader.exec_module(m)
class ReleaseScannerTests(unittest.TestCase):
    def test_upstream_license_directory_named_build_is_not_filtered(self):
        with tempfile.TemporaryDirectory() as d:
            root=Path(d);p=root/'third-party/licenses/component/upstream/go/src/cmd/vendor/golang.org/x/build/LICENSE'
            p.parent.mkdir(parents=True);p.write_text('upstream legal notice')
            self.assertTrue(m.eligible(p,root))
            generated=root/'android-integrated/app/build/output.apk';generated.parent.mkdir(parents=True);generated.write_bytes(b'generated')
            self.assertFalse(m.eligible(generated,root))
    def test_personal_path_and_certificate_are_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            r=Path(d);(r/'sample.txt').write_text('C:'+chr(92)+'Users'+chr(92)+'test-account'+chr(92)+'secret',encoding='utf8');(r/'server.pem').write_text('test fixture')
            result=m.scan(r)
            self.assertFalse(result['passed']);self.assertEqual({x['category'] for x in result['findings']},{'personal-path','runtime-or-private-file'})
    def test_nested_source_payload_is_checked(self):
        with tempfile.TemporaryDirectory() as d:
            r=Path(d)
            with tarfile.open(r/'source.tar.gz','w:gz') as t:
                data=b'SYNTHETIC-IDENTITY-TOKEN';info=tarfile.TarInfo('project/source.c');info.size=len(data);t.addfile(info,io.BytesIO(data))
            self.assertFalse(m.scan(r,['SYNTHETIC-IDENTITY-TOKEN'])['passed'])
    def test_upstream_crypto_hex_is_not_a_short_account_name(self):
        with tempfile.TemporaryDirectory() as d:
            r=Path(d);(r/'vendor').mkdir();p=r/'vendor/vector';p.write_text('abcd12345abcdef')
            self.assertTrue(m.scan(r,['d12345'])['passed'])
            p.write_text('account=d12345;');self.assertFalse(m.scan(r,['d12345'])['passed'])
    def test_documentation_address_is_safe_but_live_url_is_not(self):
        with tempfile.TemporaryDirectory() as d:
            r=Path(d);p=r/'config.txt';p.write_text('https://192.0.2.10:18443');self.assertTrue(m.scan(r)['passed'])
            p.write_text('https://'+'8.8.8.8'+':18443');self.assertFalse(m.scan(r)['passed'])
if __name__=='__main__':unittest.main()
