import importlib.util
import json
from pathlib import Path
import secrets
import tempfile
import time
import unittest

spec=importlib.util.spec_from_file_location('relay',Path(__file__).parents[1]/'server/relay.py')
relay=importlib.util.module_from_spec(spec);spec.loader.exec_module(relay)
class Tests(unittest.TestCase):
    def test_lifecycle_heartbeat_without_auxiliary_ui(self):
        for state in ['idle','ready','connected','reconnect']:
            began=time.monotonic()
            self.assertIsNone(self.r.poll({'State':state})['Command'])
            self.assertLess(time.monotonic()-began,1.8)
        self.r.poll({'State':'reconnect','ReconnectRemaining':59})
        self.assertEqual(self.r.snapshot()['Status']['ReconnectRemaining'],59)

    def test_fifth_switch_allowlist_and_result_snapshot(self):
        self.r.last_poll=time.monotonic()
        rid=self.r.command({'Action':'set_session_switch','Switch':'paged_desktop','Enabled':True,'RequestId':'f'*32},self.phone)
        self.assertEqual(self.r.poll({'State':'connected'})['Command']['Switch'],'paged_desktop')
        self.r.complete({'RequestId':rid,'Result':{'Ok':True,'State':'connected','ForcePagedDesktop':True}})
        self.assertTrue(self.r.snapshot()['Status']['ForcePagedDesktop'])

    def test_desktop_control_scope_and_duplicate(self):
        self.r.last_poll=time.monotonic()
        body={'Action':'desktop_control','Switch':'show','RequestId':'d'*32}
        self.r.command(body,self.phone);self.r.command(body,self.phone)
        self.assertEqual(len(self.r.queue),1)
        sent=self.r.poll({'State':'connected'})['Command'];self.assertEqual(sent['Switch'],'show')
        self.assertNotIn('Profile', {k:v for k,v in sent.items() if v is not None})
    def test_desktop_control_rejects_paths_and_invalid_payload(self):
        self.r.last_poll=time.monotonic()
        for extra in [{'Switch':'execute'},{'Switch':'client'},{'Switch':'client','Enabled':'true'},{'Switch':'show','Enabled':True},{'Switch':'show','Path':'x.exe'}]:
            with self.assertRaises(ValueError):self.r.command({'Action':'desktop_control','RequestId':'e'*32,**extra},self.phone)
    def test_desktop_directions_and_live_observation(self):
        self.r.last_poll=time.monotonic()
        for i,mode in enumerate(['desktop','windows']):
            self.r.last_command.clear()
            rid=self.r.command({'Action':'desktop_control','Switch':mode,'RequestId':str(i)*32},self.phone)
            self.assertEqual(self.r.poll({'State':'connected'})['Command']['Switch'],mode)
            self.r.complete({'RequestId':rid,'Result':{'Ok':True,'State':'connected'}})
        started=time.monotonic()
        self.assertIsNone(self.r.poll({'State':'connected','DesktopControl':{'Mode':'none','Available':False}})['Command'])
        self.assertLess(time.monotonic()-started,2)

    def test_adaptive_bounds_readonly_and_duplicate(self):
        self.r.last_poll=time.monotonic()
        rid=self.r.command({'Action':'get_display_options','RequestId':'1'*32},self.phone)
        self.assertNotIn(relay.digest(self.phone),self.r.last_command)
        self.assertEqual(self.r.poll({'State':'idle'})['Command']['Action'],'get_display_options')
        self.r.complete({'RequestId':rid,'Result':{'Ok':True,'State':'idle'}})
        body={'Action':'activate_adaptive','MobileWidth':2560,'MobileHeight':1600,'RequestId':'2'*32}
        self.r.command(body,self.phone);self.r.command(body,self.phone)
        sent=self.r.poll({'State':'idle'})['Command'];self.assertEqual((sent['MobileWidth'],sent['MobileHeight']),(2560,1600))
        self.r.complete({'RequestId':'2'*32,'Result':{'Ok':True,'State':'ready'}})
        for w,h in [(True,608),(2560,1920),(2562,1600),(1280,592),(1280,609),(960,1920)]:
            with self.assertRaises(ValueError):self.r.command({'Action':'activate_adaptive','MobileWidth':w,'MobileHeight':h,'RequestId':'3'*32},self.phone)
        with self.assertRaises(ValueError):self.r.command({'Action':'get_display_options','RequestId':'4'*32,'Path':'x'},self.phone)

    def setUp(self):
        self.temp=tempfile.TemporaryDirectory();self.addCleanup(self.temp.cleanup);root=Path(self.temp.name)
        self.agent=secrets.token_urlsafe(32);self.phone=secrets.token_urlsafe(32)
        (root/'config.json').write_text(json.dumps({'agent_hash':relay.digest(self.agent),'device_id':'test'}))
        (root/'phones.json').write_text(json.dumps([{'hash':relay.digest(self.phone)}]));self.r=relay.Relay(root)
    def test_roles(self):
        self.assertTrue(self.r.authorize(self.agent,'agent'));self.assertFalse(self.r.authorize(self.phone,'agent'))
        self.assertTrue(self.r.authorize(self.phone,'phone'));self.assertFalse(self.r.authorize(self.agent,'phone'))
    def test_no_offline_queue(self):
        with self.assertRaises(ValueError):self.r.command({'Action':'activate','RequestId':'a'*32},self.phone)
        self.assertFalse(self.r.queue)
    def test_never_polled_is_offline_at_any_clock_origin(self):
        from unittest.mock import patch
        for now in [0.,0.1,10.,1000.]:
            with self.subTest(now=now),patch.object(relay.time,'monotonic',return_value=now):
                self.assertFalse(self.r.snapshot()['Online'])
                with self.assertRaisesRegex(ValueError,'电脑离线'):self.r.command({'Action':'activate','RequestId':'a'*32},self.phone)
                self.assertFalse(self.r.queue);self.assertFalse(self.r.commands)
    def test_heartbeat_at_zero_expires_at_exact_boundary(self):
        from unittest.mock import patch
        self.r.last_poll=0.
        for now,online in [(0.,True),(34.999,True),(35.,False)]:
            with self.subTest(now=now),patch.object(relay.time,'monotonic',return_value=now):
                self.assertIs(self.r.snapshot()['Online'],online)
        with patch.object(relay.time,'monotonic',return_value=35.):
            with self.assertRaisesRegex(ValueError,'电脑离线'):self.r.command({'Action':'activate','RequestId':'a'*32},self.phone)
        self.assertFalse(self.r.queue)
    def test_first_command_after_zero_time_heartbeat_is_accepted(self):
        from unittest.mock import patch
        self.r.last_poll=0.
        with patch.object(relay.time,'monotonic',return_value=0.):
            rid=self.r.command({'Action':'activate','RequestId':'a'*32},self.phone)
        self.assertEqual(rid,'a'*32);self.assertEqual(list(self.r.queue),[rid])
    def test_zero_time_mutation_still_enforces_cooldown(self):
        from unittest.mock import patch
        self.r.last_poll=0.
        with patch.object(relay.time,'monotonic',return_value=0.):
            rid=self.r.command({'Action':'activate','RequestId':'a'*32},self.phone)
            self.r.poll({'State':'idle'})
            self.r.complete({'RequestId':rid,'Result':{'Ok':True,'State':'ready'}})
        with patch.object(relay.time,'monotonic',return_value=0.1):
            with self.assertRaisesRegex(ValueError,'操作过于频繁'):self.r.command({'Action':'deactivate','RequestId':'b'*32},self.phone)
        with patch.object(relay.time,'monotonic',return_value=0.5):
            self.assertEqual(self.r.command({'Action':'deactivate','RequestId':'b'*32},self.phone),'b'*32)
    def test_delivery_and_duplicate(self):
        self.r.last_poll=time.monotonic();body={'Action':'activate','RequestId':'a'*32}
        self.r.command(body,self.phone);self.r.command(body,self.phone)
        self.assertEqual(len(self.r.queue),1)
        item=self.r.poll({'State':'idle'})['Command'];self.assertEqual(item['Action'],'activate')
        self.r.complete({'RequestId':item['RequestId'],'Result':{'Ok':True,'State':'ready'}})
        self.assertEqual(self.r.result(item['RequestId'],self.phone)['Result']['State'],'ready')
        with self.assertRaises(ValueError):self.r.result(item['RequestId'],'different-device')
    def test_expiry_and_allowlist(self):
        self.r.last_poll=time.monotonic()
        with self.assertRaises(ValueError):self.r.command({'Action':'execute','RequestId':'a'*32},self.phone)
        with self.assertRaises(ValueError):self.r.command({'Action':'set_profile','Profile':'../bad','RequestId':'a'*32},self.phone)
        self.r.command({'Action':'activate','RequestId':'a'*32},self.phone)
        self.r.commands['a'*32]['Expires']=time.time()-1;self.r.prune()
        self.assertFalse(self.r.result('a'*32,self.phone)['Pending'])
    def test_pair_once(self):
        relay.write_json(self.r.root/'pairing.json',{'hash':relay.digest('12345678'),'expires':time.time()+60})
        result=self.r.pair('12345678','local');self.assertTrue(self.r.authorize(result['Token'],'phone'))
        with self.assertRaises(ValueError):self.r.pair('12345678','local')
    def test_mobile_activation_rejects_active_stream(self):
        self.r.last_poll=time.monotonic();self.r.status={'State':'connected'}
        with self.assertRaises(ValueError):self.r.command({'Action':'activate_mobile','RequestId':'a'*32},self.phone)
        self.assertFalse(self.r.queue)
        self.r.status={'State':'idle'};self.r.command({'Action':'activate_mobile','RequestId':'b'*32},self.phone)
        self.assertEqual(self.r.poll({'State':'idle'})['Command']['Action'],'activate')
    def test_mobile_size_is_forwarded_and_validated(self):
        self.r.last_poll=time.monotonic();self.r.status={'State':'idle'}
        for width,height in [(1441,576),(1280,100),(True,576),(9999,600)]:
            with self.assertRaises(ValueError):self.r.command({'Action':'activate_mobile','RequestId':'a'*32,'MobileWidth':width,'MobileHeight':height},self.phone)
        body={'Action':'activate_mobile','RequestId':'c'*32,'MobileWidth':1280,'MobileHeight':576};self.r.command(body,self.phone)
        delivered=self.r.poll({'State':'idle'})['Command'];self.assertEqual(delivered['Action'],'activate_mobile');self.assertEqual(delivered['MobileWidth'],1280)
        self.r.status={'State':'connected'};self.assertEqual(self.r.command(body,self.phone),'c'*32)
    def test_single_switch_and_volume_contract(self):
        for key in ['black','lock','mute_host','mute_after']:
            self.r.last_poll=time.monotonic();self.r.last_command.clear()
            rid=secrets.token_hex(16);body={'Action':'set_session_switch','RequestId':rid,'Switch':key,'Enabled':False}
            self.r.command(body,self.phone);self.r.command(body,self.phone)
            changed=dict(body,Enabled=True)
            with self.assertRaises(ValueError):self.r.command(changed,self.phone)
            wire=self.r.poll({'State':'connected'})['Command'];self.assertEqual(wire['Switch'],key);self.assertIs(wire['Enabled'],False)
            self.r.complete({'RequestId':rid,'Result':{'Ok':True,'State':'connected'}})
        self.r.last_command.clear();rid=secrets.token_hex(16);body={'Action':'set_audio_mixer','RequestId':rid,'MixerKey':'a'*64,'Volume':20,'Muted':False,'MixerOffset':24}
        self.r.command(body,self.phone);wire=self.r.poll({'State':'connected'})['Command'];self.assertEqual(wire['Volume'],20);self.assertEqual(wire['MixerOffset'],24);self.assertIs(wire['Muted'],False)
    def test_remote_controls_reject_type_confusion_and_paths(self):
        self.r.last_poll=time.monotonic()
        samples=[{'Action':'set_session_switch','Switch':'black','Enabled':'false'}, {'Action':'set_session_switch','Switch':'execute','Enabled':True}, {'Action':'set_session_switch','Switch':'lock','Enabled':True,'Profile':'native'}, {'Action':'set_audio_mixer','MixerKey':'a'*64,'Volume':True}, {'Action':'set_audio_mixer','MixerKey':'a'*64,'Volume':101}, {'Action':'set_audio_mixer','MixerKey':'a'*64,'Muted':'true'}, {'Action':'set_audio_mixer','MixerKey':'C:/app.exe','Volume':10}, {'Action':'get_audio_mixer','MixerOffset':1}, {'Action':'get_audio_mixer','EndpointId':'arbitrary'}, {'Action':'get_audio_mixer','MixerOffset':True}]
        for sample in samples:
            with self.subTest(sample=sample),self.assertRaises(ValueError):self.r.command(dict(sample,RequestId=secrets.token_hex(16)),self.phone)
        self.assertFalse(self.r.queue)
    def test_mixer_poll_does_not_consume_mutation_cooldown(self):
        self.r.last_poll=time.monotonic();rid=secrets.token_hex(16)
        self.r.command({'Action':'get_audio_mixer','RequestId':rid},self.phone)
        self.r.poll({'State':'connected'});self.r.complete({'RequestId':rid,'Result':{'Ok':True,'State':'connected'}})
        self.assertFalse(self.r.last_command)
        self.r.command({'Action':'set_session_switch','RequestId':secrets.token_hex(16),'Switch':'mute_after','Enabled':True},self.phone)
if __name__=='__main__':unittest.main()
