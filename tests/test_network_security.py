"""Loopback-only TLS/HTTP regression tests. No deployment or remote PC calls."""
import importlib.util,json,os,secrets,shutil,socket,ssl,subprocess,tempfile,threading,time,unittest
from pathlib import Path
spec=importlib.util.spec_from_file_location('relay',Path(__file__).parents[1]/'server/relay.py')
relay=importlib.util.module_from_spec(spec);spec.loader.exec_module(relay)

class NetworkSecurity(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.temp=tempfile.TemporaryDirectory();root=Path(cls.temp.name);cls.root=root
        openssl=shutil.which('openssl') or str(Path(os.environ.get('ProgramFiles','/nonexistent'))/'Git/usr/bin/openssl.exe')
        subprocess.run([openssl,'req','-x509','-newkey','rsa:2048','-nodes','-days','1','-subj','/CN=localhost','-addext','subjectAltName=IP:127.0.0.1','-keyout',str(root/'test.key'),'-out',str(root/'test.crt')],check=True,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
        cls.context=ssl.create_default_context(cafile=str(root/'test.crt'))
    @classmethod
    def tearDownClass(cls):cls.temp.cleanup()
    def setUp(self):
        self.folder=tempfile.TemporaryDirectory();self.addCleanup(self.folder.cleanup);root=Path(self.folder.name)
        self.agent=secrets.token_urlsafe(32);self.phone=secrets.token_urlsafe(32)
        (root/'config.json').write_text(json.dumps({'agent_hash':relay.digest(self.agent),'device_id':'test-only'}))
        (root/'phones.json').write_text(json.dumps([{'hash':relay.digest(self.phone)}]))
        self.relay=relay.Relay(root);self.server=relay.Server(('127.0.0.1',0),self.relay)
        self.server.tls=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER);self.server.tls.minimum_version=ssl.TLSVersion.TLSv1_2
        self.server.tls.load_cert_chain(self.root/'test.crt',self.root/'test.key')
        self.thread=threading.Thread(target=self.server.serve_forever,daemon=True);self.thread.start()
    def tearDown(self):self.server.shutdown();self.server.server_close();self.thread.join(2)
    def request(self,path,body=b'',token=None,headers=(),method='POST'):
        with socket.create_connection(self.server.server_address,timeout=3) as raw:
            with self.context.wrap_socket(raw,server_hostname='127.0.0.1') as conn:
                lines=[method+' '+path+' HTTP/1.1','Host: localhost','Connection: close']
                if token is not None:lines.append('Authorization: Bearer '+token)
                if not any(h.lower().startswith('content-length:') for h in headers):lines.append('Content-Length: '+str(len(body)))
                conn.sendall(('\r\n'.join(lines+list(headers))+'\r\n\r\n').encode()+body)
                result=b''
                while True:
                    part=conn.recv(4096)
                    if not part:break
                    result+=part
                return int(result.split(b' ',2)[1]),result
    def test_role_separation_and_unauthorized_control(self):
        self.assertEqual(self.request('/phone/status',method='GET')[0],401)
        self.assertEqual(self.request('/agent/pair',b'{}',self.phone)[0],401)
        self.assertEqual(self.request('/phone/status',token=self.agent,method='GET')[0],401)
        self.assertEqual(self.request('/phone/status',token=self.phone,method='GET')[0],200)
    def test_json_and_http_framing_fail_closed(self):
        for payload,headers in [(b'[]',()),(b'{"Code":"12345678","Code":"00000000"}',()),(b'{}',('Content-Length: 2','Content-Length: 2')),(b'{}',('Transfer-Encoding: chunked',)),(b'{}',('Content-Length: -1',))]:
            with self.subTest(headers=headers,payload=payload):self.assertEqual(self.request('/pair',payload,headers=headers)[0],400)
        self.assertEqual(self.request('/phone/command',b'{}',self.phone,headers=('Content-Length: 8193',))[0],413)
        self.assertEqual(self.request('/phone/status',token=self.phone,headers=('Authorization: Bearer '+self.phone,),method='GET')[0],400)
    def test_one_use_pairing_and_code_shape(self):
        code=self.relay.open_pairing()['Code'];body=json.dumps({'Code':code}).encode()
        self.assertEqual(self.request('/pair',body)[0],200)
        self.assertEqual(self.request('/pair',body)[0],400)
        self.assertEqual(self.request('/pair',b'{"Code":12345678}')[0],400)
        self.assertEqual(self.request('/pair',b'{"Code":"12345678","Action":"execute"}')[0],400)
    def test_global_pairing_limit_covers_rotating_addresses(self):
        for i in range(32):
            with self.assertRaises(ValueError):self.relay.pair('00000000','test-'+str(i))
        self.assertEqual(len(self.relay.pair_global),32)
        with self.assertRaises(ValueError):self.relay.pair('00000000','another-address')
        self.assertEqual(len(self.relay.pair_global),32)
    def test_slow_tls_peer_does_not_block_health_or_authenticated_status(self):
        with socket.create_connection(self.server.server_address,timeout=3):
            start=time.monotonic()
            self.assertEqual(self.request('/health',method='GET')[0],200)
            self.assertEqual(self.request('/phone/status',token=self.phone,method='GET')[0],200)
            self.assertLess(time.monotonic()-start,2)
    def test_agent_result_and_vpn_payload_shapes(self):
        self.assertEqual(self.request('/agent/result',b'{"Result":[]}',self.agent)[0],400)
        self.assertEqual(self.request('/agent/poll',b'{"Status":null}',self.agent)[0],400)
        self.assertEqual(self.request('/phone/vpn',b'{"PublicKey":"x","Command":"reboot"}',self.phone)[0],400)

if __name__=='__main__':unittest.main()
