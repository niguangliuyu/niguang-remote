using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using System.ServiceProcess;
using System.Text;
using System.Threading;

namespace Niguang {
    public sealed class WindowsBackend : IBackend {
        readonly Settings config;
        bool owned;
        int pendingScale;
        bool pendingScaleVirtualOnly;
        bool pendingMobileDesktop;
        string pendingExtendedProfile;
        int originalPhysicalScale=150;
        int remoteScale=125;
        readonly WallpaperProcess wallpaper=new WallpaperProcess();bool wallpaperWanted,wallpaperStarted;
        bool lockRequiredBeforeRestore,preparingPrivateDisplay;
        bool iconSnapshotOwned,displaySuspended,desktopWanted;uint desktopDpi=120;int? retainedPhysicalScale;
        readonly DesktopRecoveryRunner recoveryRunner=new DesktopRecoveryRunner();
        readonly DesktopRecoveryJournal desktopRecovery=new DesktopRecoveryJournal(Path.Combine(Paths.Root,"desktop-recovery.json"));
        public bool DesktopRecoveryPending{get{return desktopRecovery.Pending;}}public bool DesktopRecoveryCanResume{get{return desktopRecovery.CanResume;}}public string DesktopRecoveryMessage{get;private set;}
        public bool WaitingForUnlock {get{return pendingExtendedProfile!=null;}}
        string Backup {get{return Path.Combine(Paths.Root,"sunshine-original.conf");}}
        string Config {get{return Path.Combine(config.SunshineDirectory,"config","sunshine.conf");}}
        readonly LiveAudioController liveAudio;
        bool audioSyncPending;int audioSyncAttempts;DateTime nextAudioSync;
        public string AudioMessage {get;private set;}
        bool Foundation {get{return HostEditions.Current(config)==HostEditions.Foundation;}}
        public WindowsBackend(Settings config){this.config=config;liveAudio=new LiveAudioController(new FoundationHostAudioRuntime(),muted=>AudioAction(muted?"audio-local-muted":"audio-host-audible"));}
        void AudioAction(string action){if(!File.Exists(AudioRoute.Marker))File.WriteAllText(AudioRoute.Marker,config.OwnerSid);ConsoleHelper.AudioForUser(action,config.OwnerSid);}
        public void AudioConnected(){if(Foundation){audioSyncPending=true;audioSyncAttempts=0;nextAudioSync=DateTime.UtcNow;}}
        public void UpdateAudio(string state){
            if(state!="connected" || !audioSyncPending || DateTime.UtcNow<nextAudioSync)return;
            audioSyncAttempts++;nextAudioSync=DateTime.UtcNow.AddSeconds(2);
            try{if(liveAudio.Apply(config.MuteHostOnRemote,config.MuteHostOnRemote)){audioSyncPending=false;AudioMessage=null;return;}AudioMessage="音频会话准备中，正在确认电脑静音设置。";}
            catch(Exception error){AudioMessage=error.Message;try{Paths.Log("audio sync failed; video retained: "+error.GetType().Name);}catch{}}
            if(audioSyncAttempts>=3){audioSyncPending=false;AudioMessage="电脑声音设置未确认，画面连接保留；请重试电脑静音开关。";}
        }
        public void ApplyHostAudio(bool muted,string state){
            if(!Foundation){AudioMessage=state=="idle"?null:"原版 Sunshine：电脑静音设置已保存，下次启用远控生效。";return;}
            if(state=="connected"){
                if(!liveAudio.Apply(muted,config.MuteHostOnRemote))throw new InvalidOperationException("音频会话正在变化，当前设置未改变；请稍后重试。");
                audioSyncPending=false;
            }else if(state=="ready")AudioAction(muted?"audio-host-muted":"audio-host-audible");
            AudioMessage=state=="reconnect"?"电脑静音设置已保存，重连后应用。":null;
        }
        public void UpdateScale(){
            if((!owned||displaySuspended)&&desktopRecovery.Pending&&!WindowsDesktop.Locked())recoveryRunner.TryStart(()=>((!owned||displaySuspended)&&desktopRecovery.Pending&&!WindowsDesktop.Locked()),()=>{try{if(desktopRecovery.TryRestore(!WindowsDesktop.Locked(),p=>ConsoleHelper.ScaleForUser(p),()=>ConsoleHelper.IconsForUser("icons-restore",null,config.OwnerSid),()=>ConsoleHelper.ConfirmIconsForUser(config.OwnerSid))){iconSnapshotOwned=false;retainedPhysicalScale=null;DesktopRecoveryMessage=null;}else DesktopRecoveryMessage="正在核对桌面恢复，确认完成后可再次启用远控。";}catch(Exception error){DesktopRecoveryMessage="桌面恢复尚未确认，原排列备份已保留；请解锁电脑后查看诊断。";Paths.Log("desktop recovery pending: "+error.GetType().Name+"; safe verification will retry without moving icons");}});
            if((pendingScale!=0 || pendingExtendedProfile!=null) && !WindowsDesktop.Locked()){
                if(pendingExtendedProfile!=null){
                    string profile=pendingExtendedProfile;pendingExtendedProfile=null;
                    try{ConsoleHelper.Run("prepare-extended",profile);ConsoleHelper.ScaleForUser(originalPhysicalScale,false,true);pendingScale=125;pendingScaleVirtualOnly=true;Paths.Log("Windows unlocked; switched shared login screen to independent virtual extension");}
                    catch{Finish(false);throw;}
                }
                if(pendingScale!=0){int requested=pendingScale;bool virtualOnly=pendingScaleVirtualOnly,mobile=pendingMobileDesktop;pendingScale=0;pendingMobileDesktop=false;ConsoleHelper.ScaleForUser(requested,virtualOnly,false,mobile);desktopDpi=(uint)(requested*96/100);if(!virtualOnly)ConsoleHelper.IconsForUser("icons-restore");}
            }
        }
        public void UpdateWallpaper(){if((wallpaperWanted||desktopWanted)&&pendingExtendedProfile==null){if(WindowsDesktop.Locked()){wallpaper.Dispose();wallpaperStarted=false;}else if(!wallpaper.Running){if(wallpaperStarted)throw new InvalidOperationException("壁纸组件意外退出，已结束远控以恢复实体屏");wallpaper.Start(config.OwnerSid,config.WallpaperPreview,desktopDpi,config.ForcePagedDesktop,!config.ForcePagedDesktop,!wallpaperWanted);wallpaperStarted=true;}}}
        void StopWallpaper(){wallpaperWanted=false;desktopWanted=false;wallpaperStarted=false;wallpaper.Dispose();}
        public void ApplyDesktopPolicy(bool force){if(wallpaper.Running)wallpaper.SetDesktopMode(force);}
        void PrepareDisplay(Profile profile){
            if(File.Exists(Paths.LiveBright))File.Delete(Paths.LiveBright);
            int? unfinishedLocalScale=pendingScale!=0 && !pendingScaleVirtualOnly?(int?)pendingScale:null;
            pendingExtendedProfile=null;StopWallpaper();
            if(config.WallpaperOnRemote){if(!File.Exists(Paths.WallpaperImage))throw new InvalidOperationException("请先选择实体屏壁纸");ConsoleHelper.Run("prepare-wallpaper",profile.Id);if(config.BlackScreenOnRemote)ConsoleHelper.Run("privacy-on",profile.Id);else wallpaperWanted=true;}
            else if(config.BlackScreenOnRemote)ConsoleHelper.Run("prepare-private",profile.Id);
            else if(profile.Mobile || config.DisplayMode==DisplayModes.Tablet)ConsoleHelper.Run("prepare-tablet",profile.Id);
            else if(config.DisplayMode==DisplayModes.Sync)ConsoleHelper.Run("prepare-sync",profile.Id);
            else if(WindowsDesktop.Locked()){ConsoleHelper.Run("prepare-shared-login",profile.Id);pendingExtendedProfile=profile.Id;}
            else ConsoleHelper.Run("prepare-extended",profile.Id);
            if(File.Exists(Paths.Snapshot)){
                var snapshot=Json.Read<DisplaySnapshot>(File.ReadAllText(Paths.Snapshot));
                originalPhysicalScale=retainedPhysicalScale??unfinishedLocalScale??snapshot.PhysicalScalePercent??150;
                if(retainedPhysicalScale.HasValue||unfinishedLocalScale.HasValue){snapshot.PhysicalScalePercent=originalPhysicalScale;Json.Save(Paths.Snapshot,snapshot);}
            }
            remoteScale=profile.DesktopScalePercent;desktopWanted=true;
            if((config.WallpaperOnRemote || (!config.BlackScreenOnRemote && !profile.Mobile && config.DisplayMode!=DisplayModes.Tablet)) && pendingExtendedProfile==null && !WindowsDesktop.Locked())ConsoleHelper.ScaleForUser(originalPhysicalScale,false,true);
        }
        public void Recover(){recoveryRunner.Serialize(()=>RecoverCore());}
        void RecoverCore(){if(File.Exists(Backup) || File.Exists(Paths.Snapshot) || File.Exists(AudioRoute.Marker)){if(File.Exists(Paths.Snapshot))originalPhysicalScale=Json.Read<DisplaySnapshot>(File.ReadAllText(Paths.Snapshot)).PhysicalScalePercent??150;Finish(config.LockOnEnd);}if(desktopRecovery.Pending){var record=desktopRecovery.Read();if(!record.DisplayReady&&!File.Exists(Paths.Snapshot))desktopRecovery.Queue(record.ScalePercent,true);}}
        void PrepareWallpaperIcons(Profile profile){var elapsed=Stopwatch.StartNew();retainedPhysicalScale=desktopRecovery.BeginSession(()=>ConsoleHelper.IconsForUser("icons-auto-save",null,config.OwnerSid),scale=>ConsoleHelper.ResumeIconsForUser(scale,config.OwnerSid));if(retainedPhysicalScale.HasValue)originalPhysicalScale=retainedPhysicalScale.Value;iconSnapshotOwned=true;Paths.Log("desktop timing: original icon snapshot/resume ms="+elapsed.ElapsedMilliseconds);}
        void PrepareAudio(){
            AudioMessage=null;audioSyncPending=false;
            if(Foundation){AudioAction(config.MuteHostOnRemote?"audio-host-muted":"audio-host-audible");return;}
            AudioAction("audio-remember");if(config.MuteHostOnRemote){AudioAction("audio-local-muted");AudioAction("audio-prepare");}
        }
        void MuteBeforeEnd(){if(config.MuteAfterRemote && File.Exists(AudioRoute.Marker))try{AudioAction("audio-local-muted");}catch{try{Paths.Log("pre-end audio mute failed; continuing display restoration; audio restore will retry");}catch{}}}
        void RestoreAudio(bool complete){audioSyncPending=false;if(!File.Exists(AudioRoute.Marker))return;string owner=File.ReadAllText(AudioRoute.Marker);if(owner!=config.OwnerSid)throw new InvalidOperationException("音频恢复用户不匹配，已保留快照");bool restored=ConsoleHelper.AudioForUser((complete?"audio-restore":"audio-suspend")+(config.MuteAfterRemote?"-muted":""),owner);if(complete && restored)File.Delete(AudioRoute.Marker);if(!restored)Paths.Log("audio restoration deferred; no available local output or owner console; snapshot retained");}
        static bool Running(){using(var s=new ServiceController("SunshineService")){s.Refresh();return s.Status!=ServiceControllerStatus.Stopped;}}
        public bool HostAvailable(){
            if(!Running())return false;
            string expected=Path.Combine(config.SunshineDirectory,"sunshine.exe");
            var processes=Process.GetProcessesByName("sunshine");
            try{foreach(var process in processes){
                try{if(!process.HasExited && String.Equals(process.MainModule.FileName,expected,StringComparison.OrdinalIgnoreCase))return true;}
                catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            }}finally{foreach(var process in processes)process.Dispose();}
            return false;
        }
        bool HostReady(){
            if(!HostAvailable())return false;
            try{
                var request=(System.Net.HttpWebRequest)System.Net.WebRequest.Create("http://127.0.0.1:47989/serverinfo");
                request.Proxy=null;request.Timeout=750;request.ReadWriteTimeout=750;
                using(var response=(System.Net.HttpWebResponse)request.GetResponse()){
                    if(response.StatusCode!=System.Net.HttpStatusCode.OK)return false;
                    var document=new System.Xml.XmlDocument();document.XmlResolver=null;
                    using(var reader=System.Xml.XmlReader.Create(response.GetResponseStream(),new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null}))document.Load(reader);
                    return document.DocumentElement!=null && document.DocumentElement.Name=="root" && document.DocumentElement.GetAttribute("status_code")=="200";
                }
            }catch(System.Net.WebException){return false;}catch(System.IO.IOException){return false;}catch(System.Xml.XmlException){return false;}
        }
        void WaitForHostReady(){
            // Sunshine's wrapper reports SERVICE_RUNNING before its first
            // 3-second launch interval. Do not run the crash watchdog against
            // this normal startup interval, or report ready to the phone yet.
            var elapsed=Stopwatch.StartNew();
            while(elapsed.Elapsed<TimeSpan.FromSeconds(35)){
                if(!Running())throw new InvalidOperationException("Sunshine 服务在启动阶段停止，请检查 Sunshine 日志");
                if(HostReady()){Paths.Log("Sunshine startup verified; serverinfo ready after "+elapsed.ElapsedMilliseconds+" ms");return;}
                Thread.Sleep(250);
            }
            throw new System.TimeoutException("Sunshine 启动超过 35 秒仍未就绪，已取消本次远控；请检查 Sunshine 日志");
        }
        static void StopSunshine(){using(var s=new ServiceController("SunshineService")){s.Refresh();if(s.Status!=ServiceControllerStatus.Stopped){if(s.Status!=ServiceControllerStatus.StopPending)s.Stop();s.WaitForStatus(ServiceControllerStatus.Stopped,TimeSpan.FromSeconds(25));}}}
        static void StartSunshine(){using(var s=new ServiceController("SunshineService")){s.Refresh();if(s.Status!=ServiceControllerStatus.Running){s.Start();s.WaitForStatus(ServiceControllerStatus.Running,TimeSpan.FromSeconds(25));}}}
        public void Prepare(Profile profile){recoveryRunner.Serialize(()=>PrepareCore(profile));}
        void PrepareCore(Profile profile){
            if(profile.Adaptive&&!AdaptiveDisplayPolicy.Supports(ReadAdaptiveCapabilities(),profile.Width,profile.Height))throw new InvalidOperationException("电脑暂不支持所选画面，请使用兼容模式。");
            if(!File.Exists(Config))throw new FileNotFoundException("未找到 Sunshine 配置",Config);
            string virtualAudio=AudioRoute.VirtualId();
            if(virtualAudio==null)throw new InvalidOperationException("尚未安装 Steam 虚拟扬声器，未改变当前显示和音频配置");
            if(Foundation && !File.Exists(FoundationHostAudioRuntime.CredentialsPath))throw new InvalidOperationException("请先完成基地版音频控制配置，当前显示和音频未改变");
            if(!owned && Running() && !config.TakeOverExisting)throw new InvalidOperationException("现有 Sunshine 正在运行。请先完成接管安装，避免两个控制程序同时管理");
            if(desktopRecovery.Pending&&!desktopRecovery.CanResume)throw new InvalidOperationException("桌面恢复异常或尚未就绪，未开始新会话");
            PrepareWallpaperIcons(profile);
            owned=true;
            if(!File.Exists(Backup))File.Copy(Config,Backup);
            StopSunshine();
            SunshineServiceTarget.Configure(config.SunshineDirectory);
            bool privateOnly=config.BlackScreenOnRemote || config.WallpaperOnRemote;
            displaySuspended=false;
            if(privateOnly)PreparePrivateSession(profile);
            else{PrepareAudio();PrepareDisplay(profile);}
            string text=File.ReadAllText(Backup);
            text=HostAudioConfiguration.ForSession(text,Foundation,config.MuteHostOnRemote,virtualAudio);
            text=HostVideoConfiguration.ForSession(text,Foundation);
            // niguang owns display topology, including the reconnect mirror.
            // Disable Sunshine's display manager so it cannot reapply a stale
            // virtual-only topology after Suspend has restored the local screen.
            foreach(var item in new[]{"dd_configuration_option = disabled","dd_resolution_option = disabled","dd_refresh_rate_option = disabled","dd_config_revert_on_disconnect = disabled"}){
                string key=item.Substring(0,item.IndexOf('=' )).Trim();
                text=System.Text.RegularExpressions.Regex.Replace(text,@"(?m)^\s*"+key+@"\s*=.*(?:\r?\n|$)","");text+=Environment.NewLine+item;
            }
            if(HostEditions.Current(config)==HostEditions.Foundation){
                foreach(var key in new[]{"display_device_prep","resolution_change","refresh_rate_change","hdr_prep"}){
                    text=System.Text.RegularExpressions.Regex.Replace(text,@"(?m)^\s*"+key+@"\s*=.*(?:\r?\n|$)","");text+=Environment.NewLine+key+" = no_operation";
                }
            }
            File.WriteAllText(Config,text,new UTF8Encoding(false));
            if(Foundation)Paths.Log("stream geometry policy: fixed negotiated output; dynamic display following disabled for owned session");
            // Cover the physical panel before waiting for Sunshine's service
            // wrapper/startup probe. A failed start still uses Activate rollback.
            // Keep ordinary desktop startup ordering unchanged.
            if(config.WallpaperOnRemote){UpdateWallpaper();Paths.Log("wallpaper ready before Sunshine startup");}
            Paths.Log("starting Sunshine; waiting for streaming process and serverinfo");
            StartSunshine();WaitForHostReady();
            if(!config.WallpaperOnRemote){QueueRemoteScale();UpdateWallpaper();}
            preparingPrivateDisplay=false;
            Paths.Log("session prepared profile="+profile.Id+" blackScreen="+config.BlackScreenOnRemote+" displayMode="+config.DisplayMode+" lockOnEnd="+config.LockOnEnd);
        }
        void QueueRemoteScale(){bool independent=config.WallpaperOnRemote || remoteScale==100 || DisplayModes.IndependentVirtual(config.BlackScreenOnRemote,config.DisplayMode);pendingScale=independent?remoteScale:originalPhysicalScale;pendingScaleVirtualOnly=independent;pendingMobileDesktop=remoteScale==100;UpdateScale();}
        void PreparePrivateSession(Profile profile){preparingPrivateDisplay=true;if(config.WallpaperOnRemote){var elapsed=Stopwatch.StartNew();WallpaperStartup.PrepareAtTargetScale(()=>{PrepareDisplay(profile);Paths.Log("desktop timing: display prepared cumulative_ms="+elapsed.ElapsedMilliseconds);},()=>{QueueRemoteScale();Paths.Log("desktop timing: scale applied cumulative_ms="+elapsed.ElapsedMilliseconds);},()=>{UpdateWallpaper();Paths.Log("desktop timing: cover and desktop ready cumulative_ms="+elapsed.ElapsedMilliseconds);},PrepareAudio);}else WallpaperStartup.Prepare(()=>PrepareDisplay(profile),()=>{},PrepareAudio);}
        public void Resume(Profile profile){recoveryRunner.Serialize(()=>ResumeCore(profile));}
        void ResumeCore(Profile profile){PrepareWallpaperIcons(profile);displaySuspended=false;bool privateOnly=config.BlackScreenOnRemote || config.WallpaperOnRemote;if(privateOnly)PreparePrivateSession(profile);else{PrepareAudio();PrepareDisplay(profile);}if(!config.WallpaperOnRemote)QueueRemoteScale();UpdateWallpaper();preparingPrivateDisplay=false;Paths.Log("reconnected; blackScreen="+config.BlackScreenOnRemote+" displayMode="+config.DisplayMode);}
        public void ApplyPrivacy(bool black,Profile profile){recoveryRunner.Serialize(()=>ApplyPrivacyCore(black,profile));}
        void ApplyPrivacyCore(bool black,Profile profile){
            if(pendingExtendedProfile!=null)throw new InvalidOperationException("请先解锁 Windows，待扩展桌面准备完成后切换");
            if(black){ConsoleHelper.Run("privacy-on",profile.Id);StopWallpaper();}else{StopWallpaper();ConsoleHelper.Run("privacy-off",profile.Id);}
            var display=Json.Read<DisplaySnapshot>(File.ReadAllText(Paths.LiveBright));
            pendingScale=config.WallpaperOnRemote?(profile.DesktopScalePercent):display.PhysicalScalePercent??(profile.DesktopScalePercent);pendingScaleVirtualOnly=true;pendingMobileDesktop=profile.Mobile;UpdateScale();wallpaperWanted=config.WallpaperOnRemote && !black;desktopWanted=true;UpdateWallpaper();
            Paths.Log("live physical screen visibility updated; black="+black+"; capture source and dimensions retained");
        }
        AdaptiveDisplayCapabilities adaptiveCapabilities;DateTime nextAdaptiveRead;
        public AdaptiveDisplayCapabilities ReadAdaptiveCapabilities(bool refresh=false){if(refresh||adaptiveCapabilities==null||DateTime.UtcNow>=nextAdaptiveRead){nextAdaptiveRead=DateTime.UtcNow.AddSeconds(60);try{adaptiveCapabilities=AdaptiveDisplayRuntime.Read(config.OwnerSid);}catch{adaptiveCapabilities=new AdaptiveDisplayCapabilities{Version=1,FramesPerSecond=30,Modes=new DisplaySize[0]};}}return adaptiveCapabilities;}
        readonly DesktopControlRuntime desktopControls=new DesktopControlRuntime();bool desktopMonitoring;DateTime nextDesktopStart;
        public DesktopControlState DesktopState{get{if(desktopMonitoring&&!desktopControls.Running&&DateTime.UtcNow>=nextDesktopStart&&!WindowsDesktop.Locked()){nextDesktopStart=DateTime.UtcNow.AddSeconds(5);try{desktopControls.Start(config.OwnerSid);}catch{}}return desktopControls.Read();}}
        public void DesktopControl(string operation,bool enabled){if(WindowsDesktop.Locked())throw new InvalidOperationException("请先解锁电脑再返回桌面");if(operation=="client"){desktopMonitoring=enabled;if(enabled)desktopControls.Start(config.OwnerSid);else desktopControls.Dispose();if(wallpaper.Running)wallpaper.DesktopControl(false,enabled);}else{desktopControls.Start(config.OwnerSid);desktopControls.Apply(operation=="show"?"desktop":operation);}}
        void ConfirmLockBeforeRestore(bool requested){lockRequiredBeforeRestore|=requested||preparingPrivateDisplay;if(lockRequiredBeforeRestore)ConsoleHelper.Run("lock-first","balanced");}
        public void Suspend(bool lockSession){recoveryRunner.Serialize(()=>SuspendCore(lockSession));}
        void SuspendCore(bool lockSession){desktopMonitoring=false;desktopControls.Dispose();ConfirmLockBeforeRestore(lockSession);StopWallpaper();pendingExtendedProfile=null;pendingMobileDesktop=false;desktopRecovery.Queue(originalPhysicalScale,false);try{MuteBeforeEnd();ConsoleHelper.Run("suspend-unlocked","balanced");}finally{RestoreAudio(false);}desktopRecovery.Queue(originalPhysicalScale,true,true);displaySuspended=true;lockRequiredBeforeRestore=false;preparingPrivateDisplay=false;pendingScale=0;UpdateScale();Paths.Log("physical display restored; lock="+lockSession+"; reconnect window open");}
        public void Finish(bool lockSession){recoveryRunner.Serialize(()=>FinishCore(lockSession));}
        void FinishCore(bool lockSession){desktopMonitoring=false;desktopControls.Dispose();
            if(!owned && !File.Exists(Backup) && !File.Exists(Paths.Snapshot)){RestoreAudio(true);return;}
            ConfirmLockBeforeRestore(lockSession);
            StopWallpaper();
            pendingExtendedProfile=null;
            pendingMobileDesktop=false;
            int restoreScale=File.Exists(Paths.Snapshot)?originalPhysicalScale:0;desktopRecovery.Queue(restoreScale,false);
            // Stop capture before restoring the original local display topology.
            try{MuteBeforeEnd();StopSunshine();ConsoleHelper.Run("restore-only","balanced");}finally{RestoreAudio(true);}
            desktopRecovery.Queue(restoreScale,true,true);
            if(File.Exists(Backup)){File.Copy(Backup,Config,true);File.Delete(Backup);}
            if(File.Exists(Paths.Snapshot))File.Delete(Paths.Snapshot);
            if(File.Exists(Paths.LiveBright))File.Delete(Paths.LiveBright);
            owned=false;displaySuspended=false;lockRequiredBeforeRestore=false;preparingPrivateDisplay=false;Paths.Log("session finished; streaming stopped and local layout restored; lock="+lockSession);
            pendingScale=0;pendingScaleVirtualOnly=false;UpdateScale();
        }
    }
    static class SunshineServiceTarget {
        [System.Runtime.InteropServices.DllImport("advapi32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]static extern IntPtr OpenSCManager(string machine,string database,uint access);
        [System.Runtime.InteropServices.DllImport("advapi32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]static extern IntPtr OpenService(IntPtr manager,string name,uint access);
        [System.Runtime.InteropServices.DllImport("advapi32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode,SetLastError=true)]static extern bool ChangeServiceConfig(IntPtr service,uint type,uint start,uint error,string binary,string group,IntPtr tag,string dependencies,string account,string password,string displayName);
        [System.Runtime.InteropServices.DllImport("advapi32.dll")]static extern bool CloseServiceHandle(IntPtr handle);
        public static void Configure(string directory){
            string binary=Path.GetFullPath(Path.Combine(directory,"tools","sunshinesvc.exe"));if(!File.Exists(binary))throw new FileNotFoundException("未找到串流主机服务组件",binary);
            string expected="\""+binary+"\"";
            using(var key=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\SunshineService")){if(key!=null && String.Equals(Convert.ToString(key.GetValue("ImagePath")),expected,StringComparison.OrdinalIgnoreCase))return;}
            IntPtr manager=OpenSCManager(null,null,1);if(manager==IntPtr.Zero)throw new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastWin32Error());
            try{IntPtr service=OpenService(manager,"SunshineService",2);if(service==IntPtr.Zero)throw new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastWin32Error());
                try{if(!ChangeServiceConfig(service,UInt32.MaxValue,UInt32.MaxValue,UInt32.MaxValue,expected,null,IntPtr.Zero,null,null,null,null))throw new System.ComponentModel.Win32Exception(System.Runtime.InteropServices.Marshal.GetLastWin32Error());}finally{CloseServiceHandle(service);}
            }finally{CloseServiceHandle(manager);}
        }
    }
    public static class SunshineIdentity {
        static System.Collections.Generic.Dictionary<string,object> Map(object value){return value as System.Collections.Generic.Dictionary<string,object>;}
        static string DeviceKey(System.Collections.Generic.Dictionary<string,object> value){object id;if(value.TryGetValue("uuid",out id))return Convert.ToString(id);if(value.TryGetValue("uniqueid",out id))return Convert.ToString(id);if(value.TryGetValue("name",out id))return Convert.ToString(id);return Json.Write(value);}
        static System.Collections.Generic.List<object> Devices(object value){var result=new System.Collections.Generic.List<object>();var sequence=value as System.Collections.IEnumerable;if(sequence!=null)foreach(var item in sequence)result.Add(item);return result;}
        public static void Synchronize(string source,string target){
            if(String.Equals(Path.GetFullPath(source),Path.GetFullPath(target),StringComparison.OrdinalIgnoreCase))return;
            string sourceConfig=Path.Combine(source,"config"),targetConfig=Path.Combine(target,"config"),sourceFile=Path.Combine(sourceConfig,"sunshine_state.json"),targetFile=Path.Combine(targetConfig,"sunshine_state.json");
            var from=Json.Read<System.Collections.Generic.Dictionary<string,object>>(File.ReadAllText(sourceFile));
            var into=File.Exists(targetFile)?Json.Read<System.Collections.Generic.Dictionary<string,object>>(File.ReadAllText(targetFile)):new System.Collections.Generic.Dictionary<string,object>();
            foreach(string key in new[]{"username","salt","password"})if(from.ContainsKey(key))into[key]=from[key];
            var fromRoot=Map(from["root"]);object oldRoot;var intoRoot=into.TryGetValue("root",out oldRoot)?Map(oldRoot):null;if(intoRoot==null)intoRoot=new System.Collections.Generic.Dictionary<string,object>();
            if(fromRoot.ContainsKey("uniqueid"))intoRoot["uniqueid"]=fromRoot["uniqueid"];
            object sourceDevices,targetDevices;fromRoot.TryGetValue("named_devices",out sourceDevices);intoRoot.TryGetValue("named_devices",out targetDevices);
            var oldDevices=Devices(targetDevices);var merged=new System.Collections.Generic.List<object>();
            foreach(var entry in Devices(sourceDevices)){
                var device=Map(entry);if(device==null)continue;System.Collections.Generic.Dictionary<string,object> match=null;
                foreach(var prior in oldDevices){var candidate=Map(prior);if(candidate!=null && DeviceKey(candidate)==DeviceKey(device)){match=candidate;break;}}
                var copy=match==null?new System.Collections.Generic.Dictionary<string,object>():new System.Collections.Generic.Dictionary<string,object>(match);
                foreach(var field in device)copy[field.Key]=field.Value;merged.Add(copy);
            }
            intoRoot["named_devices"]=merged;into["root"]=intoRoot;
            Directory.CreateDirectory(targetConfig);Directory.CreateDirectory(Path.Combine(targetConfig,"credentials"));
            foreach(string name in new[]{"cacert.pem","cakey.pem"})File.Copy(Path.Combine(sourceConfig,"credentials",name),Path.Combine(targetConfig,"credentials",name),true);
            Json.Save(targetFile,into);
        }
    }
    public sealed class PreviewBackend : IBackend {
        public void Prepare(Profile p){} public void Resume(Profile p){} public void Suspend(bool lockSession){} public void Finish(bool lockSession){}
    }
    public sealed class AgentHost : IDisposable {
        readonly RemoteMixer remoteMixer;
        readonly object gate=new object();readonly Settings config;readonly bool preview;
        readonly SessionMachine machine;readonly Thread pipeThread,timerThread;RelayClient relay;readonly WindowsBackend nativeBackend;
        volatile bool closing;NamedPipeServerStream pipe;long logPosition;string logHead;string logPartial="";
        public string PipeName {get;private set;}
        public AgentHost(Settings config,bool preview){
            DisplayModes.Validate(config.DisplayMode);HostEditions.Validate(HostEditions.Current(config));
            this.config=config;this.preview=preview;
            remoteMixer=new RemoteMixer(preview?(IAudioMixer)new PreviewSessionMixer():new UserSessionMixer(config.OwnerSid));
            if(String.IsNullOrEmpty(config.OwnerSid))throw new InvalidDataException("缺少本机控制用户 SID");
            PipeName=preview?"niguang-preview-"+config.OwnerSid:"niguang-control-v1";
            IBackend backend;
            if(preview)backend=new PreviewBackend();else{nativeBackend=new WindowsBackend(config);nativeBackend.Recover();backend=nativeBackend;}
            machine=new SessionMachine(backend,config.Profile,config.ReconnectSeconds,config.LockOnEnd);
            pipeThread=new Thread(PipeLoop){IsBackground=true};timerThread=new Thread(TickLoop){IsBackground=true};
        }
        public void Start(){pipeThread.Start();timerThread.Start();if(!preview && config.Relay!=null){relay=new RelayClient(config.Relay,Execute);relay.Start();}}
        public Status Execute(Command c){lock(gate){
            try{
                if(c==null)throw new ArgumentException("缺少命令");
                if(c.Action=="host_pairings"||c.Action=="host_pair_pin"){
                    if(preview)throw new InvalidOperationException("预览模式不连接 Sunshine。");
                    if(machine.State!="ready"&&machine.State!="connected"&&machine.State!="reconnect")throw new InvalidOperationException("请先用显示桌面方案启用远控，让手机显示四位 PIN，再刷新请求。");
                    if(c.HostEdition!=HostEditions.Current(config))throw new InvalidOperationException("串流宿主已变化，请重新打开配对窗口。");
                    var transport=new SunshinePairingTransport(config,c.HostUsername,c.HostPassword);var controller=new SunshinePinController(c.HostEdition==HostEditions.Foundation,transport.Request);
                    var paired=Decorate(machine.Describe(DateTime.UtcNow));
                    if(c.Action=="host_pair_pin"){controller.Submit(c.HostPin,c.HostPairingId,c.HostClientName);paired.Message="PIN 已提交，请在手机上确认配对结果。";}
                    else paired.HostPairings=controller.Pending();return paired;
                }
                if(c.Action=="get_display_options"){var options=Decorate(machine.Describe(DateTime.UtcNow));options.AdaptiveDisplay=preview?new AdaptiveDisplayCapabilities{Version=1,FramesPerSecond=30,Modes=new[]{new DisplaySize{Width=1280,Height=608}}}:nativeBackend.ReadAdaptiveCapabilities(true);return options;}
                if(c.Action=="desktop_control"){if(machine.State!="connected"&&machine.State!="ready")throw new InvalidOperationException("请先连接远控再操作桌面");if(c.Switch!="show"&&c.Switch!="client"&&c.Switch!="desktop"&&c.Switch!="windows")throw new ArgumentException("未知桌面操作");if(c.Switch=="client"&&!c.Enabled.HasValue)throw new ArgumentException("缺少桌面入口状态");if(nativeBackend!=null)nativeBackend.DesktopControl(c.Switch,c.Enabled??true);return Decorate(machine.Describe(DateTime.UtcNow));}
                if(c.Action=="set_session_switch"){
                    if(!c.Enabled.HasValue)throw new ArgumentException("缺少开关状态");
                    if(c.Switch=="black" || c.Switch=="lock")return Execute(new Command{Action="set_runtime_preferences",BlackScreenOnRemote=c.Switch=="black"?c.Enabled:config.BlackScreenOnRemote,LockOnEnd=c.Switch=="lock"?c.Enabled:config.LockOnEnd});
                    if(c.Switch=="mute_host" || c.Switch=="mute_after")return Execute(new Command{Action="set_audio_preferences",MuteHostOnRemote=c.Switch=="mute_host"?c.Enabled:null,MuteAfterRemote=c.Switch=="mute_after"?c.Enabled:null});
                    if(c.Switch=="paged_desktop"){bool old=config.ForcePagedDesktop;try{if(nativeBackend!=null&&(machine.State=="ready"||machine.State=="connected"))nativeBackend.ApplyDesktopPolicy(c.Enabled.Value);config.ForcePagedDesktop=c.Enabled.Value;if(!preview)Json.Save(Paths.Config,config);}catch{config.ForcePagedDesktop=old;if(nativeBackend!=null&&(machine.State=="ready"||machine.State=="connected"))nativeBackend.ApplyDesktopPolicy(old);throw;}return Decorate(machine.Describe(DateTime.UtcNow));}
                    throw new ArgumentException("未知会话开关");
                }
                if(c.Action=="get_audio_mixer" || c.Action=="set_audio_mixer"){
                    var data=c.Action=="set_audio_mixer"?remoteMixer.Write(c.MixerKey,c.Volume,c.Muted,c.MixerOffset??0):remoteMixer.Read(c.MixerOffset??0);
                    var result=Decorate(machine.Describe(DateTime.UtcNow));result.Mixer=data;return result;
                }
                if(c.Action=="pair_phone"){
                    if(preview || relay==null)throw new InvalidOperationException("尚未配置服务器控制通道");
                    var paired=machine.Describe(DateTime.UtcNow);paired.PairingCode=relay.CreatePairing();return Decorate(paired);
                }
                if(c.Action=="diagnostics"){
                    var status=machine.Describe(DateTime.UtcNow);string log=Path.Combine(Paths.Root,"events.log");
                    if(preview)status.LogExcerpt="预览模式：未读取真实日志。";
                    else if(File.Exists(log)){using(var stream=new FileStream(log,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))using(var reader=new StreamReader(stream)){string text=reader.ReadToEnd();var lines=text.Split('\n');status.LogExcerpt=String.Join(Environment.NewLine,System.Linq.Enumerable.Skip(lines,Math.Max(0,lines.Length-120)));}}
                    else status.LogExcerpt="暂无日志。";return Decorate(status);
                }
                if(c.Action=="set_physical_screen"){
                    if(machine.State!="idle")throw new InvalidOperationException("壁纸与普通桌面方案需在待命时选择；远控中仍可用黑屏开关切换壁纸与黑屏");
                    if(c.PhysicalScreenMode!="desktop" && c.PhysicalScreenMode!="black" && c.PhysicalScreenMode!="wallpaper" && c.PhysicalScreenMode!="wallpaper-preview")throw new ArgumentException("未知实体屏显示方式");
                    byte[] image=null;if(c.WallpaperBase64!=null){if(c.WallpaperBase64.Length>24*1024*1024)throw new ArgumentException("壁纸数据过大");image=WallpaperAssets.Normalize(Convert.FromBase64String(c.WallpaperBase64));}
                    if((c.PhysicalScreenMode=="wallpaper" || c.PhysicalScreenMode=="wallpaper-preview") && image==null && !preview && !File.Exists(Paths.WallpaperImage))throw new ArgumentException("请先选择壁纸图片");
                    bool oldPreview=config.WallpaperPreview,oldWallpaper=config.WallpaperOnRemote,oldBlack=config.BlackScreenOnRemote;string oldName=config.WallpaperName;byte[] oldImage=null;
                    if(!preview && image!=null && File.Exists(Paths.WallpaperImage))oldImage=File.ReadAllBytes(Paths.WallpaperImage);
                    try{if(image!=null){if(!preview)WallpaperAssets.Save(image,config.OwnerSid);config.WallpaperName=String.IsNullOrWhiteSpace(c.WallpaperName)?"自选壁纸":Path.GetFileName(c.WallpaperName).Substring(0,Math.Min(80,Path.GetFileName(c.WallpaperName).Length));}
                        config.BlackScreenOnRemote=c.PhysicalScreenMode=="black";config.WallpaperOnRemote=c.PhysicalScreenMode=="wallpaper" || c.PhysicalScreenMode=="wallpaper-preview";config.WallpaperPreview=c.PhysicalScreenMode=="wallpaper-preview";if(!preview)Json.Save(Paths.Config,config);
                    }catch{config.WallpaperPreview=oldPreview;config.WallpaperOnRemote=oldWallpaper;config.BlackScreenOnRemote=oldBlack;config.WallpaperName=oldName;if(!preview && image!=null){if(oldImage!=null)WallpaperAssets.Save(oldImage,config.OwnerSid);else if(File.Exists(Paths.WallpaperImage))File.Delete(Paths.WallpaperImage);}throw;}
                    return Decorate(machine.Describe(DateTime.UtcNow));
                }
                if(c.Action=="activate"){bool alreadyActive=machine.State=="ready" || machine.State=="connected";machine.Activate(DateTime.UtcNow);if(!preview && !alreadyActive)ResetLogCursor();}
                else if(c.Action=="activate_adaptive"){if(!c.MobileWidth.HasValue||!c.MobileHeight.HasValue)throw new ArgumentException("需要自动适配尺寸");if(!preview&&machine.State=="idle"&&!AdaptiveDisplayPolicy.Supports(nativeBackend.ReadAdaptiveCapabilities(true),c.MobileWidth.Value,c.MobileHeight.Value))throw new InvalidOperationException("电脑暂不支持所选画面，请使用兼容模式。");bool initialAdaptive=machine.State=="idle";machine.ActivateAdaptive(DateTime.UtcNow,c.MobileWidth.Value,c.MobileHeight.Value);if(!preview&&initialAdaptive)ResetLogCursor();}
                else if(c.Action=="activate_mobile"){if(!c.MobileWidth.HasValue || !c.MobileHeight.HasValue)throw new ArgumentException("需要手机显示尺寸");machine.ActivateMobile(DateTime.UtcNow,c.MobileWidth.Value,c.MobileHeight.Value);if(!preview)ResetLogCursor();}
                else if(c.Action=="set_host_edition"){
                    string selected=HostEditions.Validate(c.HostEdition),previous=HostEditions.Current(config);
                    if(selected!=previous){
                        if(!preview && !HostEditions.Available(config,selected))throw new InvalidOperationException(HostEditions.Name(selected)+"尚未完整安装，当前会话未改变");
                        string oldDirectory=config.SunshineDirectory,newDirectory=HostEditions.DirectoryFor(config,selected);
                        machine.SwitchHost(()=>{
                            if(!preview)SunshineIdentity.Synchronize(oldDirectory,newDirectory);
                            config.HostEdition=selected;config.SunshineDirectory=newDirectory;if(!preview)Json.Save(Paths.Config,config);
                        },()=>{config.HostEdition=previous;config.SunshineDirectory=oldDirectory;if(!preview)Json.Save(Paths.Config,config);},DateTime.UtcNow);
                        if(!preview){ResetLogCursor();Paths.Log("streaming host switched to "+selected+"; state="+machine.State);}
                    }
                }
                else if(c.Action=="deactivate")machine.Stop();
                else if(c.Action=="end_reconnect_wait"){
                    if(!preview && machine.State=="reconnect")ReadLifecycle();
                    machine.EndReconnectWait();
                }
                else if(c.Action=="set_profile"){machine.Select(c.Profile);config.Profile=c.Profile;if(!preview)Json.Save(Paths.Config,config);}
                else if(c.Action=="set_audio_preferences"){
                    if(machine.State=="error")throw new InvalidOperationException("请先恢复错误会话，再更改音频设置");
                    if(!c.MuteHostOnRemote.HasValue && !c.MuteAfterRemote.HasValue)throw new ArgumentException("缺少音频开关");
                    bool muted=c.MuteHostOnRemote??config.MuteHostOnRemote,after=c.MuteAfterRemote??config.MuteAfterRemote;
                    if(muted && !preview && AudioRoute.VirtualId()==null)throw new InvalidOperationException("请先安装 Steam 虚拟扬声器，再开启电脑静音");
                    bool old=config.MuteHostOnRemote,oldAfter=config.MuteAfterRemote,applied=false;
                    try{
                        if(!preview && old!=muted){nativeBackend.ApplyHostAudio(muted,machine.State);applied=true;}
                        config.MuteHostOnRemote=muted;config.MuteAfterRemote=after;if(!preview)Json.Save(Paths.Config,config);
                    }catch{
                        config.MuteHostOnRemote=old;config.MuteAfterRemote=oldAfter;
                        if(applied){try{nativeBackend.ApplyHostAudio(old,machine.State);}catch{Paths.Log("audio preference rollback incomplete; video retained; retry audio switch");}}
                        throw;
                    }
                }
                else if(c.Action=="set_runtime_preferences"){
                    if(machine.State=="error")throw new InvalidOperationException("请先结束错误会话并恢复显示");
                    if(c.Profile!=null || c.DisplayMode!=null)throw new ArgumentException("在线开关不能同时改变显示模式或分辨率");
                    if(!c.BlackScreenOnRemote.HasValue || !c.LockOnEnd.HasValue)throw new ArgumentException("需要同时提供黑屏与锁屏开关");
                    bool oldBlack=config.BlackScreenOnRemote,oldLock=config.LockOnEnd,changedDisplay=false;
                    var profile=Profile.Get(machine.Describe(DateTime.UtcNow).SessionProfile);
                    try{
                        if(!preview && oldBlack!=c.BlackScreenOnRemote.Value && (machine.State=="ready" || machine.State=="connected")){changedDisplay=true;nativeBackend.ApplyPrivacy(c.BlackScreenOnRemote.Value,profile);}
                        config.BlackScreenOnRemote=c.BlackScreenOnRemote.Value;config.LockOnEnd=c.LockOnEnd.Value;
                        if(!preview)Json.Save(Paths.Config,config);machine.SetLockOnEnd(config.LockOnEnd);
                    }catch(Exception error){
                        config.BlackScreenOnRemote=oldBlack;config.LockOnEnd=oldLock;machine.SetLockOnEnd(oldLock);
                        if(changedDisplay){try{nativeBackend.ApplyPrivacy(oldBlack,profile);}catch(Exception rollback){machine.Fault(error.Message+"; 回退失败: "+rollback.Message);}}
                        throw;
                    }
                }
                else if(c.Action=="set_preferences"){
                    if(machine.State!="idle")throw new InvalidOperationException("请先结束本轮远控，再修改显示与锁屏设置");
                    if(!c.BlackScreenOnRemote.HasValue || !c.LockOnEnd.HasValue)throw new ArgumentException("需要同时提供黑屏与锁屏开关");
                    string selected=c.Profile??config.Profile;Profile.Get(selected);string mode=DisplayModes.Validate(c.DisplayMode??config.DisplayMode);
                    bool oldBlack=config.BlackScreenOnRemote,oldLock=config.LockOnEnd;string oldProfile=config.Profile,oldMode=config.DisplayMode;
                    try{config.BlackScreenOnRemote=c.BlackScreenOnRemote.Value;config.LockOnEnd=c.LockOnEnd.Value;config.Profile=selected;config.DisplayMode=mode;if(!preview)Json.Save(Paths.Config,config);machine.SetLockOnEnd(config.LockOnEnd);machine.Select(selected);}
                    catch{config.BlackScreenOnRemote=oldBlack;config.LockOnEnd=oldLock;config.Profile=oldProfile;config.DisplayMode=oldMode;throw;}
                }
                else if(preview && c.Action=="simulate_connected")machine.Connected();
                else if(preview && c.Action=="simulate_disconnected")machine.Disconnected(DateTime.UtcNow);
                else if(c.Action!="status")throw new ArgumentException("命令不在允许列表");
                return Decorate(machine.Describe(DateTime.UtcNow));
            }catch(Exception e){var s=machine.Describe(DateTime.UtcNow);s.Ok=false;s.Message=e.Message;return Decorate(s);}
        }}
        Status Decorate(Status status){status.DesktopControl=nativeBackend==null?null:((status.State=="connected"||status.State=="ready")?nativeBackend.DesktopState:null);status.MuteHostOnRemote=config.MuteHostOnRemote;status.MuteAfterRemote=config.MuteAfterRemote;status.ForcePagedDesktop=config.ForcePagedDesktop;status.AudioMessage=nativeBackend==null?null:nativeBackend.AudioMessage;status.BlackScreenOnRemote=config.BlackScreenOnRemote;status.LockOnEnd=config.LockOnEnd;status.DisplayMode=config.DisplayMode;status.WaitingForUnlock=nativeBackend!=null && nativeBackend.WaitingForUnlock;bool recoveryPending=nativeBackend!=null&&nativeBackend.DesktopRecoveryPending;DesktopRecoveryAvailability.Apply(status,recoveryPending,recoveryPending&&nativeBackend.DesktopRecoveryCanResume,recoveryPending&&WindowsDesktop.Locked(),nativeBackend==null?null:nativeBackend.DesktopRecoveryMessage);status.RelayOnline=relay!=null&&relay.Online;status.WallpaperOnRemote=config.WallpaperOnRemote;status.WallpaperPreview=config.WallpaperPreview;status.WallpaperName=config.WallpaperName;status.HostEdition=HostEditions.Current(config);status.OriginalHostAvailable=preview||HostEditions.Available(config,HostEditions.Original);status.FoundationHostAvailable=preview||HostEditions.Available(config,HostEditions.Foundation);try{status.HostVersion=preview?"预览":FileVersionInfo.GetVersionInfo(Path.Combine(config.SunshineDirectory,"sunshine.exe")).ProductVersion;}catch{status.HostVersion="未检测到文件";}return status;}
        void ResetLogCursor(){string path=Path.Combine(config.SunshineDirectory,"config","sunshine.log");if(File.Exists(path)){using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))using(var r=new StreamReader(f)){logPosition=f.Length;logHead=r.ReadLine();logPartial="";}}}
        void ReadLifecycle(){
            string path=Path.Combine(config.SunshineDirectory,"config","sunshine.log");if(!File.Exists(path))return;
            using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                using(var head=new StreamReader(f,Encoding.UTF8,true,1024,true)){string current=head.ReadLine();if(current!=logHead || f.Length<logPosition){logPosition=0;logHead=current;logPartial="";}}
                f.Position=logPosition;
                using(var reader=new StreamReader(f)){
                    var lines=(logPartial+reader.ReadToEnd()).Split('\n');logPartial=lines[lines.Length-1];
                    for(int i=0;i<lines.Length-1;i++){string line=lines[i];
                        string geometry=StreamGeometryEvidence.Read(line);if(geometry!=null)Paths.Log(geometry);
                        if(line.Contains("CLIENT CONNECTED")){machine.Connected();nativeBackend.AudioConnected();}
                        if(line.Contains("CLIENT DISCONNECTED") || line.Contains(": Ping Timeout"))machine.Disconnected(DateTime.UtcNow);
                        if(line.Contains("Quitting from system tray")){Paths.Log("Sunshine tray exit detected; restoring display immediately");machine.HostQuit();}
                    }
                    logPosition=f.Position;
                }
            }
        }
        void TickLoop(){while(!closing){try{lock(gate){
            if(!preview && machine.State!="idle" && machine.State!="error"){
                ReadLifecycle();
                if(machine.State!="idle" && machine.State!="error")machine.ObserveHost(nativeBackend.HostAvailable(),DateTime.UtcNow);
            }
            machine.Tick(DateTime.UtcNow);if(nativeBackend!=null){nativeBackend.UpdateScale();nativeBackend.UpdateWallpaper();nativeBackend.UpdateAudio(machine.State);}
        }}catch(Exception e){lock(gate){machine.Fault(e.Message);}if(!preview)Paths.Log("lifecycle error: "+e.GetType().Name+" "+e.Message);}Thread.Sleep(500);}}
        void PipeLoop(){while(!closing){try{
            var security=new PipeSecurity();security.SetAccessRuleProtection(true,false);
            foreach(var sid in new[]{config.OwnerSid,"S-1-5-18","S-1-5-32-544"})security.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(sid),PipeAccessRights.ReadWrite,AccessControlType.Allow));
            using(var connection=new NamedPipeServerStream(PipeName,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,security)){
                pipe=connection;connection.WaitForConnection();
                using(var reader=new StreamReader(connection,Encoding.UTF8,false,1024,true))using(var writer=new StreamWriter(connection,new UTF8Encoding(false),1024,true)){writer.AutoFlush=true;
                    string line=ControlPipeIo.ReadLine(reader,connection,ControlPipeIo.RequestTimeoutMilliseconds,24*1024*1024+8192);
                    Status response;try{response=Execute(Json.Read<Command>(line));}catch(Exception e){response=new Status{Ok=false,Message=e.Message};}
                    ControlPipeIo.WriteLine(writer,connection,Json.Write(response),10000);
                }
            }
        }catch(Exception e){if(!closing && !preview)Paths.Log("pipe error: "+e.GetType().Name);if(!closing)Thread.Sleep(500);}finally{pipe=null;}}}
        public void Dispose(){closing=true;if(relay!=null)relay.Dispose();try{if(pipe!=null)pipe.Dispose();}catch{}lock(gate){machine.Stop(false);}}
    }
    public sealed class ControlOutcomeUnknownException : IOException {
        public ControlOutcomeUnknownException(Exception inner):base("控制请求未获得确认，后台操作可能仍在进行。正在刷新状态，请勿重复操作。",inner){}
    }
    public static class ControlPipeIo {
        public const int RequestTimeoutMilliseconds=15000;
        [System.Runtime.InteropServices.DllImport("kernel32.dll",SetLastError=true)]
        static extern bool CancelIoEx(Microsoft.Win32.SafeHandles.SafePipeHandle handle,IntPtr overlapped);
        static void Complete(System.Threading.Tasks.Task task,Stream transport,int timeoutMilliseconds){
            if(timeoutMilliseconds<=0)throw new ArgumentOutOfRangeException("timeoutMilliseconds");
            try{
                if(task.Wait(timeoutMilliseconds))return;
            }catch(AggregateException error){System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error.InnerException).Throw();throw;}
            // Closing an overlapped pipe cancels its pending I/O. Do not leave a
            // synchronous ReadLine running forever on a thread-pool worker.
            var pipe=transport as PipeStream;
            if(pipe!=null && pipe.IsConnected)CancelIoEx(pipe.SafePipeHandle,IntPtr.Zero);
            transport.Dispose();
            // Let StreamReader/Writer finish their cancellation continuations
            // before their owner's using scope disposes them.
            try{task.Wait(1000);}catch(AggregateException){}
            task.ContinueWith(t=>{var ignored=t.Exception;},System.Threading.Tasks.TaskContinuationOptions.OnlyOnFaulted|System.Threading.Tasks.TaskContinuationOptions.ExecuteSynchronously);
            throw new System.TimeoutException("控制通道等待超时");
        }
        static async System.Threading.Tasks.Task<string> ReadLineAsync(StreamReader reader,int maximumChars){
            var line=new StringBuilder();var buffer=new char[4096];
            while(true){
                int count=await reader.ReadAsync(buffer,0,buffer.Length).ConfigureAwait(false);
                if(count==0)throw new EndOfStreamException("未收到完整控制消息");
                for(int i=0;i<count;i++){
                    if(buffer[i]=='\n'){if(line.Length>0 && line[line.Length-1]=='\r')line.Length--;return line.ToString();}
                    if(line.Length>=maximumChars)throw new InvalidDataException("控制消息过长");
                    line.Append(buffer[i]);
                }
            }
        }
        public static string ReadLine(StreamReader reader,Stream transport,int timeoutMilliseconds,int maximumChars){
            var task=ReadLineAsync(reader,maximumChars);Complete(task,transport,timeoutMilliseconds);return task.Result;
        }
        public static void WriteLine(StreamWriter writer,Stream transport,string line,int timeoutMilliseconds){
            Complete(writer.WriteLineAsync(line),transport,timeoutMilliseconds);
        }
    }
    public static class PipeClient {
        public static int ResponseTimeoutMilliseconds(Command command){return command.Action=="status" || command.Action=="diagnostics"?10000:command.Action=="host_pairings"||command.Action=="host_pair_pin"?30000:command.Action=="pair_phone"?60000:360000;}
        public static Status Send(Command command,bool preview){
            string name=preview?"niguang-preview-"+WindowsIdentity.GetCurrent().User.Value:"niguang-control-v1";
            return SendTo(name,command,ResponseTimeoutMilliseconds(command));
        }
        public static Status SendTo(string name,Command command,int responseTimeoutMilliseconds){
            bool deliveryStarted=false;
            try{using(var pipe=new NamedPipeClientStream(".",name,PipeDirection.InOut,PipeOptions.Asynchronous)){pipe.Connect(1500);
                using(var w=new StreamWriter(pipe,new UTF8Encoding(false),1024,true))using(var r=new StreamReader(pipe,Encoding.UTF8,false,1024,true)){
                    w.AutoFlush=true;deliveryStarted=true;ControlPipeIo.WriteLine(w,pipe,Json.Write(command),15000);
                    return Json.Read<Status>(ControlPipeIo.ReadLine(r,pipe,responseTimeoutMilliseconds,2*1024*1024));
                }
            }}catch(Exception error){
                if(deliveryStarted && command.Action!="status" && command.Action!="diagnostics")throw new ControlOutcomeUnknownException(error);
                throw;
            }
        }
    }
    sealed class AgentService : ServiceBase {
        AgentHost host;
        public AgentService(){ServiceName="NiguangAgent";CanShutdown=true;AutoLog=false;}
        protected override void OnStart(string[] args){RequestAdditionalTime(90000);host=new AgentHost(Json.Read<Settings>(File.ReadAllText(Paths.Config)),false);host.Start();Paths.Log("agent service started");}
        protected override void OnStop(){RequestAdditionalTime(90000);if(host!=null)host.Dispose();}
        protected override void OnShutdown(){OnStop();}
    }
    public static class AgentProgram {
        public const string Version="1.0.0";
        public static int Main(string[] args){try{
            try{Console.OutputEncoding=new UTF8Encoding(false);}catch(IOException){}
            string action=args.Length==0?"doctor":args[0];
            if(action=="version"){Console.WriteLine(Json.Write(new{version=Version}));return 0;}
            if(action=="doctor"){
                Console.WriteLine(Json.Write(new {version=Version,serviceInstalled=ServiceExists("NiguangAgent"),sunshineInstalled=ServiceExists("SunshineService"),display=WindowsDesktop.Inspect(),profiles=Profile.All}));return 0;
            }
            if(action=="icons-save"){if(args.Length==2){var profile=Profile.Get(args[1]);RunIcons(()=>DesktopIcons.SaveForTarget(new System.Drawing.Rectangle(0,0,profile.Width,profile.Height),profile.DesktopDpi));}else RunIcons(DesktopIcons.Save);return 0;}
            if(action=="icons-check"){if(args.Length!=2)throw new ArgumentException("需要远控分辨率");var profile=Profile.Get(args[1]);try{RunIcons(()=>DesktopIcons.PreflightForTarget(new System.Drawing.Rectangle(0,0,profile.Width,profile.Height),profile.DesktopDpi,true));return 0;}catch(DesktopIcons.CapacityException){return 21;}}
            if(action=="icons-preflight"){if(args.Length!=2)throw new ArgumentException("需要远控分辨率");var profile=Profile.Get(args[1]);RunIcons(()=>DesktopIcons.PreflightForTarget(new System.Drawing.Rectangle(0,0,profile.Width,profile.Height),profile.DesktopDpi,false));return 0;}
            if(action=="icons-restore"){RunIcons(DesktopIcons.Restore);return 0;}
            if(action=="icons-confirm"){bool complete=false;RunIcons(()=>complete=DesktopIcons.ConfirmAlreadyRestored());return complete?0:3;}
            if(action=="display-options-helper"){if(args.Length!=2)throw new ArgumentException("显示能力参数无效");AdaptiveDisplayRuntime.Helper(args[1]);return 0;}
            if(action=="display-modes"){Console.WriteLine(Json.Write(WindowsDesktop.ReadAdaptiveModes()));return 0;}
            if(action=="desktop-runtime"){if(args.Length!=2)throw new ArgumentException("窗口助手参数无效");return DesktopControlRuntime.Helper(args[1]);}
            if(action=="desktop-show"){RunIcons(()=>DesktopLayout.MinimizeApplications(DesktopLayout.PrimaryWork()));return 0;}
            if(action=="icons-paged-check"||action=="icons-paged-resume"||action=="icons-paged-save"){if(args.Length!=1)throw new ArgumentException("分页图标操作不接受显示参数");RunIcons(()=>{if(action=="icons-paged-resume")DesktopIcons.RequireSaved();DesktopIcons.PreflightPaged(action!="icons-paged-resume");if(action=="icons-paged-save")DesktopIcons.SavePaged();});return 0;}
            if(action=="icons-auto-save"||action=="icons-auto-resume"){uint dpi=0;if(args.Length<1||args.Length>2||(action=="icons-auto-save"&&args.Length!=1)||(args.Length==2&&!UInt32.TryParse(args[1],out dpi)))throw new ArgumentException("自动桌面备份参数无效");if(args.Length==2)DesktopIcons.TargetScale.Validate(dpi);RunIcons(action=="icons-auto-save"?(Action)DesktopIcons.SavePaged:(()=>DesktopIcons.CheckAutoResume(dpi)));return 0;}
            if(action=="audio-probe"){Console.WriteLine(Json.Write(new {virtualId=AudioRoute.VirtualId()}));return 0;}
            if(action=="mixer-helper"){if(args.Length!=2)throw new ArgumentException("音量助手参数无效");UserSessionMixer.Helper(args[1]);return 0;}
            if(action=="audio-runtime-probe"){Console.WriteLine(Json.Write(new {available=true,runningSessions=new FoundationHostAudioRuntime().Inspect()}));return 0;}
            if(action=="audio-state"){Console.WriteLine(Json.Write(new {virtualId=AudioRoute.VirtualId(),defaults=AudioRoute.Defaults()}));return 0;}
            if(action=="audio-driver-save" || action=="audio-driver-restore"){AudioRoute.DriverDefaults(action=="audio-driver-save");return 0;}
            if(AudioRoute.IsUserAction(action)){return AudioRoute.UserAction(action)?0:2;}
            if(action=="service"){ServiceBase.Run(new AgentService());return 0;}
            if(action=="helper"){
                if(args.Length!=3)throw new ArgumentException("辅助操作参数无效");
                WindowsDesktop.Helper(args[1],args[2]);return 0;
            }
            if(action=="scale"){
                if(args.Length<2 || args.Length>4)throw new ArgumentException("缩放参数无效");
                bool virtualOnly=Array.IndexOf(args,"virtual-only")>=0,physicalOnly=Array.IndexOf(args,"physical-only")>=0,mobile=Array.IndexOf(args,"mobile")>=0;
                for(int i=2;i<args.Length;i++)if(args[i]!="virtual-only" && args[i]!="physical-only" && args[i]!="mobile")throw new ArgumentException("缩放参数无效");
                if(virtualOnly && physicalOnly)throw new ArgumentException("缩放目标冲突");
                if(!mobile)DesktopLayout.ConfigureTaskbar(false);
                WindowsDesktop.SetScale(Int32.Parse(args[1]),virtualOnly,physicalOnly);
                if(mobile)DesktopLayout.ConfigureTaskbar(true);
                DesktopLayout.FitWorkAreas();return 0;
            }
            if(action=="preview"){
                var s=new Settings{OwnerSid=WindowsIdentity.GetCurrent().User.Value};using(var host=new AgentHost(s,true)){host.Start();Console.WriteLine("Preview IPC ready; no Windows settings are changed");if(Array.IndexOf(args,"--hold")>=0)Thread.Sleep(Timeout.Infinite);else Console.ReadLine();}return 0;
            }
            bool preview=Array.IndexOf(args,"--preview")>=0;
            var command=new Command{Action=action,Profile=args.Length>1?args[1]:null};
            if(action=="activate_mobile"){int width,height;if(args.Length<3 || !Int32.TryParse(args[1],out width) || !Int32.TryParse(args[2],out height))throw new ArgumentException("用法: activate_mobile 宽 高");command.MobileWidth=width;command.MobileHeight=height;}
            if(action=="set_preferences" || action=="set_runtime_preferences"){
                bool black,locked;if(args.Length<3 || !Boolean.TryParse(args[1],out black) || !Boolean.TryParse(args[2],out locked))throw new ArgumentException("用法: set_preferences true|false true|false [tablet|sync|extended]");
                command.BlackScreenOnRemote=black;command.LockOnEnd=locked;
                command.Profile=null;command.DisplayMode=args.Length>3 && args[3]!="--preview"?DisplayModes.Validate(args[3]):null;
            }
            var response=PipeClient.Send(command,preview);Console.WriteLine(Json.Write(response));return response.Ok?0:2;
        }catch(Exception e){
            if(args.Length>0 && args[0]=="helper"){try{Paths.Log("helper error: "+e);File.WriteAllText(Path.Combine(Paths.Root,"display-helper-error.txt"),e.Message);}catch{}}
            Console.Error.WriteLine(e.Message);return 1;
        }}
        static void RunIcons(Action action){Exception failure=null;var worker=new Thread(()=>{try{action();}catch(Exception e){failure=e;}});worker.SetApartmentState(ApartmentState.STA);worker.Start();worker.Join();if(failure!=null)throw failure;}
        static bool ServiceExists(string name){try{using(var s=new ServiceController(name)){var ignored=s.Status;return true;}}catch{return false;}}
    }
}


