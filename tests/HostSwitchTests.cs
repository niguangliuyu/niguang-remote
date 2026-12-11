using System;
using System.IO;
using System.Collections.Generic;
using Niguang;
class HostSwitchTests {
 sealed class Fake:IBackend {
  public int Starts,Finishes,Locks,FailStarts;public bool FailFinish;public string LastProfile;
  public void Prepare(Profile p){Starts++;LastProfile=p.Id;if(FailStarts>0){FailStarts--;throw new Exception("target unavailable");}}
  public void Resume(Profile p){LastProfile=p.Id;}
  public void Suspend(bool locked){}
  public void Finish(bool locked){Finishes++;if(locked)Locks++;if(FailFinish)throw new Exception("cannot stop old host");}
 }
 static void Check(bool value,string name){if(!value)throw new Exception(name);}
 static Dictionary<string,object> Map(object value){return (Dictionary<string,object>)value;}
 static System.Collections.IList Array(object value){return (System.Collections.IList)value;}
 static void StateTests(){
  var now=DateTime.UtcNow;
  foreach(bool lockPolicy in new[]{false,true})foreach(string initial in new[]{"idle","ready","connected","reconnect"}){
   var b=new Fake();var m=new SessionMachine(b,"balanced",60,lockPolicy);string edition="original";
   if(initial!="idle")m.ActivateMobile(now,1280,608);if(initial=="connected" || initial=="reconnect")m.Connected();if(initial=="reconnect")m.Disconnected(now);
   int prior=b.Starts;m.SwitchHost(()=>edition="foundation",()=>edition="original",now);
   Check(edition=="foundation","new edition selected");Check(m.State==(initial=="idle"?"idle":"ready"),"switch does not pretend client stayed connected");
   Check(b.Starts==prior+(initial=="idle"?0:1),"only active sessions restart");Check(b.Locks==0,"switch never applies end-lock policy");
   if(initial!="idle"){Check(b.LastProfile=="mobile-1280x608","mobile geometry survives switching");Check(m.HostSwitchNeedsReconnect,"reconnect notice survives status polling");m.Connected();Check(!m.HostSwitchNeedsReconnect,"notice clears on actual reconnection");}
  }
  {
   var b=new Fake();var m=new SessionMachine(b,"sharp",60,true);m.Activate(now);m.Connected();string edition="original";b.FailStarts=1;bool failed=false;
   try{m.SwitchHost(()=>edition="foundation",()=>edition="original",now);}catch(InvalidOperationException){failed=true;}
   Check(failed && edition=="original" && m.State=="ready","failed target restores old edition and restarts it");Check(b.Locks==0 && b.LastProfile=="sharp","failure recovery preserves policy and geometry");
   Check(m.LastError.Contains("已恢复原方案") && m.HostSwitchNeedsReconnect,"fallback is visible and asks for reconnect");
  }
  {
   var b=new Fake();var m=new SessionMachine(b,"balanced",60,true);m.Activate(now);m.Connected();b.FailFinish=true;bool changed=false;
   try{m.SwitchHost(()=>changed=true,()=>{},now);}catch(InvalidOperationException){}
   Check(!changed && m.State=="error" && b.Locks==0,"failed stop never changes the service target");
  }
  bool invalid=false;try{HostEditions.Validate("../foundation");}catch(ArgumentException){invalid=true;}Check(invalid,"edition allowlist");
  var legacy=Json.Read<Settings>("{\"SunshineDirectory\":\"C:\\\\legacy\"}");Check(HostEditions.Current(legacy)=="original" && HostEditions.DirectoryFor(legacy,"original")==legacy.SunshineDirectory,"legacy config remains usable");
 }
 static void IdentityTests(){
  string root=Path.Combine(Path.GetTempPath(),"niguang-host-identity-"+Guid.NewGuid().ToString("N"));string from=Path.Combine(root,"from"),into=Path.Combine(root,"into");
  foreach(string p in new[]{from,into})Directory.CreateDirectory(Path.Combine(p,"config","credentials"));
  string source="{\"username\":\"owner\",\"salt\":\"test-salt\",\"password\":\"test-hash\",\"root\":{\"uniqueid\":\"same-host\",\"named_devices\":[{\"uuid\":\"peer-a\",\"name\":\"tablet\",\"cert\":\"TEST-CERT\",\"enabled\":false}]}}";
  string target="{\"targetSetting\":true,\"root\":{\"uniqueid\":\"other-host\",\"named_devices\":[{\"uuid\":\"peer-a\",\"editionPreference\":7},{\"uuid\":\"removed-peer\"}]}}";
  File.WriteAllText(Path.Combine(from,"config","sunshine_state.json"),source);File.WriteAllText(Path.Combine(into,"config","sunshine_state.json"),target);
  File.WriteAllText(Path.Combine(into,"config","sunshine.conf"),"encoder=target-specific");File.WriteAllText(Path.Combine(into,"config","apps.json"),"target-apps");
  File.WriteAllText(Path.Combine(from,"config","credentials","cacert.pem"),"TEST-HOST-CERT");File.WriteAllText(Path.Combine(from,"config","credentials","cakey.pem"),"TEST-HOST-KEY");
  SunshineIdentity.Synchronize(from,into);var result=Json.Read<Dictionary<string,object>>(File.ReadAllText(Path.Combine(into,"config","sunshine_state.json")));var state=Map(result["root"]);var peers=Array(state["named_devices"]);var peer=Map(peers[0]);
  Check((string)state["uniqueid"]=="same-host" && (string)result["username"]=="owner","host identity and admin account follow selected host");
  Check(peers.Count==1 && (int)peer["editionPreference"]==7 && !(bool)peer["enabled"],"removed or disabled peers stay revoked while edition metadata survives");
  Check(File.ReadAllText(Path.Combine(into,"config","credentials","cakey.pem"))=="TEST-HOST-KEY","host identity keys copied without regeneration");
  Check(File.ReadAllText(Path.Combine(into,"config","sunshine.conf"))=="encoder=target-specific" && File.ReadAllText(Path.Combine(into,"config","apps.json"))=="target-apps","per-edition config and applications isolated");
  Check(File.ReadAllText(Path.Combine(from,"config","sunshine_state.json"))==source,"source state stays intact");
  SunshineIdentity.Synchronize(into,into);
 }
 static int Main(){try{StateTests();IdentityTests();Console.WriteLine("PASS: idle/active/mobile switching, no-lock policy, failed-target recovery, failed-stop protection, identity and revocation sync, per-edition isolation");return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
