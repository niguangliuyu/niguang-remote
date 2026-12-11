using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;

[assembly:System.Reflection.AssemblyVersion("1.0.0.0")]
[assembly:System.Reflection.AssemblyFileVersion("1.0.0.0")]
[assembly:System.Reflection.AssemblyInformationalVersion("1.0.0")]
[assembly:System.Reflection.AssemblyProduct("niguang Remote Control")]

namespace Niguang {
    public static class Json {
        public static string Write(object value) { return new JavaScriptSerializer{MaxJsonLength=32*1024*1024}.Serialize(value); }
        public static T Read<T>(string value) { return new JavaScriptSerializer{MaxJsonLength=32*1024*1024}.Deserialize<T>(value); }
        public static void Save(string path, object value) {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var temp = path + ".new";
            File.WriteAllText(temp, Write(value), new System.Text.UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(temp, path, null); else File.Move(temp, path);
        }
    }
    public sealed class Profile {
        public string Id { get; set; }
        public string Name { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public bool Adaptive{get{return Id!=null&&Id.StartsWith("adaptive-",StringComparison.Ordinal);}}
        public bool Mobile {get{return Adaptive||(Id!=null && Id.StartsWith("mobile-",StringComparison.Ordinal));}}
        public int DesktopScalePercent{get{return Mobile?100:125;}}
        public uint DesktopDpi{get{return (uint)(DesktopScalePercent*96/100);}}
        public override string ToString() { return Name; }
        public static readonly Profile[] All = {
            new Profile { Id="balanced", Name="均衡 · 1652 × 1148", Width=1652, Height=1148 },
            new Profile { Id="sharp", Name="清晰 · 1888 × 1312", Width=1888, Height=1312 },
            new Profile { Id="native", Name="原生 · 2360 × 1640", Width=2360, Height=1640 }
        };
        public static Profile Get(string id) {
            var p = All.FirstOrDefault(x => x.Id == id);
            if(p==null&&id!=null){var match=System.Text.RegularExpressions.Regex.Match(id,@"^adaptive-(\d{3,4})x(\d{3,4})$");if(match.Success){int width=Int32.Parse(match.Groups[1].Value),height=Int32.Parse(match.Groups[2].Value);if(AdaptiveDisplayPolicy.Valid(width,height))p=new Profile{Id=id,Name="Android · "+width+" × "+height,Width=width,Height=height};}}
            if(p==null && id!=null){var match=System.Text.RegularExpressions.Regex.Match(id,@"^mobile-(\d{4})x(\d{3,4})$");if(match.Success){int width=Int32.Parse(match.Groups[1].Value),height=Int32.Parse(match.Groups[2].Value);if(width==1280 && height>=544 && height<=848 && height%16==0)p=new Profile{Id=id,Name="手机 · "+width+" × "+height,Width=width,Height=height};}}
            if (p == null) throw new ArgumentException("未知分辨率预设");
            return p;
        }
    }
    public static class DisplayModes {
        public const string Sync="sync",Extended="extended",Tablet="tablet";
        public static string Validate(string value){if(value!=Sync && value!=Extended && value!=Tablet)throw new ArgumentException("显示模式应为 tablet、sync 或 extended");return value;}
        public static bool IndependentVirtual(bool blackScreen,string mode){Validate(mode);return blackScreen || mode!=Sync;}
        public static string Name(string mode){Validate(mode);return mode==Tablet?"适配 iPad":mode==Sync?"同步电脑":"扩展桌面";}
    }
    public static class HostEditions {
        public const string Original="original",Foundation="foundation";
        public static string Validate(string value){if(value!=Original && value!=Foundation)throw new ArgumentException("请选择原版或基地版 Sunshine");return value;}
        public static string Current(Settings settings){return Validate(settings.HostEdition??Original);}
        public static string Name(string value){return Validate(value)==Original?"原版 Sunshine":"基地版 Sunshine";}
        public static string DirectoryFor(Settings settings,string value){
            Validate(value);return value==Original?(String.IsNullOrWhiteSpace(settings.SunshineOriginalDirectory)?settings.SunshineDirectory:settings.SunshineOriginalDirectory):settings.SunshineFoundationDirectory;
        }
        public static bool Available(Settings settings,string value){var path=DirectoryFor(settings,value);return !String.IsNullOrWhiteSpace(path) && File.Exists(Path.Combine(path,"sunshine.exe")) && File.Exists(Path.Combine(path,"tools","sunshinesvc.exe")) && File.Exists(Path.Combine(path,"config","sunshine.conf"));}
    }
    public sealed class Settings {
        public string OwnerSid { get; set; }
        public string Profile { get; set; }
        public int ReconnectSeconds { get; set; }
        public bool TakeOverExisting { get; set; }
        public string SunshineDirectory { get; set; }
        public string SunshineOriginalDirectory {get;set;}
        public string SunshineFoundationDirectory {get;set;}
        public string HostEdition {get;set;}
        public RelaySettings Relay { get; set; }
        public bool BlackScreenOnRemote { get; set; }
        public bool LockOnEnd { get; set; }
        public string DisplayMode {get;set;}
        public bool WallpaperOnRemote {get;set;}
        public bool WallpaperPreview {get;set;}
        public bool MuteHostOnRemote {get;set;}
        public bool MuteAfterRemote {get;set;}
        public bool ForcePagedDesktop {get;set;}
        public string WallpaperName {get;set;}
        public Settings() {
            HostEdition=HostEditions.Original;Profile="balanced"; ReconnectSeconds=60;BlackScreenOnRemote=true;LockOnEnd=true;DisplayMode=DisplayModes.Extended;
            SunshineDirectory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"Sunshine");
        }
    }
    public sealed class RelaySettings {
        public string Url {get;set;}
        public string Token {get;set;}
        public string DeviceId {get;set;}
        public string CertificateSha256 {get;set;}
    }
    public sealed class HostPairingRequest {
        public string Id{get;set;}public string Name{get;set;}
        public override string ToString(){return String.IsNullOrWhiteSpace(Name)?"Android":Name;}
    }
    public sealed class Command {
        // Local owner/admin pipe only; never added to RemoteCommand or relay API.
        public string HostPin {get;set;}public string HostPairingId {get;set;}public string HostClientName {get;set;}
        public string HostUsername {get;set;}public string HostPassword {get;set;}
        public string Action { get; set; }
        public string Switch {get;set;}
        public bool? Enabled {get;set;}
        public string MixerKey {get;set;}
        public int? Volume {get;set;}
        public bool? Muted {get;set;}
        public int? MixerOffset {get;set;}
        public string HostEdition {get;set;}
        public string Profile { get; set; }
        public bool? BlackScreenOnRemote {get;set;}
        public bool? LockOnEnd {get;set;}
        public string DisplayMode {get;set;}
        public int? MobileWidth {get;set;}
        public int? MobileHeight {get;set;}
        public string PhysicalScreenMode {get;set;}
        public string WallpaperBase64 {get;set;}
        public bool? MuteHostOnRemote {get;set;}
        public bool? MuteAfterRemote {get;set;}
        public string WallpaperName {get;set;}
    }
    public sealed class RemoteMixerItem {public string Key{get;set;}public string Name{get;set;}public int Volume{get;set;}public bool Muted{get;set;}}
    public sealed class RemoteMixerSnapshot {public string DeviceName{get;set;}public RemoteMixerItem Master{get;set;}public RemoteMixerItem[] Apps{get;set;}public int TotalApps{get;set;}public int Offset{get;set;}}
 public sealed class DesktopControlState {public string Mode{get;set;}public bool Available{get;set;}public int Visible{get;set;}public int Minimized{get;set;}public long Revision{get;set;}}
    public sealed class Status {
        public HostPairingRequest[] HostPairings {get;set;}
        public AdaptiveDisplayCapabilities AdaptiveDisplay {get;set;}
        public RemoteMixerSnapshot Mixer {get;set;}
        public bool Ok { get; set; }
        public string State { get; set; }
        public string Profile { get; set; }
        public int ReconnectRemaining { get; set; }
        public string Message { get; set; }
        public bool RelayOnline {get;set;}
        public string PairingCode {get;set;}
        public bool BlackScreenOnRemote {get;set;}
        public bool LockOnEnd {get;set;}
        public bool WaitingForUnlock {get;set;}
        public bool DesktopRecoveryPending {get;set;}
        public bool DesktopRecoveryDeferred {get;set;}
        public bool DesktopRecoveryWaitingForUnlock {get;set;}
        public DesktopControlState DesktopControl {get;set;}
        public string DisplayMode {get;set;}
        public string SessionProfile {get;set;}
        public int StreamWidth {get;set;}
        public int StreamHeight {get;set;}
        public string LogExcerpt {get;set;}
        public string HostEdition {get;set;}
        public string HostVersion {get;set;}
        public bool OriginalHostAvailable {get;set;}
        public bool FoundationHostAvailable {get;set;}
        public bool HostSwitchNeedsReconnect {get;set;}
        public bool WallpaperOnRemote {get;set;}
        public bool WallpaperPreview {get;set;}
        public bool MuteHostOnRemote {get;set;}
        public bool MuteAfterRemote {get;set;}
        public bool ForcePagedDesktop {get;set;}
        public string AudioMessage {get;set;}
        public string WallpaperName {get;set;}
        public Status() { Ok=true;BlackScreenOnRemote=true;LockOnEnd=true;DisplayMode=DisplayModes.Extended; }
    }
    public static class HostVideoConfiguration {
        public static string ForSession(string text,bool foundation){
            if(!foundation)return text;
            if(text==null)throw new ArgumentNullException("text");
            // niguang owns display changes across the reconnect mirror. Keep
            // the negotiated encoder output rather than preserving Sunshine's
            // ratio to the temporary native-sized mirror on later changes.
            string newline=text.Contains("\r\n")?"\r\n":text.Contains("\n")?"\n":Environment.NewLine;
            string result=System.Text.RegularExpressions.Regex.Replace(text,@"(?m)^[\t ]*dynamic_resolution_follow_display[\t ]*=.*(?:\r?\n|$)","");
            if(result.Length>0 && !result.EndsWith("\n",StringComparison.Ordinal))result+=newline;
            return result+"dynamic_resolution_follow_display = false"+newline;
        }
    }
    public static class StreamGeometryEvidence {
        static readonly System.Text.RegularExpressions.Regex pattern=new System.Text.RegularExpressions.Regex(@"(?<kind>Desktop resolution|Capture size|Desktop size|Encoder resolution|New encoding resolution|keeping stream at|Client requested stream resolution \(clientViewport\))\s*[\[:=]*\s*(?<w>\d{2,5})\s*[xX]\s*(?<h>\d{2,5})(?!\d)",System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        static readonly System.Text.RegularExpressions.Regex initial=new System.Text.RegularExpressions.Regex(@"Initial display:\s*(?<cw>\d{2,5})x(?<ch>\d{2,5}),\s*encoding:\s*(?<ew>\d{2,5})x(?<eh>\d{2,5})(?!\d)",System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.CultureInvariant);
        static bool Size(System.Text.RegularExpressions.Match match,string w,string h,out int width,out int height){width=height=0;return Int32.TryParse(match.Groups[w].Value,out width)&&Int32.TryParse(match.Groups[h].Value,out height)&&width>=64&&height>=64&&width<=16384&&height<=16384;}
        public static string Read(string line){
            if(String.IsNullOrEmpty(line)||line.Length>16384)return null;
            var first=initial.Match(line);int width,height,encodedWidth,encodedHeight;
            if(first.Success){if(!Size(first,"cw","ch",out width,out height)||!Size(first,"ew","eh",out encodedWidth,out encodedHeight))return null;return "stream geometry: kind=initial capture="+width+"x"+height+" encoding="+encodedWidth+"x"+encodedHeight;}
            var match=pattern.Match(line);if(!match.Success||!Size(match,"w","h",out width,out height))return null;string kind=match.Groups["kind"].Value.ToLowerInvariant();
            return "stream geometry: kind="+(kind.StartsWith("client")?"client":kind.StartsWith("encoder")||kind.StartsWith("new")||kind.StartsWith("keeping")?"encoder":"capture")+" size="+width+"x"+height;
        }
    }
    public interface IBackend {
        void Prepare(Profile profile);
        void Resume(Profile profile);
        void Suspend(bool lockSession);
        void Finish(bool lockSession);
    }
    public sealed class SessionMachine {
        private readonly IBackend backend;
        private readonly int grace;
        private DateTime deadline;
        private DateTime? hostUnavailableSince;
        private Profile sessionProfile;
        public string State { get; private set; }
        public string ProfileId { get; private set; }
        public string LastError { get; private set; }
        public bool LockOnEnd {get;private set;}
        public bool HostSwitchNeedsReconnect {get;private set;}
        public SessionMachine(IBackend backend, string profile, int grace,bool lockOnEnd=true) {
            this.backend=backend; Profile.Get(profile); ProfileId=profile;
            if (grace < 0 || grace > 600) throw new ArgumentException("重连窗口应为 0–600 秒");
            this.grace=grace;LockOnEnd=lockOnEnd; State="idle";
        }
        public void Activate(DateTime now) {
            if (State=="ready" || State=="connected") return;
            try { backend.Prepare(sessionProfile??Profile.Get(ProfileId)); State="ready"; deadline=now.AddMinutes(5); hostUnavailableSince=null; LastError=null; }
            catch (Exception e) {
                try { backend.Finish(false); } catch (Exception cleanup) { LastError=cleanup.Message; }
                State="error";sessionProfile=null; LastError=e.Message + (LastError==null?"":"; 恢复失败: "+LastError); throw;
            }
        }
        public void Connected() {
            if(State!="ready" && State!="reconnect")return;
            try {if(State=="reconnect")backend.Resume(sessionProfile??Profile.Get(ProfileId));State="connected";HostSwitchNeedsReconnect=false;LastError=null;}
            catch(Exception e){Fault(e.Message);throw;}
        }
        public void Fault(string message){
            if(State!="error"){
                try{backend.Finish(false);sessionProfile=null;}
                catch(Exception cleanup){message+="; 恢复失败: "+cleanup.Message;}
            }
            State="error";LastError=message;hostUnavailableSince=null;
        }
        public void Disconnected(DateTime now) {
            if (State!="connected") return;
            try { backend.Suspend(LockOnEnd); State="reconnect"; deadline=now.AddSeconds(grace); }
            catch (Exception e) { Fault(e.Message); throw; }
        }
        public void Stop(bool manual=true) {
            if (State=="idle") return;
            // Disconnect already restored and locked the console. Grace expiry
            // must not lock a local user who has since signed back in.
            try { backend.Finish(LockOnEnd && (State=="connected" || State=="error" || (manual && State=="ready"))); State="idle"; hostUnavailableSince=null; LastError=null;sessionProfile=null;HostSwitchNeedsReconnect=false; }
            catch (Exception e) { State="error"; LastError=e.Message; throw; }
        }
        // The local countdown's button must never stop a session that already
        // reconnected while its click was waiting in the control queue.
        public bool EndReconnectWait(){if(State!="reconnect")return false;Stop(false);return true;}
        public void Tick(DateTime now) { if ((State=="ready" || State=="reconnect") && now>=deadline) Stop(false); }
        public void ObserveHost(bool available,DateTime now) {
            if(State!="ready" && State!="connected" && State!="reconnect"){hostUnavailableSince=null;return;}
            if(available){hostUnavailableSince=null;return;}
            if(!hostUnavailableSince.HasValue)hostUnavailableSince=now;
            if(now-hostUnavailableSince.Value>=TimeSpan.FromSeconds(2))Stop(false);
        }
        public void HostQuit(){if(State=="ready" || State=="connected" || State=="reconnect")Stop();}
        public void ActivateMobile(DateTime now,int width,int height){
            var profile=Profile.Get("mobile-"+width+"x"+height);
            if(State=="connected")throw new InvalidOperationException("另一台设备正在远控，请先退出");
            if(State!="idle")Stop(false);
            sessionProfile=profile;Activate(now);
        }
        public void ActivateAdaptive(DateTime now,int width,int height){
            var profile=Profile.Get("adaptive-"+width+"x"+height);
            if(State=="connected")throw new InvalidOperationException("另一台设备正在远控，请先退出");
            if(State=="ready"||State=="reconnect"){var active=sessionProfile??Profile.Get(ProfileId);if(active.Mobile&&active.Width==width&&active.Height==height)return;throw new InvalidOperationException("本轮画面已固定，请先手动结束远控再重新适配。");}
            if(State!="idle")throw new InvalidOperationException("请先结束远控并回到待命。");
            sessionProfile=profile;Activate(now);
        }
        public void SwitchHost(Action apply,Action restore,DateTime now) {
            if(State=="error")throw new InvalidOperationException("请先恢复错误会话，再切换串流主机");
            bool active=State=="ready" || State=="connected" || State=="reconnect";
            var previousProfile=sessionProfile??Profile.Get(ProfileId);
            if(active){try{backend.Finish(false);}catch(Exception e){State="error";LastError="结束旧主机失败："+e.Message;throw new InvalidOperationException(LastError,e);}}
            State="idle";sessionProfile=null;hostUnavailableSince=null;LastError=null;HostSwitchNeedsReconnect=false;
            try{
                apply();
                if(active){sessionProfile=previousProfile;backend.Prepare(previousProfile);State="ready";deadline=now.AddMinutes(5);HostSwitchNeedsReconnect=true;}
            }catch(Exception changeError){
                try{
                    if(active)backend.Finish(false);
                    restore();
                    if(active){sessionProfile=previousProfile;backend.Prepare(previousProfile);State="ready";deadline=DateTime.UtcNow.AddMinutes(5);HostSwitchNeedsReconnect=true;}
                    LastError="切换失败，已恢复原方案"+(active?"，请从平板重新连接":"")+"："+changeError.Message;
                }catch(Exception restoreError){State="error";LastError="切换失败，恢复原方案也失败："+changeError.Message+"；"+restoreError.Message;}
                throw new InvalidOperationException(LastError,changeError);
            }
        }
        public void SetLockOnEnd(bool value){if(State=="error")throw new InvalidOperationException("请先恢复错误会话");LockOnEnd=value;}
        public void Select(string id) {
            Profile.Get(id);
            if (State!="idle") throw new InvalidOperationException("请先结束本轮远控，再更换分辨率预设");
            ProfileId=id;
        }
        public Status Describe(DateTime now) {
            var active=sessionProfile??Profile.Get(ProfileId);
            return new Status { HostSwitchNeedsReconnect=HostSwitchNeedsReconnect,State=State, Profile=ProfileId,SessionProfile=active.Id,StreamWidth=active.Width,StreamHeight=active.Height, ReconnectRemaining=State=="reconnect"?Math.Max(0,(int)Math.Ceiling((deadline-now).TotalSeconds)):0, Message=LastError,LockOnEnd=LockOnEnd };
        }
    }
    public static class Paths {
        public static string Root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"niguang");
        public static string Config { get { return Path.Combine(Root,"settings.json"); } }
        public static string Snapshot { get { return Path.Combine(Root,"display-snapshot.json"); } }
        public static string LiveBright {get{return Path.Combine(Root,"live-bright-display.json");}}
        public static string WallpaperImage {get{return Path.Combine(Root,"physical-wallpaper.jpg");}}
        public static void Log(string message) {
            Directory.CreateDirectory(Root);
            var path=Path.Combine(Root,"events.log");
            if (File.Exists(path) && new FileInfo(path).Length>1000000) File.Copy(path,path+".previous",true);
            if (File.Exists(path) && new FileInfo(path).Length>1000000) File.WriteAllText(path,"");
            File.AppendAllText(path,DateTime.Now.ToString("s")+" "+message+Environment.NewLine);
        }
    }
}
