using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;

namespace Niguang {
    public sealed class MixerTarget {
        public string EndpointId {get;set;}
        public bool Device {get;set;}
        public string[] Sessions {get;set;}
    }
    public sealed class MixerItem {
        public string Key {get;set;}
        public string Name {get;set;}
        public string IconPath {get;set;}
        public int Volume {get;set;}
        public bool Muted {get;set;}
        public MixerTarget Target {get;set;}
    }
    public sealed class MixerSnapshot {
        public string EndpointId {get;set;}
        public string DeviceName {get;set;}
        public MixerItem Master {get;set;}
        public MixerItem[] Apps {get;set;}
    }
    public interface IAudioMixer {
        MixerSnapshot Read();
        void Write(MixerTarget target,int? volume,bool? muted);
    }
    // Each operation owns and releases its COM references on the calling worker
    // thread. The UI retains identifiers, never native session/index pointers.
    public sealed class WindowsAudioMixer : IAudioMixer {
        static readonly Guid EventId=new Guid("052f7248-b3bc-46da-927b-7563a02ed53c");
        readonly Dictionary<string,string[]> names=new Dictionary<string,string[]>();
        public MixerSnapshot Read(){
            IAudioEnumerator enumerator=(IAudioEnumerator)new AudioEnumerator();IAudioDevice device=null;object endpoint=null,manager=null;IMixerSessions sessions=null;
            try{
                Check(enumerator.GetDefaultAudioEndpoint(0,1,out device));string endpointId;Check(device.GetId(out endpointId));
                string deviceName=DeviceName(device);
                endpoint=Activate(device,typeof(IMixerEndpoint));var level=(IMixerEndpoint)endpoint;float masterVolume;bool masterMute;Check(level.GetMasterVolumeLevelScalar(out masterVolume));Check(level.GetMute(out masterMute));
                var snapshot=new MixerSnapshot{EndpointId=endpointId,DeviceName=deviceName,Master=new MixerItem{Key="device:"+endpointId,Name="当前设备音量",Volume=Percent(masterVolume),Muted=masterMute,Target=new MixerTarget{EndpointId=endpointId,Device=true}}};
                manager=Activate(device,typeof(IMixerManager));Check(((IMixerManager)manager).GetSessionEnumerator(out sessions));int count;Check(sessions.GetCount(out count));
                var apps=new Dictionary<string,List<MixerSession>>();
                for(int i=0;i<count;i++){
                    object raw=null;try{
                        Check(sessions.GetSession(i,out raw));var control=(IMixerControl)raw;int state;Check(control.GetState(out state));if(state==2)continue;
                        string id;Check(control.GetSessionInstanceIdentifier(out id));uint pid;Check(control.GetProcessId(out pid));
                        float volume;bool mute;var simple=(IMixerSimple)raw;Check(simple.GetMasterVolume(out volume));Check(simple.GetMute(out mute));
                        string display;Check(control.GetDisplayName(out display));var name=Name(id,pid,display,control.IsSystemSoundsSession()==0);
                        var entry=new MixerSession{Id=id,Name=name[0],Path=name[1],Volume=Percent(volume),Muted=mute};
                        string key=String.IsNullOrEmpty(name[1])?name[0]+":"+pid:name[1].ToLowerInvariant();List<MixerSession> list;if(!apps.TryGetValue(key,out list)){list=new List<MixerSession>();apps.Add(key,list);}list.Add(entry);
                    }catch(COMException){/* Sessions can expire between enumeration and inspection. */}
                    finally{Release(raw);}
                }
                snapshot.Apps=apps.Select(group=>new MixerItem{Key=endpointId+"|"+group.Key,Name=group.Value[0].Name,IconPath=group.Value[0].Path,Volume=group.Value.Max(s=>s.Volume),Muted=group.Value.All(s=>s.Muted),Target=new MixerTarget{EndpointId=endpointId,Sessions=group.Value.Select(s=>s.Id).ToArray()}}).OrderBy(s=>s.Name,StringComparer.CurrentCultureIgnoreCase).ToArray();return snapshot;
            }finally{Release(sessions);Release(manager);Release(endpoint);Release(device);Release(enumerator);}
        }
        public void Write(MixerTarget target,int? volume,bool? muted){
            if(target==null || String.IsNullOrEmpty(target.EndpointId) || (!volume.HasValue && !muted.HasValue))throw new ArgumentException("音量操作参数无效");
            if(volume.HasValue && (volume.Value<0 || volume.Value>100))throw new ArgumentOutOfRangeException("volume");
            IAudioEnumerator enumerator=(IAudioEnumerator)new AudioEnumerator();IAudioDevice device=null;object manager=null;IMixerSessions sessions=null;
            try{
                Check(enumerator.GetDefaultAudioEndpoint(0,1,out device));string current;Check(device.GetId(out current));
                if(current!=target.EndpointId)throw new InvalidOperationException("播放设备已切换，请等待列表刷新后再调节");
                Guid context=EventId;
                if(target.Device){object raw=Activate(device,typeof(IMixerEndpoint));try{var endpoint=(IMixerEndpoint)raw;if(volume.HasValue)Check(endpoint.SetMasterVolumeLevelScalar(volume.Value/100f,ref context));if(muted.HasValue)Check(endpoint.SetMute(muted.Value,ref context));}finally{Release(raw);}return;}
                if(target.Sessions==null || target.Sessions.Length==0)throw new ArgumentException("没有可调整的应用会话");
                var wanted=new HashSet<string>(target.Sessions,StringComparer.Ordinal);int changed=0;
                manager=Activate(device,typeof(IMixerManager));Check(((IMixerManager)manager).GetSessionEnumerator(out sessions));int count;Check(sessions.GetCount(out count));
                for(int i=0;i<count;i++){
                    object raw=null;bool selected=false;try{
                        Check(sessions.GetSession(i,out raw));var control=(IMixerControl)raw;string id;Check(control.GetSessionInstanceIdentifier(out id));if(!wanted.Contains(id))continue;
                        selected=true;
                        int state;Check(control.GetState(out state));if(state==2)continue;
                        var simple=(IMixerSimple)raw;if(volume.HasValue)Check(simple.SetMasterVolume(volume.Value/100f,ref context));if(muted.HasValue)Check(simple.SetMute(muted.Value,ref context));changed++;
                    }catch(COMException){if(selected)throw;/* An unrelated session may disappear during enumeration. */}finally{Release(raw);}
                }
                if(changed==0)throw new InvalidOperationException("应用的音频会话已结束，请等待列表刷新后重试");
            }finally{Release(sessions);Release(manager);Release(device);Release(enumerator);}
        }
        string[] Name(string cacheKey,uint pid,string display,bool system){
            if(system)return new[]{"系统声音",""};
            string[] cached;if(names.TryGetValue(cacheKey,out cached))return cached;
            string path="",fallback="应用 · "+pid;
            try{using(var process=Process.GetProcessById((int)pid)){fallback=process.ProcessName;try{path=process.MainModule.FileName;var description=FileVersionInfo.GetVersionInfo(path).FileDescription;if(!String.IsNullOrWhiteSpace(description))fallback=description;}catch(System.ComponentModel.Win32Exception){}}}catch(ArgumentException){}catch(InvalidOperationException){}
            string label=String.IsNullOrWhiteSpace(display) || display.StartsWith("@",StringComparison.Ordinal)?fallback:display;
            if(names.Count>256)names.Clear();cached=new[]{label,path};names[cacheKey]=cached;return cached;
        }
        static string DeviceName(IAudioDevice device){IAudioProperties properties;Check(device.OpenPropertyStore(0,out properties));try{var key=new AudioPropertyKey{Id=new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),Index=14};AudioValue value;Check(properties.GetValue(ref key,out value));try{return value.Type==31?Marshal.PtrToStringUni(value.Pointer):"默认播放设备";}finally{PropVariantClear(ref value);}}finally{Release(properties);}}
        static object Activate(IAudioDevice device,Type type){var id=type.GUID;IntPtr pointer;Check(device.Activate(ref id,23,IntPtr.Zero,out pointer));try{return Marshal.GetObjectForIUnknown(pointer);}finally{Marshal.Release(pointer);}}
        static int Percent(float value){return Math.Max(0,Math.Min(100,(int)Math.Round(value*100)));}
        static void Check(int hr){Marshal.ThrowExceptionForHR(hr);}
        static void Release(object value){if(value!=null && Marshal.IsComObject(value))Marshal.ReleaseComObject(value);}
        [DllImport("ole32.dll")]static extern int PropVariantClear(ref AudioValue value);
        sealed class MixerSession{public string Id,Name,Path;public int Volume;public bool Muted;}
    }
    [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IMixerManager{
        [PreserveSig]int GetAudioSessionControl(IntPtr guid,uint flags,out IntPtr control);[PreserveSig]int GetSimpleAudioVolume(IntPtr guid,uint flags,out IntPtr volume);[PreserveSig]int GetSessionEnumerator(out IMixerSessions sessions);
    }
    [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IMixerSessions{[PreserveSig]int GetCount(out int count);[PreserveSig]int GetSession(int index,[MarshalAs(UnmanagedType.IUnknown)]out object control);}
    [ComImport,Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IMixerControl{
        [PreserveSig]int GetState(out int state);[PreserveSig]int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)]out string value);[PreserveSig]int SetDisplayName(IntPtr name,IntPtr context);[PreserveSig]int GetIconPath(out IntPtr path);[PreserveSig]int SetIconPath(IntPtr path,IntPtr context);[PreserveSig]int GetGroupingParam(out Guid value);[PreserveSig]int SetGroupingParam(IntPtr value,IntPtr context);[PreserveSig]int RegisterAudioSessionNotification(IntPtr events);[PreserveSig]int UnregisterAudioSessionNotification(IntPtr events);
        [PreserveSig]int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)]out string value);[PreserveSig]int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)]out string value);[PreserveSig]int GetProcessId(out uint pid);[PreserveSig]int IsSystemSoundsSession();
    }
    [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IMixerSimple{
        [PreserveSig]int SetMasterVolume(float volume,ref Guid context);[PreserveSig]int GetMasterVolume(out float volume);[PreserveSig]int SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,ref Guid context);[PreserveSig]int GetMute([MarshalAs(UnmanagedType.Bool)]out bool mute);
    }
    [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IMixerEndpoint{
        [PreserveSig]int RegisterControlChangeNotify(IntPtr callback);[PreserveSig]int UnregisterControlChangeNotify(IntPtr callback);[PreserveSig]int GetChannelCount(out uint count);
        [PreserveSig]int SetMasterVolumeLevel(float volume,ref Guid context);[PreserveSig]int SetMasterVolumeLevelScalar(float volume,ref Guid context);[PreserveSig]int GetMasterVolumeLevel(out float volume);[PreserveSig]int GetMasterVolumeLevelScalar(out float volume);
        [PreserveSig]int SetChannelVolumeLevel(uint channel,float volume,ref Guid context);[PreserveSig]int SetChannelVolumeLevelScalar(uint channel,float volume,ref Guid context);[PreserveSig]int GetChannelVolumeLevel(uint channel,out float volume);[PreserveSig]int GetChannelVolumeLevelScalar(uint channel,out float volume);
        [PreserveSig]int SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,ref Guid context);[PreserveSig]int GetMute([MarshalAs(UnmanagedType.Bool)]out bool mute);
    }
}
