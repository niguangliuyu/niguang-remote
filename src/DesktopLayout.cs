using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace Niguang {
    // Runs once in the interactive user's scale helper, never a service loop.
    // The shell and application minimum-size caches can lag a DPI/topology change.
    public static class DesktopLayout {
        [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr window,int command);
        [StructLayout(LayoutKind.Sequential)]struct Placement{public uint length,flags,show;public System.Drawing.Point min,max;public Rect normal;}
        [DllImport("user32.dll")]static extern bool GetWindowPlacement(IntPtr window,ref Placement placement);
        [DllImport("user32.dll")]static extern bool SetWindowPlacement(IntPtr window,ref Placement placement);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassNameW(IntPtr window,System.Text.StringBuilder name,int count);
        [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr window,out uint pid);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowTextLengthW(IntPtr window);
        [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr window,int command);
        [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(System.Drawing.Point point,uint flags);
        public static System.Drawing.Rectangle PrimaryWork(){var info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};if(!GetMonitorInfoW(MonitorFromPoint(System.Drawing.Point.Empty,1),ref info))throw new System.ComponentModel.Win32Exception();return System.Drawing.Rectangle.FromLTRB(info.Work.Left,info.Work.Top,info.Work.Right,info.Work.Bottom);}
        // User-requested desktop return: minimize only ordinary applications in
        // the captured work area. Never minimize our wallpaper or tool windows.
        public static int MinimizeApplications(System.Drawing.Rectangle work,int onlyProcess=0){int count=0;uint own=(uint)System.Diagnostics.Process.GetCurrentProcess().Id;IntPtr previous=SetThreadDpiAwarenessContext(new IntPtr(-4));try{EnumWindows((window,data)=>{uint pid;GetWindowThreadProcessId(window,out pid);int style=GetWindowLongW(window,-16),extended=GetWindowLongW(window,-20),cloaked;if(pid==own||(onlyProcess!=0&&pid!=(uint)onlyProcess)||!IsWindowVisible(window)||IsIconic(window)||(style&0x40000000)!=0||(extended&0x08000080)!=0||GetWindowTextLengthW(window)==0)return true;if(DwmGetCloaked(window,14,out cloaked,4)==0&&cloaked!=0)return true;var name=new System.Text.StringBuilder(128);GetClassNameW(window,name,name.Capacity);if(new[]{"Progman","WorkerW","Shell_TrayWnd","Shell_SecondaryTrayWnd"}.Contains(name.ToString()))return true;Rect r;if(GetWindowRect(window,out r)&&work.Contains(new System.Drawing.Point(r.Left+r.Width/2,r.Top+r.Height/2))){if(ShowWindowAsync(window,6))count++;}return true;},IntPtr.Zero);}finally{if(previous!=IntPtr.Zero)SetThreadDpiAwarenessContext(previous);}return count;}
        // WINDOWPLACEMENT uses workspace coordinates for ordinary top-level
        // windows, whereas GetWindowRect/SetWindowPos use screen coordinates.
        // Keep taskbars at the top/left from moving restored windows off-screen.
        internal static System.Drawing.Rectangle PlacementCoordinates(System.Drawing.Rectangle bounds,System.Drawing.Rectangle monitor,System.Drawing.Rectangle work,bool toScreen){
            int sign=toScreen?1:-1;bounds.Offset(sign*(work.Left-monitor.Left),sign*(work.Top-monitor.Top));return bounds;
        }
        public static int MoveWindowsTo(System.Drawing.Rectangle destination,System.Drawing.Rectangle[] covered,int onlyProcess=0){
            int moved=0;IntPtr previous=SetThreadDpiAwarenessContext(new IntPtr(-4));uint own=(uint)System.Diagnostics.Process.GetCurrentProcess().Id;
            try{EnumWindows((window,data)=>{try{
                int style=GetWindowLongW(window,-16),extended=GetWindowLongW(window,-20),cloaked;uint pid;GetWindowThreadProcessId(window,out pid);
                if(pid==own || (onlyProcess!=0 && pid!=(uint)onlyProcess) || !IsWindowVisible(window) || (style&0x40000000)!=0 || (extended&0x08000080)!=0 || GetWindowTextLengthW(window)==0)return true;
                var name=new System.Text.StringBuilder(128);GetClassNameW(window,name,name.Capacity);if(new[]{"Progman","WorkerW","Shell_TrayWnd","Shell_SecondaryTrayWnd"}.Contains(name.ToString()))return true;
                if(DwmGetCloaked(window,14,out cloaked,4)==0&&cloaked!=0)return true;
                bool minimized=IsIconic(window);var placement=new Placement{length=(uint)Marshal.SizeOf(typeof(Placement))};Rect rect;
                if(minimized){
                    if(!GetWindowPlacement(window,ref placement))return true;rect=placement.normal;
                    var info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};
                    if(!GetMonitorInfoW(MonitorFromWindow(window,2),ref info))return true;
                    var screen=PlacementCoordinates(new System.Drawing.Rectangle(rect.Left,rect.Top,rect.Width,rect.Height),new System.Drawing.Rectangle(info.Monitor.Left,info.Monitor.Top,info.Monitor.Width,info.Monitor.Height),new System.Drawing.Rectangle(info.Work.Left,info.Work.Top,info.Work.Width,info.Work.Height),true);
                    rect=new Rect{Left=screen.Left,Top=screen.Top,Right=screen.Right,Bottom=screen.Bottom};
                }else if(!GetWindowRect(window,out rect))return true;
                // Maximized nonclient borders may protrude onto the neighbouring
                // display. Ownership, not any border intersection, decides routing.
                var bounds=new System.Drawing.Rectangle(rect.Left,rect.Top,rect.Width,rect.Height);var center=new System.Drawing.Point(rect.Left+rect.Width/2,rect.Top+rect.Height/2);
                if(destination.Contains(center) || !covered.Any(r=>r.Contains(center)))return true;
                int width=Math.Max(100,Math.Min(rect.Width,destination.Width)),height=Math.Max(80,Math.Min(rect.Height,destination.Height));int x=destination.Left+Math.Max(0,(destination.Width-width)/2),y=destination.Top+Math.Max(0,(destination.Height-height)/2);
                if(minimized){
                    var destinationRect=new Rect{Left=destination.Left,Top=destination.Top,Right=destination.Right,Bottom=destination.Bottom};
                    var info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};
                    if(!GetMonitorInfoW(MonitorFromRect(ref destinationRect,2),ref info))return true;
                    var normal=PlacementCoordinates(new System.Drawing.Rectangle(x,y,width,height),new System.Drawing.Rectangle(info.Monitor.Left,info.Monitor.Top,info.Monitor.Width,info.Monitor.Height),new System.Drawing.Rectangle(info.Work.Left,info.Work.Top,info.Work.Width,info.Work.Height),false);
                    placement.normal=new Rect{Left=normal.Left,Top=normal.Top,Right=normal.Right,Bottom=normal.Bottom};placement.flags|=4;if(SetWindowPlacement(window,ref placement))moved++;
                }
                else{bool max=IsZoomed(window);if(max)ShowWindowAsync(window,9);if(SetWindowPos(window,IntPtr.Zero,x,y,width,height,0x4414))moved++;if(max)ShowWindowAsync(window,3);}
            }catch{}return true;},IntPtr.Zero);}finally{if(previous!=IntPtr.Zero)SetThreadDpiAwarenessContext(previous);}return moved;
        }
        [StructLayout(LayoutKind.Sequential)] struct Rect {public int Left,Top,Right,Bottom;public int Width{get{return Right-Left;}}public int Height{get{return Bottom-Top;}}}
        [StructLayout(LayoutKind.Sequential)] struct MonitorInfo {public int Size;public Rect Monitor,Work;public uint Flags;}
        [StructLayout(LayoutKind.Sequential)] struct AppBarData {public uint Size;public IntPtr Window;public uint Callback,Edge;public Rect Bounds;public IntPtr Param;}
        delegate bool Visitor(IntPtr window,IntPtr param);
        [DllImport("user32.dll")] static extern bool EnumWindows(Visitor visitor,IntPtr param);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr window);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window,uint command);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern IntPtr FindWindowW(string className,string title);
        [DllImport("shell32.dll")] static extern UIntPtr SHAppBarMessage(uint message,ref AppBarData data);
        [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr window,int index);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr window,out Rect rect);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr window,uint flags);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromRect(ref Rect rect,uint flags);
        [DllImport("user32.dll")] static extern bool GetMonitorInfoW(IntPtr monitor,ref MonitorInfo info);
        [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int width,int height,uint flags);
        [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr window,int attribute,out Rect rect,int size);
        [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")] static extern int DwmGetCloaked(IntPtr window,int attribute,out int value,int size);
        public static void ConfigureTaskbar(bool mobile){
            const string keyPath=@"Software\niguang\DesktopSession";
            IntPtr taskbar=FindWindowW("Shell_TrayWnd",null);
            if(taskbar==IntPtr.Zero)return;
            var data=new AppBarData{Size=(uint)Marshal.SizeOf(typeof(AppBarData)),Window=taskbar};
            using(var key=Registry.CurrentUser.CreateSubKey(keyPath)){
                object saved=key.GetValue("TaskbarState");
                uint current=(uint)SHAppBarMessage(4,ref data).ToUInt64();
                if(mobile){
                    if(saved==null){key.SetValue("TaskbarState",(int)current,RegistryValueKind.DWord);key.Flush();}
                    data.Param=new IntPtr(current|1u);SHAppBarMessage(10,ref data);
                }else if(saved!=null){
                    data.Param=new IntPtr(Convert.ToInt32(saved));SHAppBarMessage(10,ref data);
                    key.DeleteValue("TaskbarState",false);
                }
            }
        }
        public static int FitWorkAreas(){
            IntPtr previous=SetThreadDpiAwarenessContext(new IntPtr(-4));int changes=0;
            try{
                // Let Explorer publish its post-scale taskbar work area first.
                foreach(int delay in new[]{200,400,700}){
                    Thread.Sleep(delay);
                    EnumWindows(delegate(IntPtr window,IntPtr ignored){
                        if(!IsWindowVisible(window) || IsIconic(window))return true;
                        int style=GetWindowLongW(window,-16),extended=GetWindowLongW(window,-20),cloaked;
                        if((style&0x00c00000)!=0x00c00000 || (style&0x00040000)==0 || (style&0x40000000)!=0 || (extended&0x80)!=0 || GetWindow(window,4)!=IntPtr.Zero)return true;
                        if(DwmGetCloaked(window,14,out cloaked,4)==0 && cloaked!=0)return true;
                        Rect outer,visible;if(!GetWindowRect(window,out outer))return true;
                        if(DwmGetWindowAttribute(window,9,out visible,16)!=0)visible=outer;
                        var info=new MonitorInfo{Size=Marshal.SizeOf(typeof(MonitorInfo))};
                        if(!GetMonitorInfoW(MonitorFromWindow(window,2),ref info) || info.Work.Width<320 || info.Work.Height<200)return true;
                        var work=info.Work;bool maximized=IsZoomed(window);
                        if(!maximized && visible.Left<=info.Monitor.Left && visible.Top<=info.Monitor.Top && visible.Right>=info.Monitor.Right && visible.Bottom>=info.Monitor.Bottom)return true;
                        int width=maximized?work.Width:Math.Min(visible.Width,work.Width),height=maximized?work.Height:Math.Min(visible.Height,work.Height);
                        int x=maximized?work.Left:Math.Max(work.Left,Math.Min(visible.Left,work.Right-width));
                        int y=maximized?work.Top:Math.Max(work.Top,Math.Min(visible.Top,work.Bottom-height));
                        if(width<=0 || height<=0 || (visible.Left==x && visible.Top==y && visible.Width==width && visible.Height==height))return true;
                        int left=visible.Left-outer.Left,top=visible.Top-outer.Top,right=outer.Right-visible.Right,bottom=outer.Bottom-visible.Bottom;
                        // No activation/Z-order changes. Avoid stale WM_WINDOWPOSCHANGING
                        // minimum caches; WM_SIZE still reaches the app to reflow content.
                        if(SetWindowPos(window,IntPtr.Zero,x-left,y-top,width+left+right,height+top+bottom,0x4414))changes++;
                        return true;
                    },IntPtr.Zero);
                }
            }finally{if(previous!=IntPtr.Zero)SetThreadDpiAwarenessContext(previous);}
            return changes;
        }
    }
}
