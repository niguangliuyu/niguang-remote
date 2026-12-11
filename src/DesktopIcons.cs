using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Runtime.InteropServices;
namespace Niguang {
    // Use the supported Shell folder-view API, not cross-process ListView messages.
    public static class DesktopIcons {
        public sealed class CapacityException : InvalidOperationException {public CapacityException():base("远控工作区无法容纳全部桌面图标，未移动图标") {}}
        public sealed class DpiNotReadyException : InvalidOperationException {public DpiNotReadyException():base("目标桌面缩放或图标网格未符合预期") {}}
        [ComImport,Guid("6D5140C1-7436-11CE-8034-00AA006009FA"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface Services{[PreserveSig]int QueryService(ref Guid service,ref Guid iid,out IntPtr result);}
        [ComImport,Guid("00000114-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface OleWindow{[PreserveSig]int GetWindow(out IntPtr window);[PreserveSig]int ContextSensitiveHelp(bool enter);}
        [ComImport,Guid("CDE725B0-CCC9-4519-917E-325D72FAB4CE"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface FolderView {
            [PreserveSig]int GetCurrentViewMode(out uint mode);[PreserveSig]int SetCurrentViewMode(uint mode);[PreserveSig]int GetFolder(ref Guid iid,out IntPtr folder);
            [PreserveSig]int Item(int index,out IntPtr pidl);[PreserveSig]int ItemCount(uint flags,out int count);[PreserveSig]int Items(uint flags,ref Guid iid,out IntPtr items);
            [PreserveSig]int GetSelectionMarkedItem(out int index);[PreserveSig]int GetFocusedItem(out int index);[PreserveSig]int GetItemPosition(IntPtr pidl,out Point point);
            [PreserveSig]int GetSpacing(out Point point);[PreserveSig]int GetDefaultSpacing(out Point point);[PreserveSig]int GetAutoArrange();[PreserveSig]int SelectItem(int index,uint flags);
            [PreserveSig]int SelectAndPositionItems(uint count,[In,MarshalAs(UnmanagedType.LPArray,SizeParamIndex=0)]IntPtr[] items,[In,MarshalAs(UnmanagedType.LPArray,SizeParamIndex=0)]Point[] positions,uint flags);
        }
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]delegate int ActiveView(IntPtr self,out IntPtr view);
        [DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr window,ref Point point);
        [DllImport("shell32.dll")]static extern uint ILGetSize(IntPtr pidl);
        [DllImport("shell32.dll")]static extern int SHGetNameFromIDList(IntPtr pidl,uint kind,out IntPtr name);
        sealed class View : IDisposable {
            public FolderView Folder;public Point Origin;public IntPtr Handle;object windows,dispatch;IntPtr browser,shell;
            public View(){try{
                windows=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("9BA05972-F6A8-11CF-A442-00A0C90A8F39")));object[] args={0,null,8,0,1};var modifier=new ParameterModifier(5);modifier[0]=modifier[1]=modifier[3]=true;
                dispatch=windows.GetType().InvokeMember("FindWindowSW",BindingFlags.InvokeMethod,null,windows,args,new[]{modifier},null,null);if(dispatch==null)throw new InvalidOperationException("找不到 Windows 桌面视图");
                Guid service=new Guid("4C96BE40-915C-11CF-99D3-00AA004AE837"),browserIid=new Guid("000214E2-0000-0000-C000-000000000046");Marshal.ThrowExceptionForHR(((Services)dispatch).QueryService(ref service,ref browserIid,out browser));
                var active=(ActiveView)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(browser),15*IntPtr.Size),typeof(ActiveView));Marshal.ThrowExceptionForHR(active(browser,out shell));Folder=(FolderView)Marshal.GetObjectForIUnknown(shell);IntPtr handle;var getWindow=(ActiveView)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(shell),3*IntPtr.Size),typeof(ActiveView));Marshal.ThrowExceptionForHR(getWindow(shell,out handle));Handle=handle;Origin=Point.Empty;if(!ClientToScreen(handle,ref Origin))throw new InvalidOperationException("读取桌面坐标失败");
            }catch{Dispose();throw;}}
            public void Dispose(){if(Folder!=null){Marshal.ReleaseComObject(Folder);Folder=null;}if(shell!=IntPtr.Zero){Marshal.Release(shell);shell=IntPtr.Zero;}if(browser!=IntPtr.Zero){Marshal.Release(browser);browser=IntPtr.Zero;}if(dispatch!=null){Marshal.ReleaseComObject(dispatch);dispatch=null;}if(windows!=null){Marshal.ReleaseComObject(windows);windows=null;}}
        }
        public sealed class Icon{public string Pidl{get;set;}public string Identity{get;set;}public int X{get;set;}public int Y{get;set;}}
        public sealed class Snapshot{public int Schema{get;set;}public int OriginX{get;set;}public int OriginY{get;set;}public uint DesktopDpi{get;set;}public List<Icon> Items{get;set;}public Snapshot(){Items=new List<Icon>();}}
        public sealed class Placement{public Icon Item;public Point Position;}
        public interface IWorkspace{Snapshot Capture();Point Spacing{get;}Point Origin{get;}bool AutoArrange{get;}void Apply(IList<Placement> items);}
        public interface IWorkspaceDpi{uint Dpi{get;}}
        public interface IWorkspaceViewDpi{uint ViewDpi{get;}}
        public sealed class Geometry {
            public uint Dpi,ViewDpi;public Point Spacing,Origin;
            public bool Same(Geometry other){return other!=null&&Dpi==other.Dpi&&ViewDpi==other.ViewDpi&&Spacing==other.Spacing&&Origin==other.Origin;}
        }
        public sealed class CapacityEstimate {
            public int Count;public uint SourceDpi,TargetDpi,ViewDpi;public Point MeasuredSpacing,EstimatedSpacing;public Rectangle Work;
            public long Columns,Rows;public long Capacity{get{return Columns*Rows;}}
        }
        // Prediction is only a pre-switch gate. Actual placement always reads
        // the target Shell view again; these estimated spacings are never applied.
        public static class TargetScale {
            public static void Validate(uint dpi){if(dpi<96||dpi>960)throw new ArgumentOutOfRangeException("dpi");}
            public static Point EstimateSpacing(Point measured,uint sourceDpi,uint targetDpi){
                Validate(sourceDpi);Validate(targetDpi);if(measured.X<30||measured.Y<30)throw new InvalidOperationException("无法确认桌面图标间距，未移动图标");
                return new Point(checked((int)(((long)measured.X*targetDpi+sourceDpi-1)/sourceDpi)),checked((int)(((long)measured.Y*targetDpi+sourceDpi-1)/sourceDpi)));
            }
            public static bool WaitForStable(Func<Geometry> read,uint targetDpi,Func<long> elapsed,Action<int> pause,int timeout=2500){
                Validate(targetDpi);if(timeout<250)throw new ArgumentOutOfRangeException("timeout");long start=elapsed(),stableSince=0;Geometry prior=null;
                while(true){long now=elapsed();if(now-start>timeout)return false;var sample=read();bool valid=sample!=null&&sample.Dpi==targetDpi&&sample.Spacing.X>=30&&sample.Spacing.Y>=30;
                    if(!valid)prior=null;
                    else if(prior!=null&&sample.Same(prior)){if(now-stableSince>=250&&elapsed()-start<=timeout)return true;}
                    else{prior=new Geometry{Dpi=sample.Dpi,ViewDpi=sample.ViewDpi,Spacing=sample.Spacing,Origin=sample.Origin};stableSince=now;}
                    long remaining=timeout-(elapsed()-start);if(remaining<=0)return false;pause((int)Math.Min(50,remaining));
                }
            }
        }
        public interface IPlacementDiagnostics{void RecordFailure(Snapshot before,IList<Placement> target,Snapshot observed,Point spacing,string phase,Exception failure);}
        public interface ISnapshotStore{bool Exists{get;}Snapshot Load();void SaveNew(Snapshot snapshot);void Complete();}
        static string Identity(IntPtr pidl){IntPtr name;Marshal.ThrowExceptionForHR(SHGetNameFromIDList(pidl,0x80028000,out name));try{string value=Marshal.PtrToStringUni(name);if(String.IsNullOrWhiteSpace(value))throw new InvalidDataException("桌面项目缺少稳定标识");return value;}finally{Marshal.FreeCoTaskMem(name);}}
        // A local, read-only catalog. Paths/PIDLs never enter status or relay payloads.
        public sealed class CatalogItem {public string Identity,Name;internal byte[] Pidl;}
        public static IntPtr DesktopSurface(){using(var view=new View())return view.Handle;}
        public static List<CatalogItem> ReadCatalog(){using(var view=new View()){
            var items=new List<CatalogItem>();var keys=new HashSet<string>(StringComparer.OrdinalIgnoreCase);int count;Marshal.ThrowExceptionForHR(view.Folder.ItemCount(2,out count));
            for(int i=0;i<count;i++){IntPtr pidl;Marshal.ThrowExceptionForHR(view.Folder.Item(i,out pidl));try{string identity=Identity(pidl);if(!keys.Add(identity))throw new InvalidDataException("桌面项目标识重复");IntPtr text;Marshal.ThrowExceptionForHR(SHGetNameFromIDList(pidl,0,out text));string name;try{name=Marshal.PtrToStringUni(text);}finally{Marshal.FreeCoTaskMem(text);}uint length=ILGetSize(pidl);if(length<2||length>65536)throw new InvalidDataException("桌面项目标识无效");var bytes=new byte[length];Marshal.Copy(pidl,bytes,0,bytes.Length);items.Add(new CatalogItem{Identity=identity,Name=name??identity,Pidl=bytes});}finally{Marshal.FreeCoTaskMem(pidl);}}
            return items;
        }}
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct ShellInfo {public IntPtr icon;public int index;public uint attributes;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string display;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string type;}
        [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SHGetFileInfoW(IntPtr pidl,uint attributes,ref ShellInfo info,uint size,uint flags);
        [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
        [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IconImageFactory{[PreserveSig]int GetImage(Size size,uint flags,out IntPtr bitmap);}
        [DllImport("shell32.dll")]static extern int SHCreateItemFromIDList(IntPtr pidl,ref Guid iid,[MarshalAs(UnmanagedType.Interface)]out IconImageFactory factory);
        [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr value);
        [DllImport("gdi32.dll")]static extern IntPtr CreateCompatibleDC(IntPtr dc);[DllImport("gdi32.dll")]static extern bool DeleteDC(IntPtr dc);[DllImport("gdi32.dll")]static extern int GetDIBits(IntPtr dc,IntPtr bitmap,uint first,uint count,byte[] bits,ref IconDibInfo info,uint use);
        [StructLayout(LayoutKind.Sequential)]struct IconDibInfo{public int size,width,height;public ushort planes,bits;public int compression,imageSize,xPels,yPels,colors,important;public uint color;}
        [DllImport("gdi32.dll")]static extern int GetObjectW(IntPtr value,int bytes,ref NativeBitmap bitmap);
        [StructLayout(LayoutKind.Sequential)]struct NativeBitmap{public int type,width,height,stride;public ushort planes,bitsPerPixel;public IntPtr bits;}
        static Bitmap LargeCatalogImage(IntPtr pidl){IconImageFactory factory=null;IntPtr handle=IntPtr.Zero;try{var iid=typeof(IconImageFactory).GUID;if(SHCreateItemFromIDList(pidl,ref iid,out factory)!=0||factory==null)return null;if(factory.GetImage(new Size(64,64),5,out handle)!=0||handle==IntPtr.Zero)return null;
                var data=new NativeBitmap();if(GetObjectW(handle,Marshal.SizeOf(typeof(NativeBitmap)),ref data)==0||data.bitsPerPixel!=32||data.width<=0||data.height<=0||data.width>512||data.height>512||data.stride<data.width*4)return null;
                int stride=data.width*4;var bytes=new byte[stride*data.height];var info=new IconDibInfo{size=40,width=data.width,height=-data.height,planes=1,bits=32,imageSize=bytes.Length};IntPtr dc=CreateCompatibleDC(IntPtr.Zero);if(dc==IntPtr.Zero)return null;try{if(GetDIBits(dc,handle,0,(uint)data.height,bytes,ref info,0)!=data.height)return null;}finally{DeleteDC(dc);}
                bool alpha=false;for(int i=3;i<bytes.Length;i+=4)alpha|=bytes[i]!=0;if(!alpha)return null;
                var result=new Bitmap(data.width,data.height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);var locked=result.LockBits(new Rectangle(Point.Empty,result.Size),System.Drawing.Imaging.ImageLockMode.WriteOnly,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);try{for(int y=0;y<data.height;y++)Marshal.Copy(bytes,y*stride,new IntPtr(locked.Scan0.ToInt64()+(long)y*locked.Stride),stride);}finally{result.UnlockBits(locked);}return result;
            }finally{if(handle!=IntPtr.Zero)DeleteObject(handle);if(factory!=null)Marshal.ReleaseComObject(factory);}}
        public static Bitmap CatalogImage(CatalogItem item){if(item==null||item.Pidl==null)return null;IntPtr pidl=Marshal.AllocCoTaskMem(item.Pidl.Length);var info=new ShellInfo();try{Marshal.Copy(item.Pidl,0,pidl,item.Pidl.Length);try{var large=LargeCatalogImage(pidl);if(large!=null)return large;}catch(System.Runtime.InteropServices.COMException){}if(SHGetFileInfoW(pidl,0,ref info,(uint)Marshal.SizeOf(typeof(ShellInfo)),0x108)==IntPtr.Zero||info.icon==IntPtr.Zero)return null;using(var icon=System.Drawing.Icon.FromHandle(info.icon))return icon.ToBitmap();}finally{if(info.icon!=IntPtr.Zero)DestroyIcon(info.icon);Marshal.FreeCoTaskMem(pidl);}}
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct ShellExecuteInfo {public int size;public uint mask;public IntPtr owner;public string verb,file,parameters,directory;public int show;public IntPtr instance,idList;public string shellClass;public IntPtr classKey;public uint hotKey;public IntPtr icon,process;}
        [DllImport("shell32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool ShellExecuteExW(ref ShellExecuteInfo value);
        public static void OpenCatalogItem(string identity,IntPtr owner){
            // Resolve against a fresh desktop enumeration. Never accept a raw command,
            // path, executable arguments or cached PIDL supplied by a client.
            var entry=ReadCatalog().SingleOrDefault(i=>String.Equals(i.Identity,identity,StringComparison.OrdinalIgnoreCase));if(entry==null)throw new FileNotFoundException("桌面项目已改变，请刷新后重试");
            IntPtr pidl=Marshal.AllocCoTaskMem(entry.Pidl.Length);try{Marshal.Copy(entry.Pidl,0,pidl,entry.Pidl.Length);var value=new ShellExecuteInfo{size=Marshal.SizeOf(typeof(ShellExecuteInfo)),mask=0x104,owner=owner,idList=pidl,show=1};if(!ShellExecuteExW(ref value))throw new System.ComponentModel.Win32Exception();}finally{Marshal.FreeCoTaskMem(pidl);}
        }
        public static void PreflightPaged(bool requireNoSnapshot){Locked(()=>{if(requireNoSnapshot&&Pending)throw new InvalidOperationException("已有未确认的图标备份，未开始新会话或修改桌面");using(var view=new NativeWorkspace())Transaction.CheckPaged(view);ReadCatalog();return 0;});}
        public static void SavePaged(){Locked(()=>{using(var view=new NativeWorkspace())Transaction.SavePaged(view,new SnapshotFile(FilePath,LegacyIdentity));return 0;});}
        static string LegacyIdentity(string encoded){var bytes=Convert.FromBase64String(encoded);if(bytes.Length<2||bytes.Length>65536)throw new InvalidDataException("图标备份标识无效");IntPtr pidl=Marshal.AllocCoTaskMem(bytes.Length);try{Marshal.Copy(bytes,0,pidl,bytes.Length);return Identity(pidl);}finally{Marshal.FreeCoTaskMem(pidl);}}
        static string FilePath{get{string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);if(String.IsNullOrEmpty(local) || !Path.IsPathRooted(local))throw new InvalidOperationException("无法读取当前用户数据目录，请检查图标助手的用户环境");return Path.Combine(local,"niguang","desktop-icons.json");}}
        static Snapshot Read(View view){var snapshot=new Snapshot{Schema=2,OriginX=view.Origin.X,OriginY=view.Origin.Y,DesktopDpi=ReadDesktopDpi()};int count;Marshal.ThrowExceptionForHR(view.Folder.ItemCount(2,out count));for(int i=0;i<count;i++){IntPtr pidl;Marshal.ThrowExceptionForHR(view.Folder.Item(i,out pidl));try{Point p;Marshal.ThrowExceptionForHR(view.Folder.GetItemPosition(pidl,out p));uint length=ILGetSize(pidl);if(length<2||length>65536)throw new InvalidDataException("桌面图标标识无效");var bytes=new byte[length];Marshal.Copy(pidl,bytes,0,bytes.Length);snapshot.Items.Add(new Icon{Pidl=Convert.ToBase64String(bytes),Identity=Identity(pidl),X=p.X,Y=p.Y});}finally{Marshal.FreeCoTaskMem(pidl);}}return snapshot;}
        static string EvidenceKey(string identity){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(identity??""))).Replace("-","").ToLowerInvariant();}
        static object EvidenceSnapshot(Snapshot value){return value==null?null:new{value.OriginX,value.OriginY,Icons=value.Items.Select(i=>new{Key=EvidenceKey(i.Identity),i.X,i.Y}).ToArray()};}
        public static object PlacementEvidence(Snapshot before,IList<Placement> target,Snapshot observed,Point spacing,Point currentOrigin,uint dpi,string phase,string failure){return new{Schema=1,CapturedUtc=DateTime.UtcNow.ToString("o"),Phase=phase,FailureType=failure,SpacingX=spacing.X,SpacingY=spacing.Y,CurrentOriginX=currentOrigin.X,CurrentOriginY=currentOrigin.Y,DesktopDpi=dpi,Before=EvidenceSnapshot(before),Expected=target.Select(p=>new{Key=EvidenceKey(p.Item.Identity),X=p.Position.X,Y=p.Position.Y}).ToArray(),Observed=EvidenceSnapshot(observed)};}
        [DllImport("user32.dll")]static extern uint GetDpiForWindow(IntPtr window);
        static uint ReadDpi(IntPtr window){try{return GetDpiForWindow(window);}catch(EntryPointNotFoundException){return 0;}}
        static uint ReadDesktopDpi(){try{return WindowsDesktop.PrimaryDesktopDpi();}catch(System.ComponentModel.Win32Exception){return 0;}catch(InvalidOperationException){return 0;}catch(EntryPointNotFoundException){return 0;}}
        sealed class NativeWorkspace : IWorkspace,IWorkspaceDpi,IWorkspaceViewDpi,IDisposable,IPlacementDiagnostics {
            readonly View view=new View();
            public Snapshot Capture(){return Read(view);}public Point Origin{get{return view.Origin;}}
            public Point Spacing{get{Point p;Marshal.ThrowExceptionForHR(view.Folder.GetSpacing(out p));return p;}}
            public uint Dpi{get{return ReadDesktopDpi();}}
            public uint ViewDpi{get{return ReadDpi(view.Handle);}}
            public bool AutoArrange{get{int code=view.Folder.GetAutoArrange();Marshal.ThrowExceptionForHR(code);return code==0;}}
            public void Apply(IList<Placement> items){var allocated=new List<IntPtr>();try{foreach(var item in items){var bytes=Convert.FromBase64String(item.Item.Pidl);if(bytes.Length<2||bytes.Length>65536)throw new InvalidDataException("当前图标标识无效");IntPtr pidl=Marshal.AllocCoTaskMem(bytes.Length);allocated.Add(pidl);Marshal.Copy(bytes,0,pidl,bytes.Length);}if(items.Count>0)Marshal.ThrowExceptionForHR(view.Folder.SelectAndPositionItems((uint)items.Count,allocated.ToArray(),items.Select(i=>i.Position).ToArray(),0x80));}finally{foreach(var p in allocated)Marshal.FreeCoTaskMem(p);}}
            public void RecordFailure(Snapshot before,IList<Placement> target,Snapshot observed,Point spacing,string phase,Exception failure){
                // Local evidence only: no PIDLs, file names or Shell identities.
                // Diagnostic failures must never obstruct rollback.
                var origin=view.Origin;ClientToScreen(view.Handle,ref origin);uint dpi=0;try{dpi=ReadDesktopDpi();}catch(EntryPointNotFoundException){}
                string folder=Path.GetDirectoryName(FilePath);Directory.CreateDirectory(folder);string path=Path.Combine(folder,"placement-failure-"+phase+".private.json");
                File.WriteAllText(path,Json.Write(PlacementEvidence(before,target,observed,spacing,origin,dpi,phase,failure.GetType().FullName)),new UTF8Encoding(false));
            }
            public void Dispose(){view.Dispose();}
        }
        public sealed class SnapshotFile : ISnapshotStore {
            readonly string path;readonly Func<string,string> legacy;
            public SnapshotFile(string path,Func<string,string> legacy=null){this.path=path;this.legacy=legacy;}
            public bool Exists{get{return File.Exists(path);}}
            public Snapshot Load(){var value=Json.Read<Snapshot>(File.ReadAllText(path));if(value==null||value.Items==null||value.Schema>2)throw new InvalidDataException("图标恢复记录无效，已保留原文件");foreach(var item in value.Items)if(String.IsNullOrEmpty(item.Identity)){if(legacy==null)throw new InvalidDataException("旧图标备份需要稳定标识转换");item.Identity=legacy(item.Pidl);}return value;}
            public void SaveNew(Snapshot snapshot){Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));string temporary=path+".writing-"+Guid.NewGuid().ToString("N");try{byte[] bytes=new UTF8Encoding(false).GetBytes(Json.Write(snapshot));using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None)){stream.Write(bytes,0,bytes.Length);stream.Flush(true);}if(Json.Read<Snapshot>(File.ReadAllText(temporary)).Items.Count!=snapshot.Items.Count)throw new IOException("图标备份回读失败");File.Move(temporary,path);}finally{if(File.Exists(temporary))File.Delete(temporary);}}
            public void Complete(){// Keep the verified recovery material; never delete on an unchecked exit.
                File.Move(path,path+".verified-"+Guid.NewGuid().ToString("N"));
            }
        }
        public static class Transaction {
            static Dictionary<string,Icon> Index(Snapshot state){if(state==null||state.Items==null)throw new InvalidDataException("图标记录为空");var result=new Dictionary<string,Icon>(StringComparer.OrdinalIgnoreCase);foreach(var i in state.Items){if(i==null||String.IsNullOrWhiteSpace(i.Identity)||String.IsNullOrEmpty(i.Pidl)||result.ContainsKey(i.Identity))throw new InvalidDataException("桌面图标身份缺失或重复，未移动图标");result.Add(i.Identity,i);}return result;}
            static Point Grid(IWorkspace view){var value=view.Spacing;if(value.X<30||value.Y<30)throw new InvalidOperationException("无法确认桌面图标间距，未移动图标");return value;}
            static Snapshot PagedSnapshot(IWorkspace view){if(view.AutoArrange)throw new InvalidOperationException("当前桌面启用了自动排列，请关闭后重试以便恢复原排列");var aware=view as IWorkspaceDpi;if(aware==null||aware.Dpi<96)throw new DpiNotReadyException();uint dpi=aware.Dpi;var state=view.Capture();Index(state);Grid(view);if(state.DesktopDpi!=dpi||aware.Dpi!=dpi)throw new DpiNotReadyException();return state;}
            public static void CheckPaged(IWorkspace view){PagedSnapshot(view);}
            public static void CheckResume(IWorkspace view,ISnapshotStore store,uint originalDpi=0){if(!store.Exists)throw new InvalidOperationException("缺少原图标备份，未开始新会话");var saved=store.Load();var original=Index(saved);if(saved.Schema!=2||saved.DesktopDpi<96||(originalDpi!=0&&saved.DesktopDpi!=originalDpi))throw new InvalidDataException("原图标备份缩放信息不符，未开始新会话");var current=Index(PagedSnapshot(view));if(saved.OriginX!=view.Origin.X||saved.OriginY!=view.Origin.Y||original.Keys.Any(key=>!current.ContainsKey(key)))throw new InvalidOperationException("原图标身份或桌面原点已改变，备份已保留");}
            public static void SavePaged(IWorkspace view,ISnapshotStore store){if(store.Exists)throw new InvalidOperationException("上次图标恢复尚未确认，原备份已保留；请先完成恢复");store.SaveNew(PagedSnapshot(view));}
            static void RequireWork(Rectangle work){if(work.Width<=12||work.Height<=12)throw new CapacityException();}
            static void RequireDpi(IWorkspace view,uint targetDpi){TargetScale.Validate(targetDpi);var aware=view as IWorkspaceDpi;if(aware==null||aware.Dpi!=targetDpi)throw new DpiNotReadyException();}
            static CapacityEstimate Estimate(IWorkspace view,Snapshot state,Rectangle work,uint targetDpi){
                RequireWork(work);Index(state);if(view.AutoArrange)throw new InvalidOperationException("当前桌面启用了自动排列，未移动图标");
                var aware=view as IWorkspaceDpi;if(aware==null)throw new DpiNotReadyException();uint sourceDpi=aware.Dpi;var spacing=Grid(view);
                if(state.DesktopDpi!=0&&state.DesktopDpi!=sourceDpi)throw new DpiNotReadyException();
                var predicted=TargetScale.EstimateSpacing(spacing,sourceDpi,targetDpi);RequireDpi(view,sourceDpi);
                return new CapacityEstimate{ViewDpi=view is IWorkspaceViewDpi?((IWorkspaceViewDpi)view).ViewDpi:0,Count=state.Items.Count,SourceDpi=sourceDpi,TargetDpi=targetDpi,MeasuredSpacing=spacing,EstimatedSpacing=predicted,Work=work,Columns=(work.Width-12)/predicted.X,Rows=(work.Height-12)/predicted.Y};
            }
            public static CapacityEstimate Estimate(IWorkspace view,Rectangle work,uint targetDpi){return Estimate(view,view.Capture(),work,targetDpi);}
            static void RequireCapacity(CapacityEstimate estimate){if(estimate.Rows==0||estimate.Capacity<estimate.Count)throw new CapacityException();}
            public static void SaveForTarget(IWorkspace view,ISnapshotStore store,Rectangle work,uint targetDpi){
                if(store.Exists)throw new InvalidOperationException("上次图标恢复尚未确认，原备份已保留；请先完成恢复");
                var state=view.Capture();var estimate=Estimate(view,state,work,targetDpi);RequireCapacity(estimate);
                RequireDpi(view,estimate.SourceDpi);if(Grid(view)!=estimate.MeasuredSpacing)throw new DpiNotReadyException();state.DesktopDpi=estimate.SourceDpi;store.SaveNew(state);
            }
            static IList<Placement> Plan(IWorkspace view,Rectangle work,Snapshot state){Index(state);RequireWork(work);if(view.AutoArrange)throw new InvalidOperationException("当前桌面启用了自动排列，未移动图标");var spacing=Grid(view);long columns=Math.Max(0,(work.Width-12)/spacing.X),rows=Math.Max(0,(work.Height-12)/spacing.Y);if(rows==0||columns*rows<state.Items.Count)throw new CapacityException();var plan=new List<Placement>();for(int n=0;n<state.Items.Count;n++)plan.Add(new Placement{Item=state.Items[n],Position=new Point(checked(work.Left-view.Origin.X+12+(int)(n/rows)*spacing.X),checked(work.Top-view.Origin.Y+12+(int)(n%rows)*spacing.Y))});return plan;}
            public static IList<Placement> Plan(IWorkspace view,Rectangle work){return Plan(view,work,view.Capture());}
            public static void Save(IWorkspace view,ISnapshotStore store,Rectangle? work=null){if(store.Exists)throw new InvalidOperationException("上次图标恢复尚未确认，原备份已保留；请先完成恢复");if(work.HasValue)Plan(view,work.Value);var state=view.Capture();Index(state);store.SaveNew(state);}
            public static bool Verified(IList<Placement> target,Snapshot observed,Point spacing){var map=Index(observed);if(target.Any(p=>!map.ContainsKey(p.Item.Identity)))return false;var actual=target.Select(p=>map[p.Item.Identity]).ToArray();if(target.All(p=>p.Position.X==map[p.Item.Identity].X&&p.Position.Y==map[p.Item.Identity].Y))return true;
                // Grid snapping is acceptable only within half a cell AND with
                // every original row/column grouping and ordering preserved.
                if(target.Any(p=>Math.Abs((long)p.Position.X-map[p.Item.Identity].X)>spacing.X/2||Math.Abs((long)p.Position.Y-map[p.Item.Identity].Y)>spacing.Y/2))return false;
                int[] tx=target.Select(p=>p.Position.X).Distinct().OrderBy(n=>n).ToArray(),ty=target.Select(p=>p.Position.Y).Distinct().OrderBy(n=>n).ToArray(),ax=actual.Select(p=>p.X).Distinct().OrderBy(n=>n).ToArray(),ay=actual.Select(p=>p.Y).Distinct().OrderBy(n=>n).ToArray();if(tx.Length!=ax.Length||ty.Length!=ay.Length)return false;
                return target.All(p=>Array.IndexOf(tx,p.Position.X)==Array.IndexOf(ax,map[p.Item.Identity].X)&&Array.IndexOf(ty,p.Position.Y)==Array.IndexOf(ay,map[p.Item.Identity].Y));
            }
            static void Evidence(IWorkspace view,Snapshot before,IList<Placement> target,Snapshot observed,Point spacing,string phase,Exception error){var diagnostics=view as IPlacementDiagnostics;if(diagnostics!=null)try{diagnostics.RecordFailure(before,target,observed,spacing,phase,error);}catch{}}
            static void ApplyChecked(IWorkspace view,IList<Placement> target,uint requiredDpi=0,Point? requiredSpacing=null){
                var before=view.Capture();var latest=Index(before);var spacing=Grid(view);var rebound=target.Select(p=>new Placement{Item=latest[p.Item.Identity],Position=p.Position}).ToList();Snapshot observed=null;
                if(requiredDpi!=0)RequireDpi(view,requiredDpi);if(requiredSpacing.HasValue&&spacing!=requiredSpacing.Value)throw new DpiNotReadyException();
                try{view.Apply(rebound);observed=view.Capture();if(requiredDpi!=0)RequireDpi(view,requiredDpi);if(requiredSpacing.HasValue&&Grid(view)!=requiredSpacing.Value)throw new DpiNotReadyException();if(!Verified(target,observed,spacing))throw new IOException("图标位置回读不符");}
                catch(Exception error){
                    Evidence(view,before,target,observed,spacing,"apply",error);
                    try{var fresh=Index(view.Capture());var rollback=before.Items.Select(i=>new Placement{Item=fresh[i.Identity],Position=new Point(i.X,i.Y)}).ToList();Snapshot restored=null;
                        try{if(requiredDpi!=0)RequireDpi(view,requiredDpi);if(requiredSpacing.HasValue&&Grid(view)!=requiredSpacing.Value)throw new DpiNotReadyException();view.Apply(rollback);restored=view.Capture();if(!Verified(rollback,restored,spacing))throw new IOException("图标回退位置未确认");}
                        catch(Exception rollbackError){Evidence(view,before,rollback,restored,spacing,"rollback",rollbackError);throw;}
                    }catch(Exception recovery){throw new IOException("图标操作及回退未确认，恢复备份已保留",new AggregateException(error,recovery));}
                    throw new IOException("图标操作未完成，已撤销本轮移动并保留备份",error);
                }
            }
            public static int Place(IWorkspace view,ISnapshotStore store,Rectangle work){if(!store.Exists)throw new InvalidOperationException("缺少切屏前的图标备份，拒绝移动");Index(store.Load());var plan=Plan(view,work);ApplyChecked(view,plan);return plan.Count;}
            public static int PlaceAtDpi(IWorkspace view,ISnapshotStore store,Rectangle work,uint targetDpi){
                if(!store.Exists)throw new InvalidOperationException("缺少切屏前的图标备份，拒绝移动");Index(store.Load());RequireDpi(view,targetDpi);
                var spacing=Grid(view);var plan=Plan(view,work);RequireDpi(view,targetDpi);if(Grid(view)!=spacing)throw new DpiNotReadyException();
                ApplyChecked(view,plan,targetDpi,spacing);return plan.Count;
            }
            // Fallback is permitted ONLY for a measured capacity shortage, before
            // any position writes. DPI, Shell, snapshot and readback errors fail.
            public static bool TryPlaceAtDpi(IWorkspace view,ISnapshotStore store,Rectangle work,uint targetDpi,out CapacityEstimate actual){
                if(!store.Exists)throw new InvalidOperationException("缺少切屏前的图标备份，拒绝移动");Index(store.Load());RequireDpi(view,targetDpi);
                var state=view.Capture();actual=Estimate(view,state,work,targetDpi);RequireDpi(view,targetDpi);if(Grid(view)!=actual.MeasuredSpacing)throw new DpiNotReadyException();
                if(actual.Rows==0||actual.Capacity<actual.Count)return false;
                var plan=Plan(view,work,state);RequireDpi(view,targetDpi);if(Grid(view)!=actual.MeasuredSpacing)throw new DpiNotReadyException();ApplyChecked(view,plan,targetDpi,actual.MeasuredSpacing);return true;
            }
            public static void Restore(IWorkspace view,ISnapshotStore store){if(!store.Exists)return;var saved=store.Load();Index(saved);if(saved.DesktopDpi!=0)RequireDpi(view,saved.DesktopDpi);var observed=view.Capture();var current=Index(observed);if(saved.Schema>=2&&(saved.OriginX!=view.Origin.X||saved.OriginY!=view.Origin.Y))throw new InvalidOperationException("原显示布局尚未恢复，未移动图标；备份已保留");if(saved.Items.Any(i=>!current.ContainsKey(i.Identity)))throw new InvalidOperationException("部分原图标已改名或删除，未移动任何图标；备份已保留");var plan=saved.Items.Select(i=>new Placement{Item=current[i.Identity],Position=new Point(i.X,i.Y)}).ToList();if(!Verified(plan,observed,Grid(view))){if(view.AutoArrange)throw new InvalidOperationException("桌面自动排列状态阻止位置恢复，备份已保留");ApplyChecked(view,plan,saved.DesktopDpi,saved.DesktopDpi!=0?(Point?)Grid(view):null);}store.Complete();}
            // Safe timer retry after an earlier failure: exact comparison and
            // metadata completion only. This method cannot call Apply or scale.
            public static bool ConfirmAlreadyRestored(IWorkspace view,ISnapshotStore store){if(!store.Exists)return true;var saved=store.Load();Index(saved);var aware=view as IWorkspaceDpi;if(saved.DesktopDpi==0||aware==null||aware.Dpi!=saved.DesktopDpi||saved.OriginX!=view.Origin.X||saved.OriginY!=view.Origin.Y)return false;var current=Index(view.Capture());if(saved.Items.Any(i=>!current.ContainsKey(i.Identity)||current[i.Identity].X!=i.X||current[i.Identity].Y!=i.Y))return false;if(aware.Dpi!=saved.DesktopDpi)return false;store.Complete();return true;}
        }
        static T Locked<T>(Func<T> action){string name;using(var sha=SHA256.Create())name=BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(FilePath))).Replace("-","");using(var gate=new System.Threading.Mutex(false,"Local\\niguang-icons-"+name)){bool held=false;try{try{held=gate.WaitOne(3000);}catch(System.Threading.AbandonedMutexException){held=true;}if(!held)throw new IOException("桌面图标操作正在进行，请稍后再试");return action();}finally{if(held)gate.ReleaseMutex();}}}
        public static bool Pending{get{return File.Exists(FilePath);}}
        public static void RequireSaved(){if(!File.Exists(FilePath))throw new InvalidOperationException("缺少切屏前的桌面图标备份，已取消壁纸启动");new SnapshotFile(FilePath,LegacyIdentity).Load();}
        static void RecordCapacity(CapacityEstimate estimate,string phase){try{
            string directory=Path.GetDirectoryName(FilePath);Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory,"icon-capacity-"+phase+".private.json"),Json.Write(new{Schema=1,Phase=phase,estimate.Count,estimate.SourceDpi,estimate.TargetDpi,estimate.ViewDpi,Width=estimate.Work.Width,Height=estimate.Work.Height,MeasuredX=estimate.MeasuredSpacing.X,MeasuredY=estimate.MeasuredSpacing.Y,PlannedX=estimate.EstimatedSpacing.X,PlannedY=estimate.EstimatedSpacing.Y,estimate.Columns,estimate.Rows,estimate.Capacity}),new UTF8Encoding(false));
        }catch{}}
        public static void PreflightForTarget(Rectangle work,uint targetDpi,bool requireNoSnapshot){Locked(()=>{
            if(requireNoSnapshot&&Pending)throw new InvalidOperationException("已有未确认的图标备份，未开始新会话或修改桌面");
            using(var view=new NativeWorkspace()){var estimate=Transaction.Estimate(view,work,targetDpi);RecordCapacity(estimate,"preflight");if(estimate.Rows==0||estimate.Capacity<estimate.Count)throw new CapacityException();}return 0;
        });}
        public static void SaveForTarget(Rectangle work,uint targetDpi){Locked(()=>{using(var view=new NativeWorkspace())Transaction.SaveForTarget(view,new SnapshotFile(FilePath,LegacyIdentity),work,targetDpi);return 0;});}
        static void WaitForTarget(NativeWorkspace view,uint targetDpi,Action<int> pause){var watch=System.Diagnostics.Stopwatch.StartNew();if(!TargetScale.WaitForStable(()=>new Geometry{Dpi=view.Dpi,ViewDpi=view.ViewDpi,Spacing=view.Spacing,Origin=view.Origin},targetDpi,()=>watch.ElapsedMilliseconds,pause))throw new DpiNotReadyException();}
        public static void WaitForTarget(uint targetDpi,Action<int> pause){Locked(()=>{using(var view=new NativeWorkspace())WaitForTarget(view,targetDpi,pause);return 0;});}
        public static int PlaceOnAtDpi(Rectangle work,uint targetDpi){return Locked(()=>{
            using(var view=new NativeWorkspace()){if(view.Dpi!=targetDpi)throw new DpiNotReadyException();var estimate=Transaction.Estimate(view,work,targetDpi);RecordCapacity(estimate,"actual");return Transaction.PlaceAtDpi(view,new SnapshotFile(FilePath,LegacyIdentity),work,targetDpi);}
        });}
        public static bool TryPlaceOnAtDpi(Rectangle work,uint targetDpi){return Locked(()=>{using(var view=new NativeWorkspace()){CapacityEstimate actual;bool placed=Transaction.TryPlaceAtDpi(view,new SnapshotFile(FilePath,LegacyIdentity),work,targetDpi,out actual);RecordCapacity(actual,"auto-actual");return placed;}});}
        public static void CheckAutoResume(uint originalDpi=0){Locked(()=>{RequireSaved();using(var view=new NativeWorkspace())Transaction.CheckResume(view,new SnapshotFile(FilePath,LegacyIdentity),originalDpi);return 0;});}
        public static void Preflight(Rectangle work){using(var view=new NativeWorkspace())Transaction.Plan(view,work);}
        public static void CheckAvailable(Rectangle work){Locked(()=>{if(Pending)throw new InvalidOperationException("已有未确认的图标备份，未开始新会话或修改桌面");using(var view=new NativeWorkspace())Transaction.Plan(view,work);return 0;});}
        public static void SaveForWorkspace(Rectangle work){Locked(()=>{using(var view=new NativeWorkspace())Transaction.Save(view,new SnapshotFile(FilePath,LegacyIdentity),work);return 0;});}
        public static void Save(){Locked(()=>{using(var view=new NativeWorkspace())Transaction.Save(view,new SnapshotFile(FilePath,LegacyIdentity));return 0;});}
        public static int PlaceOn(Rectangle work){return Locked(()=>{using(var view=new NativeWorkspace())return Transaction.Place(view,new SnapshotFile(FilePath,LegacyIdentity),work);});}
        public static void Restore(){Locked(()=>{if(Pending)using(var view=new NativeWorkspace()){var store=new SnapshotFile(FilePath,LegacyIdentity);uint dpi=store.Load().DesktopDpi;if(dpi!=0)WaitForTarget(view,dpi,System.Threading.Thread.Sleep);Transaction.Restore(view,store);}return 0;});}
        public static bool ConfirmAlreadyRestored(){return Locked(()=>{using(var view=new NativeWorkspace())return Transaction.ConfirmAlreadyRestored(view,new SnapshotFile(FilePath,LegacyIdentity));});}
        public static object Inspect(Rectangle screen){using(var view=new View()){var snapshot=Read(view);int visible=snapshot.Items.Count(i=>screen.Contains(new Point(i.X+view.Origin.X,i.Y+view.Origin.Y)));string positions=String.Join("\n",snapshot.Items.OrderBy(i=>i.Identity,StringComparer.OrdinalIgnoreCase).Select(i=>i.Identity+"/"+i.X+"/"+i.Y));string hash;using(var sha=SHA256.Create())hash=Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(positions)));return new{total=snapshot.Items.Count,inside=visible,originX=view.Origin.X,originY=view.Origin.Y,positionHash=hash};}}

    }
    // A bounded serial worker. Status reads never wait for Shell/scale IPC.
    public sealed class DesktopRecoveryRunner {
        readonly object serial=new object();int running;public Exception LastError{get;private set;}
        public bool Running{get{return System.Threading.Interlocked.CompareExchange(ref running,0,0)!=0;}}
        public void Serialize(Action work){lock(serial)work();}
        public void TryStart(Func<bool> eligible,Action work){if(System.Threading.Interlocked.CompareExchange(ref running,1,0)!=0)return;System.Threading.ThreadPool.QueueUserWorkItem(_=>{try{lock(serial){LastError=null;if(eligible())work();}}catch(Exception error){LastError=error;}finally{System.Threading.Interlocked.Exchange(ref running,0);}});}
    }
    public sealed class DesktopRecoveryRecord {
        public int Version{get;set;}public int ScalePercent{get;set;}public bool DisplayReady{get;set;}
        public bool IconSnapshotHeld{get;set;}public bool ResumeAllowed{get;set;}public bool RestoreAttempted{get;set;}public bool CarryRejected{get;set;}
    }
    // Locked, deferred maintenance can be carried into another session. Actual
    // restoration failure is durable and must never become a reconnect bypass.
    public sealed class DesktopRecoveryJournal {
        readonly string path;bool attempted;readonly Func<DateTime> now;DateTime nextConfirmation;
        public DesktopRecoveryJournal(string path,Func<DateTime> now=null){this.path=path;this.now=now??(()=>DateTime.UtcNow);}
        public bool Pending{get{return File.Exists(path);}}
        public DesktopRecoveryRecord Read(){var value=Json.Read<DesktopRecoveryRecord>(File.ReadAllText(path));if(value==null||value.Version>1||!new[]{0,100,125,150,175,200,225,250,300,350,400,450,500}.Contains(value.ScalePercent))throw new InvalidDataException("桌面恢复记录无效，未更改桌面");return value;}
        static bool Reusable(DesktopRecoveryRecord value){return value.Version==1&&value.DisplayReady&&value.IconSnapshotHeld&&value.ResumeAllowed&&!value.RestoreAttempted&&!value.CarryRejected&&value.ScalePercent>0;}
        public bool CanResume{get{if(!Pending)return false;try{return Reusable(Read());}catch(Exception){return false;}}}
        void Write(DesktopRecoveryRecord value){Directory.CreateDirectory(Path.GetDirectoryName(path));string temporary=path+".writing-"+Guid.NewGuid().ToString("N");try{byte[] bytes=new UTF8Encoding(false).GetBytes(Json.Write(value));using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None)){stream.Write(bytes,0,bytes.Length);stream.Flush(true);}if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);}finally{if(File.Exists(temporary))File.Delete(temporary);}}
        public void Queue(int scale,bool ready,bool resumable=false,bool snapshotHeld=false){if(!new[]{0,100,125,150,175,200,225,250,300,350,400,450,500}.Contains(scale))throw new ArgumentException("恢复缩放无效");var prior=Pending?Read():null;bool held=snapshotHeld||(prior!=null&&prior.IconSnapshotHeld),failed=prior!=null&&prior.RestoreAttempted,rejected=prior!=null&&prior.CarryRejected;Write(new DesktopRecoveryRecord{Version=1,ScalePercent=scale,DisplayReady=ready,IconSnapshotHeld=held,RestoreAttempted=failed,CarryRejected=rejected,ResumeAllowed=ready&&resumable&&held&&!failed&&!rejected&&scale>0});attempted=false;}
        public int? BeginSession(Action saveFresh,Action<int> validateFrozen){
            if(Pending){var prior=Read();if(!Reusable(prior))throw new InvalidOperationException("桌面恢复异常或尚未就绪，原备份已保留");try{validateFrozen(prior.ScalePercent);}catch{prior.ResumeAllowed=false;prior.CarryRejected=true;Write(prior);throw;}Queue(prior.ScalePercent,false,false);return prior.ScalePercent;}
            saveFresh();Queue(0,false,false,true);return null;
        }
        public bool TryRestore(bool unlocked,Action<int> scale,Action icons,Func<bool> confirmWithoutMovement=null){
            if(!Pending||!unlocked)return false;
            if(attempted){if(confirmWithoutMovement==null||now()<nextConfirmation)return false;nextConfirmation=now().AddSeconds(5);if(!Read().DisplayReady||!confirmWithoutMovement())return false;File.Delete(path);return true;}
            attempted=true;nextConfirmation=now().AddSeconds(5);var record=Read();if(!record.DisplayReady||record.RestoreAttempted)return false;
            if(record.IconSnapshotHeld){record.ResumeAllowed=false;record.RestoreAttempted=true;Write(record);}
            if(record.ScalePercent!=0)scale(record.ScalePercent);icons();File.Delete(path);return true;
        }
        public void CancelForResume(){if(Pending)File.Delete(path);attempted=false;}
    }
    public static class DesktopRecoveryAvailability {
        public static void Apply(Status status,bool pending,bool reusable,bool locked,string error=null){
            bool inactive=status.State=="idle"||status.State=="error",deferred=inactive&&status.State=="idle"&&pending&&reusable;
            status.DesktopRecoveryDeferred=deferred;status.DesktopRecoveryPending=inactive&&pending&&!deferred;status.DesktopRecoveryWaitingForUnlock=inactive&&pending&&locked;
            if(deferred)status.Message="已待命，可再次远控；原图标备份保留，解锁本机后恢复排列。";
            else if(status.DesktopRecoveryPending)status.Message=error??"图标恢复尚未确认，原备份已保留；请查看电脑端诊断。";
        }
    }
}
