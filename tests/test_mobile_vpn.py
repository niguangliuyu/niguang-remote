import base64,importlib.util,unittest,tempfile,json
from unittest.mock import patch,MagicMock
from pathlib import Path
spec=importlib.util.spec_from_file_location('mobile_vpn',Path(__file__).parents[1]/'server/mobile_vpn.py')
module=importlib.util.module_from_spec(spec);spec.loader.exec_module(module)
class Tests(unittest.TestCase):
    def test_valid_public_key(self):
        owner,key=module.validate({'Owner':'a'*64,'PublicKey':base64.b64encode(bytes(range(32))).decode()})
        self.assertEqual(owner,'a'*64);self.assertEqual(len(base64.b64decode(key)),32)
    def test_reject_arbitrary_fields_and_keys(self):
        for request in [{'Owner':'../../root','PublicKey':'x'},{'Owner':'a'*64,'PublicKey':'x'},{'Owner':'a'*64,'PublicKey':base64.b64encode(bytes(32)).decode()},{'Owner':'a'*64,'PublicKey':'A'*43+'=','Command':'reboot'}]:
            with self.assertRaises((ValueError,TypeError)):module.validate(request)
    def test_noncanonical_key_cannot_alias_another_peer(self):
        canonical=base64.b64encode(bytes(range(32))).decode()
        alphabet='ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789+/'
        changed=canonical[:-2]+alphabet[alphabet.index(canonical[-2])+1]+'='
        self.assertEqual(base64.b64decode(canonical),base64.b64decode(changed))
        with self.assertRaises(ValueError):module.validate({'Owner':'a'*64,'PublicKey':changed})
    def test_registration_persists_and_cannot_replace_identity(self):
        with tempfile.TemporaryDirectory() as folder:
            root=Path(folder);config=root/'wg.conf';config.write_text('[Interface]\nMTU = 1440\n')
            key=base64.b64encode(bytes(range(32))).decode();server=base64.b64encode(bytes(range(32,64))).decode()
            def query(args,**kwargs):return server+'\n' if args[-1]=='public-key' else ''
            with patch.object(module,'ROOT',root/'state'),patch.object(module,'CONFIG',config),patch.object(module.subprocess,'check_output',side_effect=query),patch.object(module.subprocess,'run') as command:
                request={'Owner':'a'*64,'PublicKey':key};result=module.register(request)
                self.assertEqual(result['Address'],'10.203.0.4/32');self.assertEqual(result['MTU'],1440);self.assertEqual(result['AllowedIPs'],['10.203.0.2/32'])
                self.assertIn('AllowedIPs = 10.203.0.4/32',config.read_text());self.assertIn('MTU = 1440',config.read_text())
                self.assertEqual(command.call_args.args[0],['wg','set','wg-remote','peer',key,'allowed-ips','10.203.0.4/32'])
                before=config.read_text();self.assertEqual(module.register(request),result);self.assertEqual(config.read_text(),before)
                with self.assertRaises(ValueError):module.register({'Owner':'a'*64,'PublicKey':server})
    def test_failed_wireguard_update_restores_config(self):
        with tempfile.TemporaryDirectory() as folder:
            root=Path(folder);config=root/'wg.conf';original='[Interface]\nMTU = 1440\n';config.write_text(original)
            key=base64.b64encode(bytes(range(32))).decode()
            with patch.object(module,'ROOT',root/'state'),patch.object(module,'CONFIG',config),patch.object(module.subprocess,'check_output',return_value=''),patch.object(module.subprocess,'run',side_effect=[RuntimeError('test'),MagicMock()]):
                with self.assertRaises(RuntimeError):module.register({'Owner':'a'*64,'PublicKey':key})
                self.assertEqual(config.read_text(),original);self.assertFalse((root/'state/peers.json').exists())
if __name__=='__main__':unittest.main()
