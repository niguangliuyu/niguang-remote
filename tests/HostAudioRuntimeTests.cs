using System;
using System.Collections.Generic;
using Niguang;
static class HostAudioRuntimeTests {
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    sealed class Runtime:IHostAudioRuntime {
        public List<string> Events;public bool Fail;public int Active=1;
        public int SetPlayback(bool enabled){Events.Add("host:"+enabled);if(Fail){Fail=false;throw new Exception("injected audio error");}return Active;}
    }
    static int Main(){
        var events=new List<string>();var fake=new Runtime{Events=events};var live=new LiveAudioController(fake,m=>events.Add("local:"+m));
        Check(live.Apply(true,false) && String.Join(",",events)=="local:True,host:False","mute guards local output before capture switches");events.Clear();
        Check(live.Apply(false,true) && String.Join(",",events)=="host:True,local:False","audible switches capture before unmuting local output");events.Clear();
        fake.Fail=true;bool failed=false;try{live.Apply(true,false);}catch(InvalidOperationException){failed=true;}
        Check(failed && String.Join(",",events)=="local:True,host:False,host:True,local:False","runtime failure rolls audio back without touching video");events.Clear();fake.Active=0;
        Check(!live.Apply(true,false) && String.Join(",",events)=="local:True,host:False,local:False","no running stream rolls local guard back");
        int posts=0;bool host=false;var runtime=new FoundationHostAudioRuntime((route,body)=>{
            if(route=="/api/runtime/sessions")return Json.Read<Dictionary<string,object>>("{\"success\":true,\"sessions\":[{\"state\":\"RUNNING\",\"client_name\":\"phone\",\"host_audio\":"+(host?"true":"false")+"},{\"state\":\"RUNNING\",\"client_name\":\"phone\",\"host_audio\":"+(host?"true":"false")+"},{\"state\":\"STOPPING\"}]}");
            Check(route=="/api/runtime/audio","only audio endpoint may mutate");var request=Json.Read<Dictionary<string,object>>(Json.Write(body));Check(Convert.ToString(request["clientname"])=="phone" && Convert.ToBoolean(request["enabled"]),"correct runtime payload");posts++;return Json.Read<Dictionary<string,object>>("{\"success\":true}");
        });
        Check(runtime.SetPlayback(true)==2 && posts==1,"deduplicated active clients");host=true;Check(runtime.SetPlayback(true)==2 && posts==1,"matching state does not resend API");
        var empty=new FoundationHostAudioRuntime((r,b)=>Json.Read<Dictionary<string,object>>("{\"success\":true,\"sessions\":[]}"));Check(empty.SetPlayback(false)==0,"idle session has no mutation");
        var bad=new FoundationHostAudioRuntime((r,b)=>Json.Read<Dictionary<string,object>>("{\"success\":false}"));failed=false;try{bad.SetPlayback(false);}catch{failed=true;}Check(failed,"invalid runtime response rejected");
        string original="audio_sink = old\nvirtual_sink = other\nkeep = yes\n";string config=HostAudioConfiguration.ForSession(original,true,true,"virtual");
        Check(config.Contains("audio_sink = \r\n") && config.Contains("virtual_sink = virtual") && config.Contains("keep = yes") && !config.Contains("old"),"Foundation capture follows default while mute sink stays virtual");
        Check(HostAudioConfiguration.ForSession(original,false,false,"virtual")==original,"original audible configuration remains unchanged");Check(HostAudioConfiguration.ForSession(original,false,true,"virtual").Contains("audio_sink = virtual"),"original legacy muted capture retained");
        Console.WriteLine("PASS: live audio ordering, rollback, no-session safety, API payload/deduplication, bounded no-op, capture configuration");return 0;
    }
}
