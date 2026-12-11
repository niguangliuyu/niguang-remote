using System;using System.Collections.Generic;using System.Drawing;using System.IO.MemoryMappedFiles;using System.Linq;using System.Runtime.InteropServices;using System.Security.AccessControl;using System.Security.Principal;using System.Threading;
namespace Niguang {
 public sealed class DesktopAppWindow {public string Key;public long Handle;public bool Minimized,Maximized;public object Placement;}
 public interface IDesktopWindows {IList<DesktopAppWindow> Read();void Minimize(DesktopAppWindow window);void Restore(DesktopAppWindow window,DesktopAppWindow original);void Order(IList<DesktopAppWindow> topFirst);}
 // State always comes from a fresh native read, never from the number of taps.
 public sealed class DesktopWindowController {
  readonly IDesktopWindows windows;readonly Dictionary<string,DesktopAppWindow> saved=new Dictionary<string,DesktopAppWindow>();readonly List<string> order=new List<string>();
  public DesktopWindowController(IDesktopWindows windows){this.windows=windows;}
  IList<DesktopAppWindow> Read(){var all=windows.Read();var keys=new HashSet<string>(all.Select(w=>w.Key));foreach(var key in saved.Keys.Where(k=>!keys.Contains(k)).ToArray()){saved.Remove(key);order.Remove(key);}return all;}
  public DesktopControlState State(){var all=Read();int visible=all.Count(w=>!w.Minimized),minimized=all.Count(w=>w.Minimized);return new DesktopControlState{Mode=visible>0?"desktop":minimized>0?"windows":"none",Available=visible+minimized>0,Visible=visible,Minimized=minimized,Revision=DateTime.UtcNow.Ticks};}
  public void Apply(string operation){var all=Read();var visible=all.Where(w=>!w.Minimized).ToList();
   if(operation=="desktop"){
    if(visible.Count==0)return;var retained=order.Where(k=>saved.ContainsKey(k)&&!visible.Any(w=>w.Key==k)).ToArray();order.Clear();foreach(var w in visible){saved[w.Key]=w;order.Add(w.Key);}order.AddRange(retained);
    foreach(var w in visible)windows.Minimize(w);
   }else if(operation=="windows"){
    // A stale restore tap must not rearrange windows opened since that snapshot.
    if(visible.Count!=0)return;var minimized=all.Where(w=>w.Minimized).ToDictionary(w=>w.Key);var restore=order.Where(minimized.ContainsKey).Select(k=>minimized[k]).ToList();if(restore.Count==0)restore=all.Where(w=>w.Minimized).ToList();
    foreach(var w in restore.AsEnumerable().Reverse()){DesktopAppWindow original;saved.TryGetValue(w.Key,out original);windows.Restore(w,original);}windows.Order(restore);
    foreach(var w in restore){saved.Remove(w.Key);order.Remove(w.Key);}
   }else throw new ArgumentException("未知窗口操作");
  }
 }
 public sealed class NativeDesktopWindows : IDesktopWindows {
  readonly Func<Rectangle> workspace;readonly int onlyProcess;Rectangle lastWork;bool workKnown;int generation;readonly uint own=(uint)System.Diagnostics.Process.GetCurrentProcess().Id;
  public NativeDesktopWindows(Func<Rectangle> workspace,int onlyProcess=0){this.workspace=workspace;this.onlyProcess=onlyProcess;}
  [StructLayout(LayoutKind.Sequential)]struct Rect{public int Left,Top,Right,Bottom;}
  [StructLayout(LayoutKind.Sequential)]struct Placement{public uint Size,Flags,Show;public Point Min,Max;public Rect Normal;}
  [StructLayout(LayoutKind.Sequential)]struct Monitor{public int Size;public Rect Bounds,Work;public uint Flags;}
  delegate bool Visitor(IntPtr h,IntPtr p);
  [DllImport("user32.dll")]static extern bool EnumWindows(Visitor visitor,IntPtr data);
  [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
  [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
  [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
  [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
  [DllImport("user32.dll")]static extern int GetWindowLongW(IntPtr h,int n);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassNameW(IntPtr h,System.Text.StringBuilder text,int n);
  [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowTextLengthW(IntPtr h);
  [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rect rect);
  [DllImport("user32.dll")]static extern bool GetWindowPlacement(IntPtr h,ref Placement value);
  [DllImport("user32.dll")]static extern bool SetWindowPlacement(IntPtr h,ref Placement value);
  [DllImport("user32.dll")]static extern IntPtr MonitorFromWindow(IntPtr h,uint flags);
  [DllImport("user32.dll")]static extern bool GetMonitorInfoW(IntPtr h,ref Monitor info);
  [DllImport("user32.dll")]static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
  [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int command);
  [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
  [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int n,out int value,int size);
  static Rectangle Box(Rect r){return Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom);}
  public IList<DesktopAppWindow> Read(){var result=new List<DesktopAppWindow>();var previous=SetThreadDpiAwarenessContext(new IntPtr(-4));try{var processStarts=new Dictionary<uint,long>();Rectangle work=workspace();if(!workKnown||work!=lastWork){workKnown=true;lastWork=work;generation++;}EnumWindows((h,p)=>{try{
   uint pid;uint thread=GetWindowThreadProcessId(h,out pid);int style=GetWindowLongW(h,-16),ex=GetWindowLongW(h,-20),cloaked;
   if(pid==own||(onlyProcess!=0&&pid!=(uint)onlyProcess)||!IsWindowVisible(h)||(style&0x40000000)!=0||(ex&0x08000080)!=0||GetWindowTextLengthW(h)==0)return true;
   if(DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0)return true;var name=new System.Text.StringBuilder(128);GetClassNameW(h,name,128);if(new[]{"Progman","WorkerW","Shell_TrayWnd","Shell_SecondaryTrayWnd"}.Contains(name.ToString()))return true;
   var placement=new Placement{Size=(uint)Marshal.SizeOf(typeof(Placement))};if(!GetWindowPlacement(h,ref placement))return true;bool minimized=IsIconic(h);Rectangle bounds;
   if(minimized){var info=new Monitor{Size=Marshal.SizeOf(typeof(Monitor))};if(!GetMonitorInfoW(MonitorFromWindow(h,2),ref info))return true;bounds=Box(placement.Normal);bounds.Offset(info.Work.Left-info.Bounds.Left,info.Work.Top-info.Bounds.Top);}else{Rect r;if(!GetWindowRect(h,out r))return true;bounds=Box(r);}
   if(!work.Contains(new Point(bounds.Left+bounds.Width/2,bounds.Top+bounds.Height/2)))return true;
   long started;if(!processStarts.TryGetValue(pid,out started)){try{using(var process=System.Diagnostics.Process.GetProcessById((int)pid))started=process.StartTime.ToUniversalTime().Ticks;}catch{started=0;}processStarts[pid]=started;}
   result.Add(new DesktopAppWindow{Key=h.ToInt64()+":"+pid+":"+thread+":"+started+":"+name+":"+generation,Handle=h.ToInt64(),Minimized=minimized,Maximized=minimized?(placement.Flags&2)!=0:IsZoomed(h),Placement=placement});
  }catch{}return true;},IntPtr.Zero);}finally{if(previous!=IntPtr.Zero)SetThreadDpiAwarenessContext(previous);}return result;}
  bool Current(DesktopAppWindow w){return Read().Any(x=>x.Key==w.Key);}
  public void Minimize(DesktopAppWindow window){if(Current(window))ShowWindowAsync(new IntPtr(window.Handle),6);}
  public void Restore(DesktopAppWindow window,DesktopAppWindow original){var previous=SetThreadDpiAwarenessContext(new IntPtr(-4));try{if(!Current(window))return;var h=new IntPtr(window.Handle);if(original!=null&&original.Placement is Placement){var value=(Placement)original.Placement;value.Flags|=4;value.Show=original.Maximized?3u:4u;SetWindowPlacement(h,ref value);}else ShowWindowAsync(h,window.Maximized?3:4);}finally{if(previous!=IntPtr.Zero)SetThreadDpiAwarenessContext(previous);}}
  public void Order(IList<DesktopAppWindow> topFirst){foreach(var w in topFirst.Reverse())if(Current(w))SetWindowPos(new IntPtr(w.Handle),IntPtr.Zero,0,0,0,0,0x13);if(topFirst.Count>0&&Current(topFirst[0]))SetForegroundWindow(new IntPtr(topFirst[0].Handle));}
 }
 // Fixed-size private IPC. No window handles, names or paths leave this process.
 public sealed class DesktopControlRuntime : IDisposable {
  readonly WallpaperProcess worker=new WallpaperProcess();MemoryMappedFile map;MemoryMappedViewAccessor view;EventWaitHandle ready;int sequence;
  public bool Running{get{return worker.Running&&view!=null;}}
  public void Start(string owner){if(Running)return;Dispose();string name="Global\\niguang-desktop-"+Guid.NewGuid().ToString("N");var acl=new MemoryMappedFileSecurity();var events=new EventWaitHandleSecurity();foreach(string sid in new[]{owner,"S-1-5-18"}){var identity=new SecurityIdentifier(sid);acl.AddAccessRule(new AccessRule<MemoryMappedFileRights>(identity,MemoryMappedFileRights.FullControl,AccessControlType.Allow));events.AddAccessRule(new EventWaitHandleAccessRule(identity,EventWaitHandleRights.FullControl,AccessControlType.Allow));}acl.SetAccessRuleProtection(true,false);events.SetAccessRuleProtection(true,false);bool created;
   try{map=MemoryMappedFile.CreateNew(name,128,MemoryMappedFileAccess.ReadWrite,MemoryMappedFileOptions.None,acl,System.IO.HandleInheritability.None);view=map.CreateViewAccessor();ready=new EventWaitHandle(false,EventResetMode.ManualReset,name+"-ready",out created,events);worker.StartDesktopWorker(owner,name);if(!ready.WaitOne(3000)||!worker.Running)throw new TimeoutException("窗口状态助手未就绪");}catch{Dispose();throw;}
  }
  public DesktopControlState Read(){if(!Running)return null;for(int i=0;i<4;i++){int before=view.ReadInt32(32);if((before&1)!=0)continue;int mode=view.ReadInt32(36),visible=view.ReadInt32(40),minimized=view.ReadInt32(44);long at=view.ReadInt64(48);Thread.MemoryBarrier();if(before!=view.ReadInt32(32))continue;if(at==0||(DateTime.UtcNow.Ticks-at)>TimeSpan.FromSeconds(3).Ticks)return null;return new DesktopControlState{Mode=mode==1?"desktop":mode==2?"windows":"none",Available=mode!=0,Visible=visible,Minimized=minimized,Revision=at};}return null;}
  public void Apply(string op){if(!Running)throw new InvalidOperationException("窗口状态尚未就绪");int id=++sequence;view.Write(4,op=="desktop"?1:op=="windows"?2:0);view.Write(0,id);var clock=System.Diagnostics.Stopwatch.StartNew();while(clock.ElapsedMilliseconds<1800){if(view.ReadInt32(8)==id){if(view.ReadInt32(12)!=0)throw new InvalidOperationException("窗口操作未完成，请查看实际桌面后重试");return;}if(!worker.Running)break;Thread.Sleep(10);}throw new TimeoutException("窗口操作结果待确认，请等待状态更新");}
  public void Dispose(){worker.Dispose();if(ready!=null){ready.Dispose();ready=null;}if(view!=null){view.Dispose();view=null;}if(map!=null){map.Dispose();map=null;}sequence=0;}
  public static int Helper(string name){if(name==null||!System.Text.RegularExpressions.Regex.IsMatch(name,@"^Global\\niguang-desktop-[a-f0-9]{32}$"))throw new ArgumentException("窗口通道无效");using(var map=MemoryMappedFile.OpenExisting(name,MemoryMappedFileRights.ReadWrite))using(var view=map.CreateViewAccessor())using(var ready=EventWaitHandle.OpenExisting(name+"-ready",EventWaitHandleRights.Modify)){
   var controller=new DesktopWindowController(new NativeDesktopWindows(DesktopLayout.PrimaryWork));int seen=0,publish=0;Action update=()=>{var state=controller.State();view.Write(32,++publish);Thread.MemoryBarrier();view.Write(36,state.Mode=="desktop"?1:state.Mode=="windows"?2:0);view.Write(40,state.Visible);view.Write(44,state.Minimized);view.Write(48,state.Revision);Thread.MemoryBarrier();view.Write(32,++publish);};update();ready.Set();
   while(!WindowsDesktop.Locked()){int id=view.ReadInt32(0);if(id!=seen){seen=id;int failed=0;try{controller.Apply(view.ReadInt32(4)==1?"desktop":"windows");}catch{failed=1;}Thread.Sleep(60);update();view.Write(12,failed);view.Write(8,id);}else update();Thread.Sleep(120);}
  }return 0;}
 }
}
