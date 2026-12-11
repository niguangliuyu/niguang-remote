using System;
using System.IO;
using System.Collections.Generic;
using Niguang;
class AudioRouteTests {
    sealed class Devices:IAudioRouteDevices,IAudioMuteDevices {
        public string VirtualId{get{return "virtual";}}
        public string[] Roles={"headphones","speakers","headphones"};public int FailRole=-1;public bool MissingPhysical,NoPhysical;
        public string Default(int role){return Roles[role];}
        public bool Active(string id){return id!=null && (id=="virtual" || (!NoPhysical && !(MissingPhysical && id=="headphones")));}
        public string Fallback(int role){foreach(string id in Roles)if(id!="virtual" && Active(id))return id;return Active("speakers")?"speakers":null;}
        public void SetDefault(string id,int role){if(role==FailRole && id=="virtual")throw new Exception("injected role failure");Roles[role]=id;}
        public Dictionary<string,bool> Mutes=new Dictionary<string,bool>{{"headphones",false},{"speakers",true},{"virtual",false}};
        public string[] Outputs(){var ids=new List<string>();foreach(string id in Mutes.Keys)if(Active(id))ids.Add(id);return ids.ToArray();}
        public bool Muted(string id){return Mutes[id];}
        public void SetMuted(string id,bool muted){if(id=="virtual")throw new Exception("stream endpoint must never be muted");Mutes[id]=muted;}
    }
    static void Check(bool b,string message){if(!b)throw new Exception(message);}
    static int Main(){
        string directory=Path.Combine(Path.GetTempPath(),"niguang-audio-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(directory);string path=Path.Combine(directory,"snapshot.json");
        try{
            var d=new Devices();var session=new AudioRouteSession(d,path);
            session.Prepare();session.Prepare();Check(d.Roles[0]=="virtual","idempotent prepare");
            session.Restore(false);Check(d.Roles[0]=="headphones" && d.Roles[1]=="speakers" && File.Exists(path),"disconnect restores distinct original roles and retains reconnect snapshot");
            session.Prepare();session.Restore(true);Check(d.Roles[2]=="headphones" && !File.Exists(path),"reconnect and finish restore baseline");
            d.FailRole=1;bool failed=false;try{session.Prepare();}catch{failed=true;}Check(failed && d.Roles[0]=="headphones" && d.Roles[1]=="speakers","partial route failure restores changed roles");session.Restore(true);d.FailRole=-1;
            session.Prepare();d.Roles[0]="user-selected-speaker";session.Restore(true);Check(d.Roles[0]=="user-selected-speaker" && d.Roles[1]=="speakers","manual device selection is preserved");
            d.Roles[0]="headphones";session.Prepare();d.MissingPhysical=true;Check(session.Restore(true) && d.Roles[0]=="speakers" && !File.Exists(path),"unplugged baseline restores available speakers without blocking session end");
            d.Roles=new[]{"virtual","virtual","virtual"};session.Prepare();Check(session.Restore(true) && d.Roles[1]=="speakers","already virtual default after unplugging headphones can start and restore");
            d.MissingPhysical=false;d.Roles=new[]{"headphones","speakers","headphones"};session.Prepare();d.NoPhysical=true;Check(!session.Restore(true) && File.Exists(path),"no local devices defers restoration without failing");
            session.Prepare();Check(d.Roles[0]=="virtual","reconnect remains available with no local device");d.NoPhysical=false;Check(session.Restore(true) && d.Roles[0]=="headphones" && !File.Exists(path),"deferred restoration recovers preferred device when it returns");
            d.NoPhysical=true;d.Roles=new[]{"virtual","virtual","virtual"};session.Prepare();Check(!session.Restore(true),"fresh session can start with only virtual audio available");d.NoPhysical=false;Check(session.Restore(true),"fallback restores a newly available local output");
            d.Roles=new[]{"headphones","speakers","headphones"};session.SetLocalMuted(true);Check(d.Mutes["headphones"] && d.Mutes["speakers"] && !d.Mutes["virtual"],"local mute never silences stream endpoint");
            session.Prepare();session.Restore(false,false,true);Check(d.Roles[0]=="headphones" && d.Mutes["headphones"],"runtime physical route recovery retains mute protection and original mute states");
            session.SetLocalMuted(false);Check(!d.Mutes["speakers"],"runtime audible can unmute physical endpoints");session.Restore(true);Check(!d.Mutes["headphones"] && d.Mutes["speakers"],"end without auto mute restores distinct original mute states");
            session.SetLocalMuted(false);session.Prepare();session.Restore(true,true);Check(d.Roles[0]=="headphones" && d.Mutes["headphones"] && d.Mutes["speakers"] && !d.Mutes["virtual"] && !File.Exists(path),"end auto mute restores output but mutes only local endpoints");
            d.Mutes["headphones"]=false;session.SetLocalMuted(false);session.Prepare();session.Restore(false,true);Check(d.Mutes["headphones"],"disconnect end policy mutes during reconnect window");session.SetLocalMuted(false);session.Prepare();session.Restore(true,false);Check(!d.Mutes["headphones"],"disabling end mute after reconnect restores original baseline, not our prior auto mute");
            d.Mutes["headphones"]=false;session.SetLocalMuted(true);d.MissingPhysical=true;Check(!session.Restore(true) && File.Exists(path),"unplugged muted endpoint retains pending mute restoration");d.MissingPhysical=false;Check(session.Restore(true) && !d.Mutes["headphones"],"replug recovers original mute state");
            Check(!new Settings().MuteHostOnRemote && !Json.Read<Settings>("{}").MuteHostOnRemote,"legacy settings preserve existing audio behavior");
            Check(!new Settings().MuteAfterRemote && !Json.Read<Settings>("{}").MuteAfterRemote,"legacy end mute remains disabled");
            Console.WriteLine("PASS: audio roles, reconnect, partial failure rollback, manual choice, unplug fallback, virtual-default startup, no-local-device deferral/recovery, legacy defaults");return 0;
        }finally{if(File.Exists(path))File.Delete(path);Directory.Delete(directory);}
    }
}
