using System;
using Niguang;
sealed class Fake : IBackend {
    public int Starts,Resumes,Suspends,Stops,SuspendLocks,StopLocks;
    public bool FailStart,FailSuspend;public string LastProfile;
    public void Prepare(Profile p){Starts++;LastProfile=p.Id;if(FailStart)throw new Exception("injected start failure");}
    public void Resume(Profile p){Resumes++;LastProfile=p.Id;}
    public void Suspend(bool lockSession){Suspends++;if(lockSession)SuspendLocks++;if(FailSuspend)throw new Exception("injected suspend failure");}
    public void Finish(bool lockSession){Stops++;if(lockSession)StopLocks++;}
}
static class Tests {
    static void Check(bool value,string name){if(!value)throw new Exception(name);}
    static void Rejected(Action action,string name){bool rejected=false;try{action();}catch(InvalidOperationException){rejected=true;}Check(rejected,name);}
    public static int Main(){
        var t=new DateTime(2026,12,2,0,0,0,DateTimeKind.Utc);
        Check(StreamGeometryEvidence.Read("[time]: Info: Desktop resolution [2560x1600] private text") == "stream geometry: kind=capture size=2560x1600","capture evidence extracts geometry only");
        Check(StreamGeometryEvidence.Read("Client requested stream resolution (clientViewport): 1652x1148") == "stream geometry: kind=client size=1652x1148","client geometry kept separate from capture geometry");
        Check(StreamGeometryEvidence.Read("Desktop resolution [999999x1600]")==null&&StreamGeometryEvidence.Read("ordinary user text 1652x1148")==null,"invalid or unrelated logs cannot become geometry evidence");
        var legacy=Json.Read<Settings>("{\"Profile\":\"balanced\"}");Check(legacy.BlackScreenOnRemote && legacy.LockOnEnd,"existing config must retain enabled privacy and lock defaults");
        var preferences=Json.Read<Settings>(Json.Write(new Settings{BlackScreenOnRemote=false,LockOnEnd=false}));Check(!preferences.BlackScreenOnRemote && !preferences.LockOnEnd,"disabled options must persist across serialization");
        Check(legacy.DisplayMode==DisplayModes.Extended,"existing settings keep extended mode");
        foreach(string mode in new[]{DisplayModes.Tablet,DisplayModes.Sync,DisplayModes.Extended}){
            Check(Json.Read<Settings>(Json.Write(new Settings{DisplayMode=mode})).DisplayMode==mode,"display mode persists");
            Check(DisplayModes.IndependentVirtual(true,mode),"black screen always uses private virtual display");
        }
        Check(!DisplayModes.IndependentVirtual(false,DisplayModes.Sync) && DisplayModes.IndependentVirtual(false,DisplayModes.Extended),"shared source in sync mode must not receive virtual-only DPI");
        Check(DisplayModes.IndependentVirtual(false,DisplayModes.Tablet),"tablet mode uses 125 percent scale even when physical screen is on");
        bool badMode=false;try{DisplayModes.Validate("../../shell");}catch(ArgumentException){badMode=true;}Check(badMode,"display mode allowlist");
        foreach(bool lockOnEnd in new[]{false,true}){
            var b=new Fake();var m=new SessionMachine(b,"balanced",60,lockOnEnd);
            m.Activate(t);m.Activate(t);Check(b.Starts==1,"activation idempotent");
            m.Stop();Check(b.StopLocks==(lockOnEnd?1:0),"manual phone cancel before iPad connects must obey lock preference");
            int locks=b.StopLocks;m.Activate(t);m.Tick(t.AddMinutes(5));Check(m.State=="idle" && b.StopLocks==locks,"unused activation timeout must not lock local user");
            m.Activate(t);m.Connected();m.Disconnected(t);Check(b.Suspends==1 && b.SuspendLocks==(lockOnEnd?1:0),"client disconnect follows lock preference");
            m.Disconnected(t.AddSeconds(1));Check(b.Suspends==1,"duplicate disconnect ignored");
            m.Tick(t.AddSeconds(59));Check(m.State=="reconnect","retain 60-second window");
            m.Connected();m.Tick(t.AddMinutes(2));Check(m.State=="connected" && b.Resumes==1,"reconnect resumes and cancels expiry");
            m.Disconnected(t.AddMinutes(2));m.Tick(t.AddMinutes(3));Check(m.State=="idle" && b.StopLocks==locks,"expiry must not relock a locally unlocked console");
            m.Activate(t);m.Connected();m.Disconnected(t);m.Stop();Check(b.StopLocks==locks,"phone end during grace must not lock twice");
            m.Activate(t);m.Connected();m.Stop();Check(b.StopLocks==locks+(lockOnEnd?1:0),"manual end during stream follows preference");
            locks=b.StopLocks;m.Activate(t);m.ObserveHost(false,t);m.ObserveHost(false,t.AddSeconds(1));Check(m.State=="ready","brief missing process tolerated");
            m.ObserveHost(true,t.AddSeconds(1));m.ObserveHost(false,t.AddSeconds(2));m.ObserveHost(false,t.AddSeconds(3));Check(m.State=="ready","available host resets debounce");
            m.ObserveHost(false,t.AddSeconds(4));Check(m.State=="idle" && b.StopLocks==locks,"startup/ready crash cleanup does not add lock");
            m.Activate(t);m.Connected();m.ObserveHost(false,t);m.ObserveHost(false,t.AddSeconds(2));Check(m.State=="idle" && b.StopLocks==locks+(lockOnEnd?1:0),"active host crash follows lock preference");
            locks=b.StopLocks;m.Activate(t);m.Connected();m.Disconnected(t);m.HostQuit();Check(m.State=="idle" && b.StopLocks==locks,"tray quit during grace restores without duplicate lock");
            int stops=b.Stops;m.HostQuit();Check(b.Stops==stops,"duplicate tray quit ignored");
            m.Activate(t);m.SetLockOnEnd(!lockOnEnd);Check(m.LockOnEnd!=lockOnEnd && m.State=="ready","lock policy is live without ending session");m.SetLockOnEnd(lockOnEnd);Rejected(()=>m.Select("sharp"),"cannot resize while active");m.Stop(false);
            m.SetLockOnEnd(!lockOnEnd);Check(m.LockOnEnd!=lockOnEnd,"lock setting changes in standby");
            locks=b.StopLocks;b.FailStart=true;try{m.Activate(t);}catch{}Check(m.State=="error" && b.StopLocks==locks,"startup failure rolls back without locking");
        }
        var cancelBackend=new Fake();var cancel=new SessionMachine(cancelBackend,"balanced",60,true);
        Check(!cancel.EndReconnectWait()&&cancelBackend.Stops==0,"wait-only cancellation ignores idle");cancel.Activate(t);Check(!cancel.EndReconnectWait()&&cancel.State=="ready","wait-only cancellation ignores ready");cancel.Connected();Check(!cancel.EndReconnectWait()&&cancel.State=="connected","wait-only cancellation preserves a resumed connection");cancel.Disconnected(t);int waitLocks=cancelBackend.StopLocks;Check(cancel.EndReconnectWait()&&cancel.State=="idle"&&cancelBackend.StopLocks==waitLocks,"manual wait cancellation restores without locking again");int waitStops=cancelBackend.Stops;cancel.Tick(t.AddSeconds(61));Check(cancelBackend.Stops==waitStops&&!cancel.EndReconnectWait(),"cancelled wait cannot restore twice at grace expiry");cancel.Activate(t);cancel.Connected();cancel.Disconnected(t);cancel.Connected();Check(!cancel.EndReconnectWait()&&cancel.State=="connected","queued wait cancellation cannot stop a newly reconnected stream");cancel.Stop(false);
        var explicitBackend=new Fake();var explicitEnd=new SessionMachine(explicitBackend,"balanced",60,true);explicitEnd.Activate(t);explicitEnd.Connected();explicitEnd.Stop();explicitEnd.Tick(t.AddSeconds(61));
        Check(explicitEnd.State=="idle"&&explicitBackend.Stops==1&&explicitBackend.Suspends==0,"explicit end bypasses reconnect grace and cannot restore again at 60 seconds");
        bool invalid=false;try{Profile.Get("../../shell");}catch(ArgumentException){invalid=true;}Check(invalid,"profile allowlist retained");
        var phoneBackend=new Fake();var phone=new SessionMachine(phoneBackend,"balanced",60,false);phone.ActivateMobile(t,1280,576);
        Check(phoneBackend.LastProfile=="mobile-1280x576" && phone.ProfileId=="balanced" && phone.Describe(t).StreamWidth==1280,"mobile geometry transient and tablet preset preserved");
        phone.Connected();Rejected(()=>phone.ActivateMobile(t,1280,576),"mobile cannot steal active stream");phone.Disconnected(t);phone.Connected();Check(phoneBackend.LastProfile=="mobile-1280x576","mobile reconnect retains its geometry");phone.Stop();phone.Activate(t);Check(phoneBackend.LastProfile=="balanced","normal activation after mobile restores tablet geometry");phone.Stop();
        foreach(string bad in new[]{"mobile-1441x576","mobile-9999x600","mobile-1280x100","mobile-1280x1400"}){bool rejected=false;try{Profile.Get(bad);}catch(ArgumentException){rejected=true;}Check(rejected,"mobile size bounds: "+bad);}
        var failingBackend=new Fake{FailSuspend=true};var failing=new SessionMachine(failingBackend,"balanced",60,false);failing.ActivateMobile(t,1280,608);failing.Connected();
        try{failing.Disconnected(t);}catch(Exception){}
        Check(failing.State=="error" && failingBackend.Stops==1 && failingBackend.StopLocks==0,"disconnect failure restores physical desktop without another lock");
        failing.Fault("follow-up timer fault");Check(failingBackend.Stops==1,"fault cleanup must not loop");
        Console.WriteLine("PASS: preference migration/persistence, both lock policies, manual ready cancel, disconnect, grace/no relock, reconnect, startup rollback, host watchdog, settings gating");return 0;
    }
}
