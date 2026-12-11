using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace Niguang {
    public sealed class DisplaySnapshot { public byte[] Paths {get;set;} public byte[] Modes {get;set;} public uint Count {get;set;} public uint ModeCount {get;set;} public int? PhysicalScalePercent {get;set;} }
    public static class WindowsDesktop {
        public static Action<string> PrivacyTrace;
        static void TracePrivacy(string stage){if(PrivacyTrace!=null)PrivacyTrace(stage);Paths.Log("privacy sequence: "+stage);}
        public static int ActivePhysicalOutputs(){var state=Query(2);int count=0;for(int i=0;i<state.Count;i++)if(Friendly(At(state,i))!="VDD by MTT")count++;return count;}
        [DllImport("user32.dll")] static extern int GetDisplayConfigBufferSizes(uint flags,out uint paths,out uint modes);
        [DllImport("user32.dll")] static extern int QueryDisplayConfig(uint flags,ref uint paths,[In,Out]byte[] data,ref uint modes,[In,Out]byte[] modeData,IntPtr topology);
        [DllImport("user32.dll",EntryPoint="SetDisplayConfig")] static extern int SetDisplayConfigNative(uint paths,byte[] data,uint modes,byte[] modeData,uint flags);
        [DllImport("user32.dll",EntryPoint="DisplayConfigGetDeviceInfo")] static extern int DisplayConfigGetDeviceInfoNative([In,Out]byte[] packet);
        [DllImport("user32.dll")] static extern int DisplayConfigSetDeviceInfo([In,Out]byte[] packet);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool EnumDisplaySettingsW(string device,int mode,[In,Out]byte[] data);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern bool EnumDisplayDevicesW(string device,uint index,[In,Out]byte[] data,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int ChangeDisplaySettingsExW(string device,byte[] mode,IntPtr hwnd,uint flags,IntPtr param);
        [DllImport("user32.dll",SetLastError=true)] static extern bool LockWorkStation();
        [DllImport("user32.dll",SetLastError=true)] static extern IntPtr OpenInputDesktop(uint flags,bool inherit,uint access);
        [DllImport("user32.dll",SetLastError=true)] static extern bool SetThreadDesktop(IntPtr desktop);
        [DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr desktop);
        [ThreadStatic]static List<IntPtr> helperDesktops;
        static bool RebindInputDesktop(){
            // Session lock/unlock may change the input desktop after a helper
            // starts. Retry only the explicit access-denied result, in this
            // short-lived interactive helper, never in the service thread.
            if(helperDesktops==null)return false;
            IntPtr desktop=OpenInputDesktop(0,false,0x10000000);if(desktop==IntPtr.Zero)return false;
            if(!SetThreadDesktop(desktop)){CloseDesktop(desktop);return false;}
            helperDesktops.Add(desktop);return true;
        }
        static int SetDisplayConfig(uint paths,byte[] data,uint modes,byte[] modeData,uint flags){
            for(int attempt=0;;attempt++){int code=SetDisplayConfigNative(paths,data,modes,modeData,flags);if(code!=5 || attempt==3 || !RebindInputDesktop())return code;System.Threading.Thread.Sleep(50);}
        }
        static int DisplayConfigGetDeviceInfo(byte[] packet){
            for(int attempt=0;;attempt++){int code=DisplayConfigGetDeviceInfoNative(packet);if(code!=5 || attempt==3 || !RebindInputDesktop())return code;System.Threading.Thread.Sleep(50);}
        }
        [DllImport("kernel32.dll")] public static extern uint WTSGetActiveConsoleSessionId();
        [DllImport("wtsapi32.dll")] static extern bool WTSQuerySessionInformationW(IntPtr server,uint session,int type,out IntPtr data,out uint bytes);
        [DllImport("wtsapi32.dll")] static extern void WTSFreeMemory(IntPtr data);
        static void Put(byte[] b,int offset,uint value) { Array.Copy(BitConverter.GetBytes(value),0,b,offset,4); }
        static uint Get(byte[] b,int offset) { return BitConverter.ToUInt32(b,offset); }
        static void Check(int code,string operation) { if(code!=0) throw new Win32Exception(code,operation+" (Windows "+code+")"); }
        public static bool Locked() {
            IntPtr data;uint bytes;
            if(!WTSQuerySessionInformationW(IntPtr.Zero,WTSGetActiveConsoleSessionId(),25,out data,out bytes))throw new Win32Exception();
            try { if(bytes<20 || Marshal.ReadInt32(data)!=1)throw new InvalidOperationException("未知会话状态");return Marshal.ReadInt32(data,16)==0; }
            finally { WTSFreeMemory(data); }
        }
        public static DisplaySnapshot Query(uint flags) {
            for(int tries=0;tries<4;tries++) {
                uint p,m;int sized=GetDisplayConfigBufferSizes(flags,out p,out m);if(sized==5 && RebindInputDesktop()){System.Threading.Thread.Sleep(50);continue;}Check(sized,"读取显示器数量");
                byte[] paths=new byte[p*72],modes=new byte[m*64];int code=QueryDisplayConfig(flags,ref p,paths,ref m,modes,IntPtr.Zero);
                if(code==122)continue;if(code==5 && RebindInputDesktop()){System.Threading.Thread.Sleep(50);continue;}Check(code,"读取显示布局");Array.Resize(ref paths,(int)p*72);Array.Resize(ref modes,(int)m*64);
                return new DisplaySnapshot{Paths=paths,Modes=modes,Count=p,ModeCount=m};
            }
            throw new InvalidOperationException("显示布局正在变化，请稍后重试");
        }
        static byte[] DevicePacket(byte[] path,bool target) {
            byte[] data=new byte[target?420:84];Put(data,0,target?2u:1u);Put(data,4,(uint)data.Length);
            Array.Copy(path,target?20:0,data,8,8);Array.Copy(path,target?28:8,data,16,4);Check(DisplayConfigGetDeviceInfo(data),"读取显示器标识");return data;
        }
        static string Friendly(byte[] path) { return Encoding.Unicode.GetString(DevicePacket(path,true),36,128).Split('\0')[0]; }
        static string Source(byte[] path) { return Encoding.Unicode.GetString(DevicePacket(path,false),20,64).Split('\0')[0]; }
        static byte[] At(DisplaySnapshot s,int i) { byte[] p=new byte[72];Array.Copy(s.Paths,i*72,p,0,72);return p; }
        static string TargetKey(byte[] path){return Convert.ToBase64String(path.Skip(20).Take(12).ToArray());}
        static string SourceKey(byte[] path){return Convert.ToBase64String(path.Take(12).ToArray());}
        static string MonitorPath(byte[] path){return Encoding.Unicode.GetString(DevicePacket(path,true),164,256).Split('\0')[0];}
        static string HardwareId(byte[] path){var parts=MonitorPath(path).Split('#');return parts.Length>1?parts[1]:MonitorPath(path);}
        static void SaveSnapshot(){
            if(File.Exists(Paths.Snapshot))return;
            var snapshot=Query(2);var scales=new HashSet<int>();
            for(int i=0;i<snapshot.Count;i++){var p=At(snapshot,i);if(Friendly(p)!="VDD by MTT"){var scale=ScalePercent(p);if(scale.HasValue)scales.Add(scale.Value);}}
            if(scales.Count>1)throw new InvalidOperationException("当前版本暂不支持实体屏之间使用不同缩放比例");
            snapshot.PhysicalScalePercent=scales.Count==1?(int?)scales.First():150;Json.Save(Paths.Snapshot,snapshot);
        }
        static byte[] Mode(DisplaySnapshot snapshot,uint index){if(index>=snapshot.ModeCount)throw new InvalidDataException("显示模式索引无效");var mode=new byte[64];Array.Copy(snapshot.Modes,(int)index*64,mode,0,64);return mode;}
        static int? ScalePercent(byte[] path){
            var packet=new byte[32];Put(packet,0,unchecked((uint)-3));Put(packet,4,32);Array.Copy(path,0,packet,8,12);
            if(DisplayConfigGetDeviceInfo(packet)!=0)return null;
            int[] values={100,125,150,175,200,225,250,300,350,400,450,500};int index=BitConverter.ToInt32(packet,24)-BitConverter.ToInt32(packet,20);
            return index>=0 && index<values.Length?(int?)values[index]:null;
        }
        // The Shell view can span monitors with different DPIs. Read the
        // primary display's scale through the same CCD source used by SetScale.
        public static uint PrimaryDesktopDpi(){return PrimaryDesktopDpi(Query(2),ScalePercent);}
        public static uint PrimaryDesktopDpi(DisplaySnapshot state,Func<byte[],int?> readScale){
            byte[] primary=null;
            for(int i=0;i<state.Count;i++){var path=At(state,i);var mode=Mode(state,Get(path,12));if(BitConverter.ToInt32(mode,28)!=0||BitConverter.ToInt32(mode,32)!=0)continue;
                if(primary!=null&&SourceKey(primary)!=SourceKey(path))throw new InvalidOperationException("无法唯一确认桌面主屏，未移动图标");primary=path;
            }
            if(primary==null)return 0;int? scale=readScale(primary);if(!scale.HasValue||scale.Value<100||scale.Value>500)return 0;return (uint)(scale.Value*96/100);
        }
        public static object Inspect() {
            var s=Query(2);var targets=new List<object>();
            for(int i=0;i<s.Count;i++) {
                byte[] p=At(s,i);uint index=Get(p,12);
                targets.Add(new {name=Friendly(p),source=Source(p),target=TargetKey(p),hardwareId=HardwareId(p),monitorPath=MonitorPath(p),width=index<s.ModeCount?Get(s.Modes,(int)index*64+16):0,height=index<s.ModeCount?Get(s.Modes,(int)index*64+20):0,x=index<s.ModeCount?BitConverter.ToInt32(s.Modes,(int)index*64+28):0,y=index<s.ModeCount?BitConverter.ToInt32(s.Modes,(int)index*64+32):0,refreshNumerator=Get(p,48),refreshDenominator=Get(p,52),scalePercent=ScalePercent(p)});
            }
            return new {locked=Locked(),targets=targets};
        }
        public static void SetScale(int percent,bool virtualOnly=false,bool physicalOnly=false){
            int[] values={100,125,150,175,200,225,250,300,350,400,450,500};var s=Query(2);var seen=new HashSet<string>();
            if(!values.Contains(percent))throw new ArgumentException("不支持的缩放比例");
            for(int i=0;i<s.Count;i++){
                var path=At(s,i);if(virtualOnly && Friendly(path)!="VDD by MTT")continue;if(physicalOnly && Friendly(path)=="VDD by MTT")continue;var source=Source(path);if(!seen.Add(source))continue;
                var packet=new byte[32];Put(packet,0,unchecked((uint)-3));Put(packet,4,32);Array.Copy(path,0,packet,8,12);Check(DisplayConfigGetDeviceInfo(packet),"读取缩放范围");
                int minimum=BitConverter.ToInt32(packet,20),maximum=BitConverter.ToInt32(packet,28);int relative=Array.IndexOf(values,percent)+minimum;
                if(relative<minimum || relative>maximum)throw new InvalidOperationException("缩放比例超出显示器支持范围");
                var update=new byte[24];Put(update,0,unchecked((uint)-4));Put(update,4,24);Array.Copy(path,0,update,8,12);Put(update,20,unchecked((uint)relative));Check(DisplayConfigSetDeviceInfo(update),"设置显示缩放");
            }
        }
        public static void Prepare(Profile profile) {Prepare(profile,false);}
        public static void PreparePrivate(Profile profile){Prepare(profile,true);}
        static void TraceCaptureGeometry(string stage){
            // Read-only evidence. Never log monitor names, IDs, paths or user data.
            try{var state=Query(2);var target=VirtualPath(state);var source=Mode(state,Get(target,12));bool clone=false;for(int i=0;i<state.Count;i++){var path=At(state,i);if(Friendly(path)!="VDD by MTT"&&SourceKey(path)==SourceKey(target))clone=true;}Paths.Log("capture geometry: stage="+stage+" virtual="+Get(source,16)+"x"+Get(source,20)+" mirrored="+clone+" activeOutputs="+state.Count);}
            catch(Exception error){try{Paths.Log("capture geometry unavailable: stage="+stage+" error="+error.GetType().Name);}catch{}}
        }
        static void Prepare(Profile profile,bool privateOnly) {
            if(privateOnly)TraceCaptureGeometry("before-private");
            SaveSnapshot();
            // Virtual-aware enumeration exposes the real VDD adapter even if
            // Windows currently presents a synthetic cross-adapter clone.
            var all=Query(privateOnly?0x11u:1u);byte[] selected=null;
            for(int i=0;i<all.Count;i++) {var p=At(all,i);if(Friendly(p)=="VDD by MTT"){selected=p;break;}}
            if(selected==null)throw new InvalidOperationException("找不到已安装的 VDD by MTT 虚拟屏");
            if(privateOnly){
                // First remove physical outputs without resizing the existing
                // desktop. Only after that transaction succeeds may VDD resize.
                var before=Query(2);byte[] existing=null;for(int i=0;i<before.Count;i++){var p=At(before,i);if(Friendly(p)=="VDD by MTT"){existing=p;break;}}
                byte[] source=null;if(existing!=null){source=Mode(before,Get(existing,12));}else{for(int i=0;i<before.Count;i++){var p=At(before,i);var m=Mode(before,Get(p,12));if(BitConverter.ToInt32(m,28)==0 && BitConverter.ToInt32(m,32)==0){source=m;break;}}}
                if(source==null)throw new InvalidOperationException("未找到可保留尺寸的当前桌面，未开始切屏");
                uint width=Get(source,16),height=Get(source,20);Put(source,4,Get(selected,8));Array.Copy(selected,0,source,8,8);Put(source,28,0);Put(source,32,0);Put(selected,12,0);Put(selected,32,0xffffffff);Put(selected,44,1);Put(selected,68,1);
                Check(SetDisplayConfig(1,selected,1,source,0x60),"验证先关闭实体屏且保留桌面尺寸");Check(SetDisplayConfig(1,selected,1,source,0xa0),"先关闭实体屏");
                var dark=Query(2);var virtualPath=VirtualPath(dark);var unchanged=Mode(dark,Get(virtualPath,12));if(dark.Count!=1 || Get(unchanged,16)!=width || Get(unchanged,20)!=height)throw new InvalidOperationException("无法确认实体屏已关闭且未提前缩放，取消远控");
            }else{
                Put(selected,12,0xffffffff);Put(selected,32,0xffffffff);Put(selected,68,1);
                int code=SetDisplayConfig(1,selected,0,null,0x90);
                if(code!=0)Check(SetDisplayConfig(1,selected,0,null,0x4a0),"启用虚拟屏");
            }
            var active=Query(2);string name=null;
            for(int i=0;i<active.Count;i++){var p=At(active,i);if(Friendly(p)=="VDD by MTT")name=Source(p);}
            if(name==null)throw new InvalidOperationException("虚拟屏启用后未出现在活动显示器中");
            if(privateOnly){
                if(active.Count!=1 || ActivePhysicalOutputs()!=0)throw new InvalidOperationException("实体屏未停用，取消调整远控分辨率");TracePrivacy("physical-off-before-mode");
                // Use CCD for the resize as well. GDI's mode cache can still
                // describe a previous clone while the input desktop is locked.
                var path=VirtualPath(active);var source=Mode(active,Get(path,12));Put(source,16,(uint)profile.Width);Put(source,20,(uint)profile.Height);Put(source,28,0);Put(source,32,0);
                Put(path,12,0);Put(path,32,0xffffffff);Put(path,44,1);Put(path,48,60);Put(path,52,1);Put(path,68,1);
                Check(SetDisplayConfig(1,path,1,source,0x60),"验证黑屏后的远控分辨率");Check(SetDisplayConfig(1,path,1,source,0xa0),"设置黑屏后的远控分辨率");
                var actual=Query(2);var result=VirtualPath(actual);var geometry=Mode(actual,Get(result,12));
                if(actual.Count!=1 || Get(geometry,16)!=profile.Width || Get(geometry,20)!=profile.Height || (ulong)Get(result,48)!=60UL*Get(result,52))throw new InvalidOperationException("黑屏后的虚拟桌面尺寸或刷新率不符，取消远控");
                TracePrivacy("private-mode-ready");TraceCaptureGeometry("private-ready");return;
            }
            var mode=new byte[220];Array.Copy(BitConverter.GetBytes((ushort)220),0,mode,68,2);
            if(!EnumDisplaySettingsW(name,-1,mode))throw new Win32Exception();
            Put(mode,72,0x80000|0x100000|0x400000);Put(mode,172,(uint)profile.Width);Put(mode,176,(uint)profile.Height);Put(mode,184,60);
            Check(ChangeDisplaySettingsExW(name,mode,IntPtr.Zero,2,IntPtr.Zero),"验证分辨率");
            Check(ChangeDisplaySettingsExW(name,mode,IntPtr.Zero,0,IntPtr.Zero),"应用分辨率");
        }
        public static void PrepareExtended(Profile profile){
            SaveSnapshot();
            var baseline=Json.Read<DisplaySnapshot>(File.ReadAllText(Paths.Snapshot));
            var physical=new List<byte[]>();var identities=new Dictionary<string,string>();var monitorPaths=new Dictionary<string,string>();
            for(int i=0;i<baseline.Count;i++){var path=At(baseline,i);if(Friendly(path)!="VDD by MTT")physical.Add(path);}
            if(physical.Count==0)throw new InvalidOperationException("扩展模式需要启用前存在活动实体屏");
            foreach(var p in physical){identities[TargetKey(p)]=HardwareId(p);monitorPaths[TargetKey(p)]=MonitorPath(p);}
            // Ask Windows for valid independent source paths, then replace its
            // suggested physical modes/positions with the exact saved layout.
            Check(SetDisplayConfig(0,null,0,null,0x84),"启用扩展显示拓扑");
            var extended=Query(2);byte[] virtualPath=null;var currentPaths=new List<byte[]>();
            for(int i=0;i<extended.Count;i++){var p=At(extended,i);currentPaths.Add(p);if(Friendly(p)=="VDD by MTT")virtualPath=p;}
            if(virtualPath==null)throw new InvalidOperationException("Windows 未启用 VDD 扩展屏");
            var paths=new List<byte[]>();var modes=new List<byte[]>();var usedSources=new HashSet<string>();var resolvedTargets=new Dictionary<string,string>();int right=0;
            foreach(var original in physical){
                string key=TargetKey(original);var candidates=currentPaths.Where(candidatePath=>Friendly(candidatePath)!="VDD by MTT" && String.Equals(MonitorPath(candidatePath),monitorPaths[key],StringComparison.OrdinalIgnoreCase)).ToArray();
                if(candidates.Length!=1)candidates=currentPaths.Where(candidatePath=>Friendly(candidatePath)!="VDD by MTT" && String.Equals(HardwareId(candidatePath),identities[key],StringComparison.OrdinalIgnoreCase)).ToArray();
                if(candidates.Length!=1)throw new InvalidOperationException("无法唯一识别扩展后的实体屏，已取消本次远控");
                var p=(byte[])candidates[0].Clone();resolvedTargets[key]=TargetKey(p);usedSources.Add(SourceKey(p));
                var sourceMode=Mode(baseline,Get(original,12));Put(sourceMode,4,Get(p,8));Array.Copy(p,0,sourceMode,8,8);
                Put(p,12,(uint)modes.Count);modes.Add(sourceMode);
                var targetMode=Mode(baseline,Get(original,32));Put(targetMode,4,Get(p,28));Array.Copy(p,20,targetMode,8,8);
                Put(p,32,(uint)modes.Count);modes.Add(targetMode);Array.Copy(original,44,p,44,16);Put(p,68,Get(p,68)|1);paths.Add(p);
                right=Math.Max(right,BitConverter.ToInt32(sourceMode,28)+(int)Get(sourceMode,16));
            }
            var virtualSource=Mode(extended,Get(virtualPath,12));
            if(usedSources.Contains(SourceKey(virtualPath)))throw new InvalidOperationException("Windows 未提供独立虚拟显示源");
            Put(virtualPath,12,(uint)modes.Count);Put(virtualPath,32,0xffffffff);Put(virtualPath,48,60);Put(virtualPath,52,1);Put(virtualPath,68,1);
            Put(virtualSource,4,Get(virtualPath,8));Array.Copy(virtualPath,0,virtualSource,8,8);
            Put(virtualSource,16,(uint)profile.Width);Put(virtualSource,20,(uint)profile.Height);Put(virtualSource,28,(uint)right);Put(virtualSource,32,0);
            modes.Add(virtualSource);paths.Add(virtualPath);
            var pathBytes=paths.SelectMany(x=>x).ToArray();var modeBytes=modes.SelectMany(x=>x).ToArray();
            Check(SetDisplayConfig((uint)paths.Count,pathBytes,(uint)modes.Count,modeBytes,0x460),"验证保留实体屏的扩展布局");
            Check(SetDisplayConfig((uint)paths.Count,pathBytes,(uint)modes.Count,modeBytes,0x6a0),"应用保留实体屏的扩展布局");
            var actual=Query(2);
            foreach(var original in physical){
                byte[] found=null;for(int i=0;i<actual.Count;i++){var p=At(actual,i);if(TargetKey(p)==resolvedTargets[TargetKey(original)]){found=p;break;}}
                if(found==null || !Mode(actual,Get(found,12)).Skip(16).Take(20).SequenceEqual(Mode(baseline,Get(original,12)).Skip(16).Take(20)) || (ulong)Get(found,48)*Get(original,52)!=(ulong)Get(original,48)*Get(found,52))
                    throw new InvalidOperationException("扩展屏改变了实体屏布局，已取消本次远控");
            }
            byte[] activeVirtual=null;for(int i=0;i<actual.Count;i++){var p=At(actual,i);if(Friendly(p)=="VDD by MTT")activeVirtual=p;}
            if(activeVirtual==null || Get(Mode(actual,Get(activeVirtual,12)),16)!=profile.Width || Get(Mode(actual,Get(activeVirtual,12)),20)!=profile.Height)
                throw new InvalidOperationException("虚拟扩展屏分辨率未正确应用");
        }
        public static void PrepareWallpaper(Profile profile){
            SaveSnapshot();var original=Json.Read<DisplaySnapshot>(File.ReadAllText(Paths.Snapshot));var panels=new List<byte[]>();for(int i=0;i<original.Count;i++){var p=At(original,i);if(Friendly(p)!="VDD by MTT")panels.Add(p);}if(panels.Count!=1)throw new InvalidOperationException("壁纸方案当前支持一块实体屏");
            // First remove every physical desktop. Explorer and application restore
            // placements must migrate to the sole virtual primary before reattaching
            // the cover-only panel; shifting an existing extended layout is insufficient.
            // The accepted private path disables physical outputs before resizing
            // the virtual source. Never perform the old visible clone resize or a
            // fixed sleep here. The final physical-panel handoff needs attended QA.
            PreparePrivate(profile);var solo=Query(2);var virtualPath=VirtualPath(solo);var virtualMode=Mode(solo,Get(virtualPath,12));Put(virtualMode,28,0);Put(virtualMode,32,0);Put(virtualPath,12,0);Put(virtualPath,32,0xffffffff);
            var all=Query(1);var panel=panels[0];var candidates=new List<byte[]>();for(int i=0;i<all.Count;i++){var p=At(all,i);if(Friendly(p)!="VDD by MTT" && MonitorPath(p)==MonitorPath(panel) && SourceKey(p)!=SourceKey(virtualPath))candidates.Add(p);}
            bool applied=false;foreach(var candidate in candidates.OrderBy(p=>SourceKey(p)==SourceKey(panel)?0:1)){
                var physical=(byte[])candidate.Clone();var source=Mode(original,Get(panel,12));Put(source,4,Get(physical,8));Array.Copy(physical,0,source,8,8);Put(source,28,unchecked((uint)-(int)Get(source,16)));Put(source,32,0);
                var target=Mode(original,Get(panel,32));Put(target,4,Get(physical,28));Array.Copy(physical,20,target,8,8);Put(physical,12,1);Put(physical,32,2);Array.Copy(panel,44,physical,44,16);Put(physical,68,1);
                var paths=virtualPath.Concat(physical).ToArray();var modes=virtualMode.Concat(source).Concat(target).ToArray();if(SetDisplayConfig(2,paths,3,modes,0x460)!=0)continue;Check(SetDisplayConfig(2,paths,3,modes,0x4a0),"接回独立壁纸屏");applied=true;break;
            }if(!applied)throw new InvalidOperationException("无法在保留虚拟主屏的同时接回实体屏");
            var actual=Query(2);var v=VirtualPath(actual);var vm=Mode(actual,Get(v,12));if(SourceKey(v)!=SourceKey(virtualPath)||BitConverter.ToInt32(vm,28)!=0||BitConverter.ToInt32(vm,32)!=0)throw new InvalidOperationException("壁纸方案未保持虚拟主屏");for(int i=0;i<actual.Count;i++){var p=At(actual,i);if(Friendly(p)!="VDD by MTT" && SourceKey(p)==SourceKey(v))throw new InvalidOperationException("壁纸屏必须与远控屏使用独立显示源");}
            Json.Save(Paths.LiveBright,actual);
        }
        public static string VirtualDeviceName(){return Source(VirtualPath(Query(2)));}
        // Enumerate only: never apply/test a topology or edit/restart the driver.
        public static AdaptiveDisplayCapabilities ReadAdaptiveModes(){var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);for(uint i=0;i<128;i++){var device=new byte[840];Put(device,0,840);if(!EnumDisplayDevicesW(null,i,device,0))break;string label=Encoding.Unicode.GetString(device,68,256).TrimEnd('\0');if(label=="Virtual Display Driver"||label=="VDD by MTT"||label.IndexOf("MTT",StringComparison.OrdinalIgnoreCase)>=0)names.Add(Encoding.Unicode.GetString(device,4,64).TrimEnd('\0'));}if(names.Count==0)try{var all=Query(1);for(int i=0;i<all.Count;i++){var path=At(all,i);if(Friendly(path)=="VDD by MTT")names.Add(Source(path));}}catch{}if(names.Count!=1)return new AdaptiveDisplayCapabilities{Version=1,FramesPerSecond=30,Modes=new DisplaySize[0]};var sizes=new List<DisplaySize>();foreach(string name in names)for(int index=0;index<4096;index++){var mode=new byte[220];Array.Copy(BitConverter.GetBytes((ushort)220),0,mode,68,2);if(!EnumDisplaySettingsW(name,index,mode))break;if(Get(mode,184)<60)continue;sizes.Add(new DisplaySize{Width=(int)Get(mode,172),Height=(int)Get(mode,176)});}return new AdaptiveDisplayCapabilities{Version=1,FramesPerSecond=30,Modes=AdaptiveDisplayPolicy.Normalize(sizes)};}
        public static void PrepareTablet(Profile profile){
            SaveSnapshot();MirrorForReconnect();
            var current=Query(2);byte[] virtualPath=null;var physical=new List<byte[]>();
            for(int i=0;i<current.Count;i++){var p=At(current,i);if(Friendly(p)=="VDD by MTT")virtualPath=p;else physical.Add(p);}
            if(virtualPath==null || physical.Count!=1 || SourceKey(physical[0])!=SourceKey(virtualPath))throw new InvalidOperationException("适配 iPad 模式当前需要一块实体屏与 VDD 共享桌面");
            var source=Mode(current,Get(virtualPath,12));Put(source,16,(uint)profile.Width);Put(source,20,(uint)profile.Height);Put(source,28,0);Put(source,32,0);
            var paths=new List<byte[]>();var modes=new List<byte[]>{source};
            // Keep the panel's native target timing; scale the shared tablet-sized
            // desktop into it. VDD receives an exact, unscaled 60 Hz source.
            Put(virtualPath,12,0);Put(virtualPath,32,0xffffffff);Put(virtualPath,44,1);Put(virtualPath,48,60);Put(virtualPath,52,1);paths.Add(virtualPath);
            foreach(var p in physical){var target=Mode(current,Get(p,32));Put(p,12,0);Put(p,32,(uint)modes.Count);Put(p,44,4);modes.Add(target);paths.Add(p);}
            var pathBytes=paths.SelectMany(x=>x).ToArray();var modeBytes=modes.SelectMany(x=>x).ToArray();
            Check(SetDisplayConfig((uint)paths.Count,pathBytes,(uint)modes.Count,modeBytes,0x460),"验证适配 iPad 的共享桌面");
            Check(SetDisplayConfig((uint)paths.Count,pathBytes,(uint)modes.Count,modeBytes,0x6a0),"应用适配 iPad 的共享桌面");
            var actual=Query(2);string shared=null;bool foundVirtual=false;
            for(int i=0;i<actual.Count;i++){var p=At(actual,i);var m=Mode(actual,Get(p,12));if(Get(m,16)!=profile.Width || Get(m,20)!=profile.Height)throw new InvalidOperationException("共享桌面未使用所选 iPad 分辨率");if(shared!=null && shared!=SourceKey(p))throw new InvalidOperationException("适配 iPad 模式未同步到实体屏");shared=SourceKey(p);if(Friendly(p)=="VDD by MTT"){foundVirtual=true;if((ulong)Get(p,48)!=60UL*Get(p,52))throw new InvalidOperationException("虚拟屏未使用 60 Hz");}}
            if(!foundVirtual || actual.Count!=2)throw new InvalidOperationException("适配 iPad 的显示器数量异常");
        }
        public static void PrepareSynchronized(){
            SaveSnapshot();Restore();
            var baseline=Query(2);var physical=new List<byte[]>();
            for(int i=0;i<baseline.Count;i++){var p=At(baseline,i);if(Friendly(p)!="VDD by MTT")physical.Add(p);}
            if(physical.Count!=1)throw new InvalidOperationException("同步模式当前需要一块活动实体屏；多实体屏请使用扩展模式");
            var original=physical[0];string monitor=MonitorPath(original),hardware=HardwareId(original);
            MirrorForReconnect(true);var actual=Query(2);byte[] screen=null,virtualPath=null;
            for(int i=0;i<actual.Count;i++){var p=At(actual,i);if(Friendly(p)=="VDD by MTT")virtualPath=p;else if(String.Equals(MonitorPath(p),monitor,StringComparison.OrdinalIgnoreCase) || String.Equals(HardwareId(p),hardware,StringComparison.OrdinalIgnoreCase))screen=p;}
            if(screen==null || virtualPath==null || SourceKey(screen)!=SourceKey(virtualPath))throw new InvalidOperationException("未能建立实体屏与虚拟屏的同步画面");
            if(!Mode(actual,Get(screen,12)).Skip(16).Take(20).SequenceEqual(Mode(baseline,Get(original,12)).Skip(16).Take(20)) || (ulong)Get(screen,48)*Get(original,52)!=(ulong)Get(original,48)*Get(screen,52))
                throw new InvalidOperationException("同步模式改变了实体屏布局，已取消本次远控");
        }
        public static void Restore() {
            if(!File.Exists(Paths.Snapshot))return;
            TracePrivacy("restore-started");
            var s=Json.Read<DisplaySnapshot>(File.ReadAllText(Paths.Snapshot));
            if(s.Count<1 || s.Count>32 || s.Paths.Length!=s.Count*72 || s.Modes.Length!=s.ModeCount*64)throw new InvalidDataException("显示恢复快照无效");
            int code=SetDisplayConfig(s.Count,s.Paths,s.ModeCount,s.Modes,0x60);
            if(code==0)code=SetDisplayConfig(s.Count,s.Paths,s.ModeCount,s.Modes,0x2a0);
            if(code!=0)Check(SetDisplayConfig(0,null,0,null,0x81),"恢复笔记本实体屏");
            TracePrivacy("restore-finished");
        }
        static byte[] VirtualPath(DisplaySnapshot snapshot){
            for(int i=0;i<snapshot.Count;i++){var p=At(snapshot,i);if(Friendly(p)=="VDD by MTT")return p;}
            throw new InvalidOperationException("当前会话没有活动虚拟屏");
        }
        static void VerifySameCapture(DisplaySnapshot before,string captureDevice){
            var expected=VirtualPath(before);var actual=Query(2);var found=VirtualPath(actual);
            // Windows can replace its synthetic adapter when forming a cross-GPU
            // clone. The capture device name, target and desktop must stay fixed.
            if(Source(found)!=captureDevice || TargetKey(expected)!=TargetKey(found) || !Mode(before,Get(expected,12)).Skip(16).Take(20).SequenceEqual(Mode(actual,Get(found,12)).Skip(16).Take(20)))throw new InvalidOperationException("切换将改变当前串流显示源或尺寸，已取消");
        }
        static void ShowPhysicalVirtualClone(byte[] physical){
            // Cross-adapter clone must retain each path's real adapter/source.
            // Virtual-aware source modes with equal geometry form a clone.
            var current=Query(0x12);var v=VirtualPath(current);var all=Query(0x11);byte[] panel=null;
            for(int i=0;i<all.Count;i++){var p=At(all,i);if(Friendly(p)!="VDD by MTT" && MonitorPath(p)==MonitorPath(physical)){panel=p;break;}}
            if(panel==null || (Get(v,68)&8)==0 || (Get(panel,68)&8)==0)throw new InvalidOperationException("系统未提供保持捕获尺寸的虚拟镜像路径");
            var virtualSource=Mode(current,Get(v,12)>>16);var virtualTiming=Mode(current,Get(v,32)>>16);
            var source=(byte[])virtualSource.Clone();Put(source,4,Get(panel,8));Array.Copy(panel,0,source,8,8);
            var original=Json.Read<DisplaySnapshot>(File.ReadAllText(Paths.Snapshot));var timing=Mode(original,Get(physical,32));Put(timing,4,Get(panel,28));Array.Copy(panel,20,timing,8,8);
            Put(v,12,0xffff);Put(v,32,0x1ffff);
            Put(panel,12,0x2ffff);Put(panel,32,0x3ffff);Put(panel,44,4);Put(panel,48,Get(physical,48));Put(panel,52,Get(physical,52));Put(panel,68,Get(panel,68)|1);
            var paths=v.Concat(panel).ToArray();var modes=virtualSource.Concat(virtualTiming).Concat(source).Concat(timing).ToArray();
            Check(SetDisplayConfig(2,paths,4,modes,0x8460),"验证跨显示适配器亮屏镜像");
            Check(SetDisplayConfig(2,paths,4,modes,0x84a0),"亮屏并保持当前串流桌面");
        }
        public static void SetPhysicalVisibility(bool black){
            var before=Query(2);var virtualPath=VirtualPath(before);string captureDevice=Source(virtualPath);before.PhysicalScalePercent=ScalePercent(virtualPath);
            try{
                if(black){
                    if(before.Count>1){before.PhysicalScalePercent=ScalePercent(virtualPath);Json.Save(Paths.LiveBright,before);}
                    else if(!File.Exists(Paths.LiveBright)){before.PhysicalScalePercent=ScalePercent(virtualPath);Json.Save(Paths.LiveBright,before);}
                    int validation=SetDisplayConfig(1,virtualPath,before.ModeCount,before.Modes,0x60);
                    if(validation==0)Check(SetDisplayConfig(1,virtualPath,before.ModeCount,before.Modes,0xa0),"关闭实体屏并保留捕获源");
                    else{
                        // A cloned physical timing can be invalid after removing
                        // its panel. Resolve VDD timing while keeping the source.
                        var mode=Mode(before,Get(virtualPath,12));Put(virtualPath,12,0);Put(virtualPath,32,0xffffffff);Put(mode,28,0);Put(mode,32,0);
                        Check(SetDisplayConfig(1,virtualPath,1,mode,0x460),"验证独立虚拟屏时序");
                        Check(SetDisplayConfig(1,virtualPath,1,mode,0x4a0),"仅重建虚拟屏时序");
                    }
                }else if(before.Count==1){
                    DisplaySnapshot bright=File.Exists(Paths.LiveBright)?Json.Read<DisplaySnapshot>(File.ReadAllText(Paths.LiveBright)):null;
                    if(bright!=null && bright.Count>1 && SourceKey(VirtualPath(bright))==SourceKey(virtualPath)){
                        Check(SetDisplayConfig(bright.Count,bright.Paths,bright.ModeCount,bright.Modes,0x60),"验证原亮屏布局");
                        Check(SetDisplayConfig(bright.Count,bright.Paths,bright.ModeCount,bright.Modes,0xa0),"恢复实体屏并保留捕获源");
                    }else{
                        if(!File.Exists(Paths.Snapshot))throw new InvalidOperationException("缺少实体屏恢复快照");
                        var original=Json.Read<DisplaySnapshot>(File.ReadAllText(Paths.Snapshot));byte[] physical=null;
                        for(int i=0;i<original.Count;i++){var p=At(original,i);if(Friendly(p)!="VDD by MTT"){if(physical!=null)throw new InvalidOperationException("在线亮屏当前支持一块实体屏");physical=p;}}
                        if(physical==null)throw new InvalidOperationException("未找到原实体屏");
                        var all=Query(1);var candidates=new List<byte[]>();
                        for(int i=0;i<all.Count;i++){var p=At(all,i);if(Friendly(p)!="VDD by MTT" && String.Equals(MonitorPath(p),MonitorPath(physical),StringComparison.OrdinalIgnoreCase))candidates.Add(p);}
                        var panel=candidates.FirstOrDefault(p=>SourceKey(p)==SourceKey(virtualPath))??candidates.FirstOrDefault();
                        if(panel==null)throw new InvalidOperationException("系统未提供可用的实体屏路径");
                        Array.Copy(virtualPath,0,panel,0,16);Put(panel,32,before.ModeCount);Put(panel,40,Get(physical,40));Put(panel,44,4);Put(panel,48,Get(physical,48));Put(panel,52,Get(physical,52));Put(panel,68,1);
                        var timing=Mode(original,Get(physical,32));Put(timing,4,Get(panel,28));Array.Copy(panel,20,timing,8,8);
                        var paths=virtualPath.Concat(panel).ToArray();var modes=before.Modes.Concat(timing).ToArray();
                        int validation=SetDisplayConfig(2,paths,before.ModeCount+1,modes,0x460);
                        if(validation==87)ShowPhysicalVirtualClone(physical);
                        else {Check(validation,"验证当前串流的亮屏镜像");Check(SetDisplayConfig(2,paths,before.ModeCount+1,modes,0x4a0),"亮屏并保持当前串流尺寸");}
                    }
                }
                VerifySameCapture(before,captureDevice);
                var state=Query(2);state.PhysicalScalePercent=before.PhysicalScalePercent??ScalePercent(virtualPath);
                if(!black || !File.Exists(Paths.LiveBright))Json.Save(Paths.LiveBright,state);
            }catch{
                int restored=SetDisplayConfig(before.Count,before.Paths,before.ModeCount,before.Modes,0xa0);
                if(restored!=0)throw new InvalidOperationException("切换失败且回退显示布局失败（Windows "+restored+"），请结束远控恢复实体屏");
                throw;
            }
        }
        public static void MirrorForReconnect(bool preservePhysicalSize=false) {
            var baseline=preservePhysicalSize?Query(2):null;
            try {
            Check(SetDisplayConfig(0,null,0,null,0x82),"恢复本地镜像");
            if(preservePhysicalSize){
                // SDC_TOPOLOGY_CLONE loads Windows' *last clone*, which may be
                // the phone/tablet desktop. Rebuild its source from the restored
                // physical display instead of accepting that cached resolution.
                var physical=new List<byte[]>();
                for(int i=0;i<baseline.Count;i++){var p=At(baseline,i);if(Friendly(p)!="VDD by MTT")physical.Add(p);}
                if(physical.Count!=1)throw new InvalidOperationException("重连镜像当前需要一块实体屏");
                var original=physical[0];var nativeSource=Mode(baseline,Get(original,12));var nativeTarget=Mode(baseline,Get(original,32));
                var current=Query(2);byte[] virtualPath=null,screen=null;
                for(int i=0;i<current.Count;i++){var p=At(current,i);if(Friendly(p)=="VDD by MTT")virtualPath=p;else if(String.Equals(MonitorPath(p),MonitorPath(original),StringComparison.OrdinalIgnoreCase))screen=p;}
                if(virtualPath==null || screen==null || SourceKey(virtualPath)!=SourceKey(screen))throw new InvalidOperationException("无法建立本机尺寸的重连镜像");
                var source=Mode(current,Get(virtualPath,12));Array.Copy(nativeSource,16,source,16,20);
                Put(virtualPath,12,0);Put(virtualPath,32,0xffffffff);Put(virtualPath,44,1);Put(virtualPath,48,60);Put(virtualPath,52,1);
                Put(screen,12,0);Put(screen,32,1);Put(screen,44,Get(original,44));Put(screen,48,Get(original,48));Put(screen,52,Get(original,52));
                Put(nativeTarget,4,Get(screen,28));Array.Copy(screen,20,nativeTarget,8,8);
                var pathsForNative=virtualPath.Concat(screen).ToArray();var modesForNative=source.Concat(nativeTarget).ToArray();
                Check(SetDisplayConfig(2,pathsForNative,2,modesForNative,0x460),"验证原尺寸重连镜像");
                Check(SetDisplayConfig(2,pathsForNative,2,modesForNative,0x6a0),"应用原尺寸重连镜像");
                var actual=Query(2);
                for(int i=0;i<actual.Count;i++){var p=At(actual,i);var mode=Mode(actual,Get(p,12));if(Get(mode,16)!=Get(nativeSource,16) || Get(mode,20)!=Get(nativeSource,20))throw new InvalidOperationException("重连镜像改变了本机尺寸，已取消并恢复实体屏");}
                return;
            }
            var s=Query(2);var ordered=new List<byte[]>();
            for(int i=0;i<s.Count;i++){var p=At(s,i);if(Friendly(p)=="VDD by MTT")ordered.Insert(0,p);else ordered.Add(p);}
            var paths=ordered.SelectMany(x=>x).ToArray();
            int validation=SetDisplayConfig(s.Count,paths,s.ModeCount,s.Modes,0x60);
            if(validation==0)Check(SetDisplayConfig(s.Count,paths,s.ModeCount,s.Modes,0x2a0),"保留锁屏画面捕获");
            else{
                // Refreshing VDD can invalidate Windows' saved timing indexes.
                // Keep the clone paths but let Windows resolve fresh timings.
                for(int i=0;i<s.Count;i++){Put(paths,i*72+12,0xffffffff);Put(paths,i*72+32,0xffffffff);}
                Check(SetDisplayConfig(s.Count,paths,0,null,0x6a0),"重新解析镜像显示模式");
            }
            }catch{if(preservePhysicalSize)Restore();throw;}
        }
        public static void Lock() { if(!Locked() && !LockWorkStation())throw new Win32Exception(); }
        sealed class LockNotification : IDisposable {
            delegate IntPtr Callback(IntPtr window,uint message,IntPtr w,IntPtr l);
            [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct WindowClass{public uint style;public IntPtr callback;public int classExtra,windowExtra;public IntPtr instance,icon,cursor,background;public string menu,name;}
            [StructLayout(LayoutKind.Sequential)]struct Message{public IntPtr window;public uint message;public IntPtr w,l;public uint time;public int x,y;public uint extra;}
            [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern IntPtr GetModuleHandleW(string name);
            [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern ushort RegisterClassW(ref WindowClass value);
            [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool UnregisterClassW(string name,IntPtr instance);
            [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateWindowExW(uint extended,string name,string title,uint style,int x,int y,int width,int height,IntPtr parent,IntPtr menu,IntPtr instance,IntPtr data);
            [DllImport("user32.dll")]static extern bool DestroyWindow(IntPtr window);
            [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr DefWindowProcW(IntPtr window,uint message,IntPtr w,IntPtr l);
            [DllImport("user32.dll")]static extern bool PeekMessageW(out Message message,IntPtr window,uint first,uint last,uint flags);
            [DllImport("user32.dll")]static extern IntPtr DispatchMessageW(ref Message message);
            [DllImport("wtsapi32.dll",SetLastError=true)]static extern bool WTSRegisterSessionNotification(IntPtr window,uint flags);
            [DllImport("wtsapi32.dll")]static extern bool WTSUnRegisterSessionNotification(IntPtr window);
            readonly string name="niguang-lock-notify-"+Guid.NewGuid().ToString("N");readonly uint session=WTSGetActiveConsoleSessionId();readonly Callback callback;
            IntPtr instance,window;ushort atom;bool registered,confirmed;GCHandle root;
            public LockNotification(){callback=OnMessage;root=GCHandle.Alloc(callback);try{instance=GetModuleHandleW(null);var value=new WindowClass{callback=Marshal.GetFunctionPointerForDelegate(callback),instance=instance,name=name};atom=RegisterClassW(ref value);if(atom==0)throw new Win32Exception();window=CreateWindowExW(0x08000080,name,"",0x80000000,0,0,0,0,IntPtr.Zero,IntPtr.Zero,instance,IntPtr.Zero);if(window==IntPtr.Zero)throw new Win32Exception();if(!WTSRegisterSessionNotification(window,0))throw new Win32Exception(Marshal.GetLastWin32Error(),"无法注册 Windows 锁屏通知");registered=true;}catch{Dispose();throw;}}
            IntPtr OnMessage(IntPtr handle,uint message,IntPtr w,IntPtr l){if(message==0x02b1 && unchecked((uint)l.ToInt64())==session){if(w.ToInt32()==7)confirmed=true;else if(w.ToInt32()==8)confirmed=false;}return DefWindowProcW(handle,message,w,l);}
            public void Wait(int milliseconds){var elapsed=Stopwatch.StartNew();while(!confirmed && elapsed.ElapsedMilliseconds<milliseconds){Message message;while(PeekMessageW(out message,IntPtr.Zero,0,0,1))DispatchMessageW(ref message);if(!confirmed)System.Threading.Thread.Sleep(10);}if(!confirmed)throw new TimeoutException("未收到 Windows 锁屏完成通知，未执行显示恢复");}
            public void Dispose(){if(registered){WTSUnRegisterSessionNotification(window);registered=false;}if(window!=IntPtr.Zero){DestroyWindow(window);window=IntPtr.Zero;}if(atom!=0){UnregisterClassW(name,instance);atom=0;}if(root.IsAllocated)root.Free();}
        }
        public static void ProbeLockNotification(){using(var observer=new LockNotification()){}TracePrivacy("lock-notification-registered");}
        public static void LockBeforeDisplayRestore(){
            var elapsed=Stopwatch.StartNew();bool already=Locked();
            if(!already)using(var observer=new LockNotification()){if(Locked())already=true;else{TracePrivacy("lock-requested");Lock();observer.Wait(3000);}}
            long duration=elapsed.ElapsedMilliseconds;TracePrivacy(already?"lock-already-confirmed":"lock-notification-confirmed");Json.Save(Path.Combine(Paths.Root,"lock-confirmation.json"),new{source=already?"already-locked":"notification",elapsedMilliseconds=duration});
        }
        public static void Helper(string verb,string profile) {
            // Attach before creating the short-lived notification window or
            // using display APIs, including when the input desktop is Winlogon.
            IntPtr desktop=OpenInputDesktop(0,false,0x10000000);
            if(desktop==IntPtr.Zero)throw new Win32Exception();
            helperDesktops=new List<IntPtr>{desktop};
            try {
                if(!SetThreadDesktop(desktop))throw new Win32Exception();
                if(verb=="prepare")Prepare(Profile.Get(profile));
                else if(verb=="prepare-private")PreparePrivate(Profile.Get(profile));
                else if(verb=="probe-lock-notification")ProbeLockNotification();
                else if(verb=="lock-first")LockBeforeDisplayRestore();
                else if(verb=="lock-request")Lock();
                else if(verb=="prepare-extended")PrepareExtended(Profile.Get(profile));
                else if(verb=="prepare-wallpaper")PrepareWallpaper(Profile.Get(profile));
                else if(verb=="prepare-sync")PrepareSynchronized();
                else if(verb=="prepare-tablet")PrepareTablet(Profile.Get(profile));
                else if(verb=="prepare-shared-login"){SaveSnapshot();Restore();MirrorForReconnect(true);}
                else if(verb=="suspend"){try{Restore();MirrorForReconnect(true);}finally{Lock();}}
                else if(verb=="suspend-unlocked"){Restore();MirrorForReconnect(true);TraceCaptureGeometry("reconnect-wait");}
                else if(verb=="restore"){try{Restore();}finally{Lock();}}
                else if(verb=="restore-only")Restore();
                else if(verb=="privacy-on")SetPhysicalVisibility(true);
                else if(verb=="privacy-off")SetPhysicalVisibility(false);
                else throw new ArgumentException("未知显示辅助操作");
            } finally {var opened=helperDesktops;helperDesktops=null;foreach(var handle in opened)CloseDesktop(handle);}
        }
    }
    public static class ConsoleHelper {
        [StructLayout(LayoutKind.Sequential)] struct Luid {public uint low;public int high;}
        [StructLayout(LayoutKind.Sequential)] struct Privilege {public uint count;public Luid luid;public uint attributes;}
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)] struct Startup {
            public int cb;public string reserved,desktop,title;public uint x,y,xSize,ySize,xChars,yChars,fill,flags;public short show,cbReserved;public IntPtr reserved2,input,output,error;
        }
        [StructLayout(LayoutKind.Sequential)] struct Info {public IntPtr process,thread;public uint pid,tid;}
        [DllImport("kernel32.dll",SetLastError=true)] static extern IntPtr OpenProcess(uint access,bool inherit,int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("advapi32.dll",SetLastError=true)] static extern bool OpenProcessToken(IntPtr process,uint access,out IntPtr token);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool LookupPrivilegeValueW(string system,string name,out Luid luid);
        [DllImport("advapi32.dll",SetLastError=true)] static extern bool AdjustTokenPrivileges(IntPtr token,bool disable,ref Privilege state,uint length,IntPtr previous,IntPtr returned);
        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentProcess();
        [DllImport("advapi32.dll",SetLastError=true)] static extern bool DuplicateTokenEx(IntPtr token,uint access,IntPtr attributes,int level,int type,out IntPtr primary);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)] static extern bool CreateProcessAsUserW(IntPtr token,string app,StringBuilder cmd,IntPtr pa,IntPtr ta,bool inherit,uint flags,IntPtr env,string cwd,ref Startup startup,out Info info);
        [DllImport("kernel32.dll")] static extern uint WaitForSingleObject(IntPtr handle,uint ms);
        [DllImport("kernel32.dll")] static extern bool GetExitCodeProcess(IntPtr handle,out uint code);
        [DllImport("kernel32.dll")] static extern bool TerminateProcess(IntPtr handle,uint exitCode);
        [DllImport("wtsapi32.dll",SetLastError=true)] static extern bool WTSQueryUserToken(uint session,out IntPtr token);
        [DllImport("userenv.dll",SetLastError=true)] static extern bool CreateEnvironmentBlock(out IntPtr environment,IntPtr token,bool inherit);
        [DllImport("userenv.dll")] static extern bool DestroyEnvironmentBlock(IntPtr environment);
        static void EnablePrivilege(string name){
            IntPtr token;if(!OpenProcessToken(GetCurrentProcess(),0x28,out token))throw new Win32Exception();
            try{Luid id;if(!LookupPrivilegeValueW(null,name,out id))throw new Win32Exception();var state=new Privilege{count=1,luid=id,attributes=2};
                if(!AdjustTokenPrivileges(token,false,ref state,0,IntPtr.Zero,IntPtr.Zero) || Marshal.GetLastWin32Error()!=0)throw new Win32Exception(Marshal.GetLastWin32Error(),"启用服务权限: "+name);
            }finally{CloseHandle(token);}
        }
        public static void ScaleForUser(int percent,bool virtualOnly=false,bool physicalOnly=false,bool mobile=false){
            if(!new[]{100,125,150,175,200,225,250,300,350,400,450,500}.Contains(percent))throw new ArgumentException("缩放参数无效");
            EnablePrivilege("SeTcbPrivilege");IntPtr token;
            if(!WTSQueryUserToken(WindowsDesktop.WTSGetActiveConsoleSessionId(),out token))throw new Win32Exception();
            try{
                string exe=Process.GetCurrentProcess().MainModule.FileName;var startup=new Startup{desktop="winsta0\\default"};startup.cb=Marshal.SizeOf(startup);Info info;
                if(!CreateProcessAsUserW(token,exe,new StringBuilder("\""+exe+"\" scale "+percent+(virtualOnly?" virtual-only":physicalOnly?" physical-only":"")+(mobile?" mobile":"")),IntPtr.Zero,IntPtr.Zero,false,0x08000000,IntPtr.Zero,Path.GetDirectoryName(exe),ref startup,out info))throw new Win32Exception();
                try{if(WaitForSingleObject(info.process,10000)!=0){TerminateProcess(info.process,124);throw new TimeoutException("用户缩放辅助进程超时");}uint code;GetExitCodeProcess(info.process,out code);if(code!=0)throw new InvalidOperationException("用户缩放辅助进程失败（"+percent+"%，退出码 "+code+"）");}
                finally{CloseHandle(info.thread);CloseHandle(info.process);}
            }finally{CloseHandle(token);}
        }
        public static void IconsForUser(string action,string profile=null,string ownerSid=null){bool paged=action=="icons-paged-check"||action=="icons-paged-resume"||action=="icons-paged-save"||action=="icons-auto-save"||action=="icons-auto-resume";if(!paged && action!="icons-save" && action!="icons-restore" && action!="icons-preflight" && action!="icons-check")throw new ArgumentException("未知桌面图标操作");if(profile!=null){Profile.Get(profile);if(action=="icons-restore"||paged)throw new ArgumentException("此图标操作不接受显示参数");action+=" "+profile;}RunForUser(action,ownerSid);}
        public static bool AudioForUser(string action,string ownerSid){if(!AudioRoute.IsUserAction(action))throw new ArgumentException("未知音频操作");return RunForUser(action,ownerSid);}
        public static void ResumeIconsForUser(int originalScale,string ownerSid){uint dpi=(uint)(originalScale*96/100);DesktopIcons.TargetScale.Validate(dpi);if(!RunForUser("icons-auto-resume "+dpi,ownerSid))throw new InvalidOperationException("未能校验原图标备份，未开始新会话");}
        public static bool ConfirmIconsForUser(string ownerSid){return RunForUser("icons-confirm",ownerSid);}
        public static void DisplayOptionsForUser(string id,string ownerSid){Guid parsed;if(!Guid.TryParseExact(id,"N",out parsed))throw new ArgumentException("显示能力标识无效");RunForUser("display-options-helper "+id,ownerSid);}
        public static void DesktopForUser(string ownerSid){RunForUser("desktop-show",ownerSid);}
        public static void MixerForUser(string id,string ownerSid){Guid parsed;if(!Guid.TryParseExact(id,"N",out parsed))throw new ArgumentException("音量助手标识无效");RunForUser("mixer-helper "+id,ownerSid);}
        static bool RunForUser(string action,string ownerSid){
            EnablePrivilege("SeTcbPrivilege");IntPtr token;
            if(!WTSQueryUserToken(WindowsDesktop.WTSGetActiveConsoleSessionId(),out token)){if(action.StartsWith("audio-restore",StringComparison.Ordinal) || action.StartsWith("audio-suspend",StringComparison.Ordinal))return false;throw new Win32Exception();}
            IntPtr environment=IntPtr.Zero;
            try{if(ownerSid!=null){using(var identity=new System.Security.Principal.WindowsIdentity(token)){if(identity.User.Value!=ownerSid){if(action.StartsWith("audio-restore",StringComparison.Ordinal) || action.StartsWith("audio-suspend",StringComparison.Ordinal))return false;throw new InvalidOperationException("当前登录用户与音频会话用户不一致，已保留恢复快照");}}}string exe=Process.GetCurrentProcess().MainModule.FileName;var startup=new Startup{desktop="winsta0\\default"};startup.cb=Marshal.SizeOf(startup);Info info;
                // A user token does not replace the service's environment block.
                // Inheriting SYSTEM's USERPROFILE can make LocalAppData empty and
                // turn the icon snapshot into a relative path under Program Files.
                if(!CreateEnvironmentBlock(out environment,token,false))throw new Win32Exception();
                if(!CreateProcessAsUserW(token,exe,new StringBuilder("\""+exe+"\" "+action),IntPtr.Zero,IntPtr.Zero,false,0x08000400,environment,Path.GetDirectoryName(exe),ref startup,out info))throw new Win32Exception();
                try{if(WaitForSingleObject(info.process,10000)!=0){TerminateProcess(info.process,124);throw new TimeoutException("用户辅助进程超时："+action);}uint code;GetExitCodeProcess(info.process,out code);if(code==3&&action=="icons-confirm")return false;if(code==2 && (action.StartsWith("audio-restore",StringComparison.Ordinal) || action.StartsWith("audio-suspend",StringComparison.Ordinal)))return false;if(code==21 && action.StartsWith("icons-check ",StringComparison.Ordinal))throw new InvalidOperationException("按目标缩放预估，当前远控尺寸仍放不下全部桌面图标，已在切屏前取消壁纸启动。可在待命时选择“关闭实体屏”方案，或使用更大的远控桌面。");if(code!=0)throw new InvalidOperationException("用户辅助进程失败："+action+"，退出码 "+code);return true;}finally{CloseHandle(info.thread);CloseHandle(info.process);}
            }finally{if(environment!=IntPtr.Zero)DestroyEnvironmentBlock(environment);CloseHandle(token);}
        }
        public static void Run(string verb,string profile) {
            if(verb!="prepare" && verb!="prepare-private" && verb!="probe-lock-notification" && verb!="lock-first" && verb!="lock-request" && verb!="prepare-wallpaper" && verb!="prepare-extended" && verb!="prepare-sync" && verb!="prepare-tablet" && verb!="prepare-shared-login" && verb!="suspend" && verb!="suspend-unlocked" && verb!="restore" && verb!="restore-only" && verb!="privacy-on" && verb!="privacy-off")throw new ArgumentException("辅助操作不在允许列表");
            Profile.Get(profile);uint session=WindowsDesktop.WTSGetActiveConsoleSessionId();
            string errorFile=Path.Combine(Paths.Root,"display-helper-error.txt");if(File.Exists(errorFile))File.Delete(errorFile);
            foreach(string privilege in new[]{"SeDebugPrivilege","SeAssignPrimaryTokenPrivilege","SeIncreaseQuotaPrivilege"})EnablePrivilege(privilege);
            if(session==0xffffffff)throw new InvalidOperationException("当前没有可用的控制台会话");
            int loginId=0;var logins=Process.GetProcessesByName("winlogon");
            try{foreach(var login in logins)if(login.SessionId==session){loginId=login.Id;break;}}
            finally{foreach(var login in logins)login.Dispose();}
            if(loginId==0)throw new InvalidOperationException("找不到当前控制台登录会话");
            IntPtr process=OpenProcess(0x1000,false,loginId),token=IntPtr.Zero,primary=IntPtr.Zero;
            try {
                if(process==IntPtr.Zero || !OpenProcessToken(process,0xb,out token) || !DuplicateTokenEx(token,0x2000000,IntPtr.Zero,2,1,out primary))throw new Win32Exception();
                string exe=Process.GetCurrentProcess().MainModule.FileName;
                var startup=new Startup();startup.cb=Marshal.SizeOf(startup);startup.desktop=WindowsDesktop.Locked()?"winsta0\\winlogon":"winsta0\\default";Info info;
                if(!CreateProcessAsUserW(primary,exe,new StringBuilder("\""+exe+"\" helper "+verb+" "+profile),IntPtr.Zero,IntPtr.Zero,false,0x08000000,IntPtr.Zero,Path.GetDirectoryName(exe),ref startup,out info))throw new Win32Exception();
                try {if(WaitForSingleObject(info.process,30000)!=0){TerminateProcess(info.process,124);WaitForSingleObject(info.process,5000);throw new TimeoutException("显示辅助进程超时并已停止；已保留恢复快照");}uint code;GetExitCodeProcess(info.process,out code);if(code!=0)throw new InvalidOperationException("显示辅助进程失败，退出码 "+code+(File.Exists(errorFile)?"："+File.ReadAllText(errorFile):""));}
                finally {CloseHandle(info.thread);CloseHandle(info.process);}
            } finally {if(primary!=IntPtr.Zero)CloseHandle(primary);if(token!=IntPtr.Zero)CloseHandle(token);if(process!=IntPtr.Zero)CloseHandle(process);}
        }
    }
}

