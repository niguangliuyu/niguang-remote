using System;
using System.IO;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Niguang {
    public interface IAudioRouteDevices {
        string VirtualId {get;}
        string Default(int role);
        bool Active(string id);
        string Fallback(int role);
        void SetDefault(string id,int role);
    }
    public sealed class AudioRouteSnapshot {
        public string VirtualId {get;set;}
        public string[] Defaults {get;set;}
        public Dictionary<string,bool> Mutes {get;set;}
        public bool LocalMuteApplied {get;set;}
    }
    public interface IAudioMuteDevices {string[] Outputs();bool Muted(string id);void SetMuted(string id,bool muted);}
    // Only endpoint mute is changed here; application gain and client gain stay independent.
    public sealed class AudioRouteSession {
        readonly IAudioRouteDevices devices;readonly string path;
        public AudioRouteSession(IAudioRouteDevices devices,string path){this.devices=devices;this.path=path;}
        AudioRouteSnapshot Load(){var s=Json.Read<AudioRouteSnapshot>(File.ReadAllText(path));if(s.Defaults==null || s.Defaults.Length!=3 || String.IsNullOrEmpty(s.VirtualId))throw new InvalidDataException("音频恢复快照无效");return s;}
        public void Remember(){
            string target=devices.VirtualId;if(String.IsNullOrEmpty(target) || !devices.Active(target))throw new InvalidOperationException("未找到 Steam 虚拟扬声器，请先完成音频组件安装");
            AudioRouteSnapshot snapshot=File.Exists(path)?Load():new AudioRouteSnapshot{VirtualId=target,Defaults=new string[3]};
            if(snapshot.VirtualId!=target)throw new InvalidOperationException("虚拟扬声器已变化，请先恢复原音频路由");
            for(int role=0;role<3;role++){
                string current=devices.Default(role);
                if(Usable(current,target))snapshot.Defaults[role]=current;
                else if(String.IsNullOrEmpty(snapshot.Defaults[role]) || snapshot.Defaults[role]==target)snapshot.Defaults[role]=devices.Fallback(role);
            }
            // A virtual default is valid after unplugging headphones. Save an
            // available local destination (or defer local restoration) instead
            // of preventing an otherwise valid remote audio session.
            Json.Save(path,snapshot);
        }
        public void Prepare(){
            Remember();string target=devices.VirtualId;
            try{for(int role=0;role<3;role++){devices.SetDefault(target,role);if(devices.Default(role)!=target)throw new InvalidOperationException("虚拟扬声器路由未生效");}}
            catch{try{Restore(false);}catch{}throw;}
        }
        bool Usable(string id,string virtualId){return !String.IsNullOrEmpty(id) && id!=virtualId && devices.Active(id);}
        public void SetLocalMuted(bool muted){
            Remember();var snapshot=Load();var volume=devices as IAudioMuteDevices;if(volume==null)throw new InvalidOperationException("当前音频组件不支持本机静音");
            if(snapshot.Mutes==null || !snapshot.LocalMuteApplied)snapshot.Mutes=new Dictionary<string,bool>();
            var outputs=volume.Outputs();foreach(string id in outputs)if(id!=snapshot.VirtualId && devices.Active(id) && !snapshot.Mutes.ContainsKey(id))snapshot.Mutes[id]=volume.Muted(id);
            snapshot.LocalMuteApplied=true;Json.Save(path,snapshot);
            foreach(string id in outputs)if(id!=snapshot.VirtualId && devices.Active(id))volume.SetMuted(id,muted);
        }
        public bool Restore(bool complete,bool muteAfter=false,bool keepLocalMute=false){
            if(muteAfter)SetLocalMuted(true);
            if(!File.Exists(path))return true;var snapshot=Load();bool pending=false;
            for(int role=0;role<3;role++){
                string current=devices.Default(role);
                // Respect a physical endpoint the user selected while streaming.
                if(Usable(current,snapshot.VirtualId))continue;
                string original=snapshot.Defaults[role];if(!Usable(original,snapshot.VirtualId))original=devices.Fallback(role);
                if(!Usable(original,snapshot.VirtualId)){pending=true;continue;}
                devices.SetDefault(original,role);if(devices.Default(role)!=original)throw new InvalidOperationException("恢复原播放设备失败，已保留音频快照");
            }
            if(!keepLocalMute && !muteAfter && snapshot.LocalMuteApplied && snapshot.Mutes!=null){
                var volume=devices as IAudioMuteDevices;if(volume==null)throw new InvalidOperationException("当前音频组件不支持静音恢复");
                foreach(var item in snapshot.Mutes){if(!devices.Active(item.Key)){pending=true;continue;}volume.SetMuted(item.Key,item.Value);}
            }
            // Keep the pre-session mute baseline across a muted reconnect window.
            // Otherwise reconnecting would record our own end mute as the user's
            // original state and could leave the PC muted after policy is disabled.
            if(!pending && !keepLocalMute && !muteAfter)snapshot.LocalMuteApplied=false;
            if(!pending && complete)File.Delete(path);else Json.Save(path,snapshot);return !pending;
        }
    }
    public static class AudioRoute {
        public static bool IsUserAction(string action){return Array.IndexOf(new[]{"audio-remember","audio-prepare","audio-host-muted","audio-host-audible","audio-local-muted","audio-local-audible","audio-suspend","audio-suspend-muted","audio-restore","audio-restore-muted"},action)>=0;}
        public static string Marker {get{return Path.Combine(Paths.Root,"audio-route-owned");}}
        static string Snapshot {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"niguang","audio-route.json");}}
        static string DriverSnapshot {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"niguang","audio-driver-defaults.json");}}
        public static string VirtualId(){using(var devices=new WindowsAudioRouteDevices())return devices.VirtualId;}
        public static string[] Defaults(){using(var devices=new WindowsAudioRouteDevices())return new[]{devices.Default(0),devices.Default(1),devices.Default(2)};}
        public static void DriverDefaults(bool save){
            if(save){if(File.Exists(DriverSnapshot))throw new InvalidOperationException("存在未恢复的驱动安装音频快照");Json.Save(DriverSnapshot,Defaults());return;}
            if(!File.Exists(DriverSnapshot))return;
            var defaults=Json.Read<string[]>(File.ReadAllText(DriverSnapshot));if(defaults==null || defaults.Length!=3)throw new InvalidDataException("驱动安装音频快照无效");
            using(var devices=new WindowsAudioRouteDevices()){for(int role=0;role<3;role++){string current=devices.Default(role);if(current==devices.VirtualId || String.IsNullOrEmpty(current)){if(!devices.Active(defaults[role]))throw new InvalidOperationException("安装前的播放设备不可用，快照已保留");devices.SetDefault(defaults[role],role);if(devices.Default(role)!=defaults[role])throw new InvalidOperationException("安装后恢复播放设备失败");}}}File.Delete(DriverSnapshot);
        }
        public static bool UserAction(string action){using(var devices=new WindowsAudioRouteDevices()){var session=new AudioRouteSession(devices,Snapshot);
            if(action=="audio-remember"){session.Remember();return true;}
            if(action=="audio-prepare"){session.Prepare();return true;}
            if(action=="audio-host-muted" || action=="audio-host-audible"){session.SetLocalMuted(action=="audio-host-muted");session.Restore(false,false,true);return true;}
            if(action=="audio-local-muted" || action=="audio-local-audible"){session.SetLocalMuted(action=="audio-local-muted");return true;}
            if(action=="audio-suspend" || action=="audio-suspend-muted")return session.Restore(false,action.EndsWith("-muted"));
            if(action=="audio-restore" || action=="audio-restore-muted")return session.Restore(true,action.EndsWith("-muted"));
            throw new ArgumentException("未知音频路由操作");}}
    }
    sealed class WindowsAudioRouteDevices : IAudioRouteDevices,IAudioMuteDevices,IDisposable {
        IAudioEnumerator enumerator=(IAudioEnumerator)new AudioEnumerator();
        IAudioPolicy policy;
        public string VirtualId {get{
            IAudioCollection list;Check(enumerator.EnumAudioEndpoints(0,1,out list));try{uint count;Check(list.GetCount(out count));for(uint i=0;i<count;i++){IAudioDevice d;Check(list.Item(i,out d));try{IAudioProperties props;Check(d.OpenPropertyStore(0,out props));try{var key=new AudioPropertyKey{Id=new Guid("026e516e-b814-414b-83cd-856d6fef4822"),Index=2};AudioValue value;Check(props.GetValue(ref key,out value));string name;try{name=value.Type==31?Marshal.PtrToStringUni(value.Pointer):null;}finally{PropVariantClear(ref value);}if(name=="Steam Streaming Speakers"){string id;Check(d.GetId(out id));return id;}}finally{Release(props);}}finally{Release(d);}}return null;}finally{Release(list);}
        }}
        public string Default(int role){IAudioDevice device;int hr=enumerator.GetDefaultAudioEndpoint(0,role,out device);if(hr!=0)return null;try{string id;Check(device.GetId(out id));return id;}finally{Release(device);}}
        public bool Active(string id){if(String.IsNullOrEmpty(id))return false;IAudioDevice device;int hr=enumerator.GetDevice(id,out device);if(hr!=0)return false;try{uint state;Check(device.GetState(out state));return state==1;}finally{Release(device);}}
        public string Fallback(int role){
            string virtualId=VirtualId;
            foreach(int candidate in new[]{role,1,0,2}){string id=Default(candidate);if(!String.IsNullOrEmpty(id) && id!=virtualId && Active(id))return id;}
            IAudioCollection list;Check(enumerator.EnumAudioEndpoints(0,1,out list));string best=null;int bestRank=Int32.MaxValue;
            try{uint count;Check(list.GetCount(out count));for(uint i=0;i<count;i++){
                IAudioDevice device;Check(list.Item(i,out device));try{string id;Check(device.GetId(out id));if(id==virtualId)continue;
                    IAudioProperties properties;Check(device.OpenPropertyStore(0,out properties));try{
                        string name=(Text(properties,new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"),14)+" "+Text(properties,new Guid("026e516e-b814-414b-83cd-856d6fef4822"),2)).ToLowerInvariant();
                        bool virtualDevice=false;foreach(string part in new[]{"steam streaming","virtual","vb-audio","cable input","voicemeeter","虚拟"})if(name.Contains(part))virtualDevice=true;if(virtualDevice)continue;
                        var key=new AudioPropertyKey{Id=new Guid("1da5d803-d492-4edd-8c23-e0c0ffee7f0e"),Index=0};AudioValue value;int form=10;
                        if(properties.GetValue(ref key,out value)>=0){try{if(value.Type==19)form=(int)value.Number;}finally{PropVariantClear(ref value);}}
                        int rank=form==3 || form==5 || form==6?0:form==1?1:form==9?2:3;
                        if(rank<bestRank || (rank==bestRank && String.CompareOrdinal(id,best)<0)){best=id;bestRank=rank;}
                    }finally{Release(properties);}
                }catch(COMException){/* A device may disappear during enumeration. */}finally{Release(device);}
            }}finally{Release(list);}return best;
        }
        static string Text(IAudioProperties properties,Guid id,uint index){var key=new AudioPropertyKey{Id=id,Index=index};AudioValue value;if(properties.GetValue(ref key,out value)<0)return "";try{return value.Type==31?Marshal.PtrToStringUni(value.Pointer)??"":"";}finally{PropVariantClear(ref value);}}
        public void SetDefault(string id,int role){if(policy==null)policy=(IAudioPolicy)new AudioPolicy();Check(policy.SetDefaultEndpoint(id,role));}
        public string[] Outputs(){IAudioCollection list;Check(enumerator.EnumAudioEndpoints(0,1,out list));try{uint count;Check(list.GetCount(out count));var result=new List<string>();for(uint i=0;i<count;i++){IAudioDevice d;Check(list.Item(i,out d));try{string id;Check(d.GetId(out id));result.Add(id);}finally{Release(d);}}return result.ToArray();}finally{Release(list);}}
        object Volume(string id){IAudioDevice device;Check(enumerator.GetDevice(id,out device));try{var iid=typeof(IAudioLocalMute).GUID;IntPtr pointer;Check(device.Activate(ref iid,23,IntPtr.Zero,out pointer));try{return Marshal.GetObjectForIUnknown(pointer);}finally{Marshal.Release(pointer);}}finally{Release(device);}}
        public bool Muted(string id){object raw=Volume(id);try{bool value;Check(((IAudioLocalMute)raw).GetMute(out value));return value;}finally{Release(raw);}}
        public void SetMuted(string id,bool value){object raw=Volume(id);try{Guid context=Guid.Empty;Check(((IAudioLocalMute)raw).SetMute(value,ref context));}finally{Release(raw);}}
        public void Dispose(){Release(policy);Release(enumerator);policy=null;enumerator=null;}
        static void Check(int hr){Marshal.ThrowExceptionForHR(hr);}
        static void Release(object value){if(value!=null && Marshal.IsComObject(value))Marshal.ReleaseComObject(value);}
        [DllImport("ole32.dll")]static extern int PropVariantClear(ref AudioValue value);
    }
    [ComImport,Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]class AudioEnumerator{}
    [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IAudioEnumerator{[PreserveSig]int EnumAudioEndpoints(int flow,uint state,out IAudioCollection devices);[PreserveSig]int GetDefaultAudioEndpoint(int flow,int role,out IAudioDevice device);[PreserveSig]int GetDevice([MarshalAs(UnmanagedType.LPWStr)]string id,out IAudioDevice device);}
    [ComImport,Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IAudioCollection{[PreserveSig]int GetCount(out uint count);[PreserveSig]int Item(uint index,out IAudioDevice device);}
    [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IAudioDevice{[PreserveSig]int Activate(ref Guid iid,uint ctx,IntPtr param,out IntPtr value);[PreserveSig]int OpenPropertyStore(uint mode,out IAudioProperties store);[PreserveSig]int GetId([MarshalAs(UnmanagedType.LPWStr)]out string id);[PreserveSig]int GetState(out uint state);}
    [StructLayout(LayoutKind.Sequential)]struct AudioPropertyKey{public Guid Id;public uint Index;}
    [StructLayout(LayoutKind.Explicit,Size=24)]struct AudioValue{[FieldOffset(0)]public ushort Type;[FieldOffset(8)]public IntPtr Pointer;[FieldOffset(8)]public uint Number;}
    [ComImport,Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IAudioProperties{[PreserveSig]int GetCount(out uint count);[PreserveSig]int GetAt(uint index,out AudioPropertyKey key);[PreserveSig]int GetValue(ref AudioPropertyKey key,out AudioValue value);}
    [ComImport,Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")]class AudioPolicy{}
    [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IAudioLocalMute{
        void Register();void Unregister();void GetChannelCount();void SetMasterVolume();void SetMasterScalar();void GetMasterVolume();void GetMasterScalar();void SetChannelVolume();void SetChannelScalar();void GetChannelVolume();void GetChannelScalar();
        [PreserveSig]int SetMute([MarshalAs(UnmanagedType.Bool)]bool muted,ref Guid context);[PreserveSig]int GetMute([MarshalAs(UnmanagedType.Bool)]out bool muted);
    }
    // IPolicyConfig vtable used by Sunshine's Windows audio implementation.
    [ComImport,Guid("f8679f50-850a-41cf-9c72-430f290290c8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IAudioPolicy{
        void GetMixFormat();void GetDeviceFormat();void ResetDeviceFormat();void SetDeviceFormat();void GetProcessingPeriod();void SetProcessingPeriod();void GetShareMode();void SetShareMode();void GetPropertyValue();void SetPropertyValue();
        [PreserveSig]int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)]string id,int role);
    }
}
