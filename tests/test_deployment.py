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
class DeploymentInventoryTests(unittest.TestCase):
    def setUp(self):
        import importlib.util
        spec=importlib.util.spec_from_file_location('bootstrap_inventory',ROOT/'deployment/server-bootstrap.py')
        self.bootstrap=importlib.util.module_from_spec(spec);spec.loader.exec_module(self.bootstrap)

    def test_inventory_preserves_existing_missing_and_unreadable_states(self):
        from unittest.mock import Mock
        existing=Mock();missing=Mock();unreadable=Mock()
        missing.lstat.side_effect=FileNotFoundError()
        unreadable.lstat.side_effect=PermissionError()
        found,unchecked=self.bootstrap.deployment_inventory([existing,missing,unreadable])
        self.assertEqual(found,[str(existing)]);self.assertEqual(unchecked,[str(unreadable)])

    def test_dangling_symlink_is_existing_deployment(self):
        from types import SimpleNamespace
        from unittest.mock import Mock
        link=SimpleNamespace(lstat=Mock(return_value=SimpleNamespace(st_mode=0o120777)))
        found,unchecked=self.bootstrap.deployment_inventory([link])
        self.assertEqual(found,[str(link)]);self.assertEqual(unchecked,[])

    def test_unprivileged_check_reports_incomplete_without_installing(self):
        import io
        from contextlib import redirect_stdout
        from unittest.mock import patch
        with patch.object(Path,'lstat',side_effect=PermissionError()),patch.object(sys,'argv',['bootstrap','--public-ip','192.0.2.10','--check']),patch.object(self.bootstrap,'run') as install,redirect_stdout(io.StringIO()) as output:
            self.bootstrap.main()
        report=json.loads(output.getvalue())
        self.assertEqual(report['check'],'incomplete');self.assertEqual(len(report['uncheckedPaths']),3)
        self.assertIn('No changes',report['action']);install.assert_not_called()

    def test_apply_refuses_unverified_paths_before_any_changes(self):
        from unittest.mock import patch
        with patch.object(Path,'lstat',side_effect=PermissionError()),patch.object(sys,'argv',['bootstrap','--public-ip','192.0.2.10','--apply']),patch.object(self.bootstrap.os,'geteuid',return_value=0,create=True),patch.object(self.bootstrap,'run') as install,patch.object(self.bootstrap.os,'umask') as change_mask:
            with self.assertRaisesRegex(SystemExit,'cannot inspect deployment paths'):self.bootstrap.main()
        install.assert_not_called();change_mask.assert_not_called()

    def test_existing_deployment_still_refuses_check_and_apply(self):
        from unittest.mock import patch
        for mode in ['--check','--apply']:
            with self.subTest(mode=mode),patch.object(self.bootstrap,'deployment_inventory',return_value=(['/var/lib/niguang/config.json'],[])),patch.object(sys,'argv',['bootstrap','--public-ip','192.0.2.10',mode]),patch.object(self.bootstrap,'run') as install:
                with self.assertRaisesRegex(SystemExit,'Refusing to overwrite'):self.bootstrap.main()
                install.assert_not_called()

if __name__=='__main__':unittest.main()
