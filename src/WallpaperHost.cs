using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;
namespace Niguang {
    // A copied layout is compared before routing any application windows. Screen
    // objects captured at startup must not outlive a display topology change.
    internal sealed class WallpaperDisplay {
        public string Name;public Rectangle Bounds,Work;public bool Primary;
    }
    internal sealed class WallpaperLayout {
        public readonly WallpaperDisplay Remote;public readonly WallpaperDisplay[] Physical;
        public WallpaperLayout(string remoteName,WallpaperDisplay[] displays,bool iconsOnly=false){
            if(iconsOnly){if(displays==null||displays.Length==0||displays.Any(d=>d==null||d.Bounds.Width<=0||d.Bounds.Height<=0))throw new InvalidOperationException("找不到远控桌面工作区");Remote=displays.Single(d=>d.Primary);Physical=displays.Where(d=>d!=Remote).ToArray();return;}
            if(displays==null || displays.Length!=2 || displays.Any(d=>d==null || String.IsNullOrEmpty(d.Name) || d.Bounds.Width<=0 || d.Bounds.Height<=0) || displays.Select(d=>d.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=displays.Length)throw new InvalidOperationException("壁纸方案需要一块实体屏与一块独立虚拟屏");
            Remote=displays.SingleOrDefault(d=>String.Equals(d.Name,remoteName,StringComparison.OrdinalIgnoreCase));Physical=displays.Where(d=>d!=Remote).ToArray();
            if(Remote==null || !Remote.Primary || Remote.Bounds.Location!=Point.Empty || Physical.Length!=1 || Physical[0].Primary || Physical[0].Bounds.IntersectsWith(Remote.Bounds) || !Remote.Bounds.Contains(Remote.Work) || Remote.Work.Width<=0 || Remote.Work.Height<=0)throw new InvalidOperationException("远控显示器必须是独立虚拟主屏，实体屏不得与远控画面重叠");
        }
        public bool SameGeometry(WallpaperLayout other){return other!=null && String.Equals(Remote.Name,other.Remote.Name,StringComparison.OrdinalIgnoreCase) && Remote.Bounds==other.Remote.Bounds && Physical.Length==other.Physical.Length && Physical.All(p=>other.Physical.Any(q=>String.Equals(p.Name,q.Name,StringComparison.OrdinalIgnoreCase) && p.Bounds==q.Bounds));}
        public static WallpaperDisplay[] ReadDisplays(){return Screen.AllScreens.Select(s=>new WallpaperDisplay{Name=s.DeviceName,Bounds=s.Bounds,Work=s.WorkingArea,Primary=s.Primary}).ToArray();}
    }
    // Shell taskbars are topmost too and can raise themselves over a passive
    // cover. Reassert only our own physical-panel windows, never hide Explorer,
    // change taskbar registry settings, activate a window or touch the remote bar.
    internal sealed class WallpaperShellGuard : IDisposable {
        delegate void WinEvent(IntPtr hook,uint kind,IntPtr window,int objectId,int childId,uint thread,uint time);
        delegate bool Visitor(IntPtr window,IntPtr ignored);
        [StructLayout(LayoutKind.Sequential)]struct Rect{public int left,top,right,bottom;}
        [StructLayout(LayoutKind.Sequential)]struct Monitor{public int size;public Rect bounds,work;public uint flags;}
        [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,WinEvent callback,uint process,uint thread,uint flags);
        [DllImport("user32.dll")]static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")]static extern bool EnumWindows(Visitor visitor,IntPtr ignored);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassNameW(IntPtr window,System.Text.StringBuilder name,int count);
        [DllImport("user32.dll")]static extern IntPtr MonitorFromWindow(IntPtr window,uint flags);
        [DllImport("user32.dll")]static extern bool GetMonitorInfoW(IntPtr monitor,ref Monitor info);
        [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr window,uint command);
        [DllImport("user32.dll",SetLastError=true)]static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int w,int h,uint flags);
        readonly WallpaperWindow[] covers;readonly Rectangle[] covered;readonly Func<IntPtr,bool> classify;readonly Action<string> failed;readonly WinEvent callback;
        readonly System.Collections.Generic.List<IntPtr> hooks=new System.Collections.Generic.List<IntPtr>();GCHandle callbackRoot;bool disposed,correcting,pending;
        internal int Corrections{get;private set;}
        internal static bool Matches(string name,Rectangle monitor,Rectangle[] covered){return (name=="Shell_TrayWnd" || name=="Shell_SecondaryTrayWnd") && covered.Any(bounds=>bounds==monitor);}
        bool PhysicalTaskbar(IntPtr window){var name=new System.Text.StringBuilder(128);if(GetClassNameW(window,name,name.Capacity)==0)return false;var info=new Monitor{size=Marshal.SizeOf(typeof(Monitor))};if(!GetMonitorInfoW(MonitorFromWindow(window,2),ref info))return false;return Matches(name.ToString(),Rectangle.FromLTRB(info.bounds.left,info.bounds.top,info.bounds.right,info.bounds.bottom),covered);}
        internal WallpaperShellGuard(WallpaperWindow[] covers,Rectangle[] covered,Action<string> failed,Func<IntPtr,bool> classify=null){
            this.covers=covers;this.covered=covered;this.failed=failed;this.classify=classify??PhysicalTaskbar;callback=OnEvent;callbackRoot=GCHandle.Alloc(callback);
            try{foreach(var range in new[]{new uint[]{3,3},new uint[]{0x8002,0x8004},new uint[]{0x800b,0x800b}}){var hook=SetWinEventHook(range[0],range[1],IntPtr.Zero,callback,0,0,2);if(hook==IntPtr.Zero)throw new System.ComponentModel.Win32Exception();hooks.Add(hook);}Maintain();}catch{Dispose();throw;}
        }
        void OnEvent(IntPtr hook,uint kind,IntPtr window,int objectId,int childId,uint thread,uint time){
            if(disposed || window==IntPtr.Zero)return;
            try{
                // Z-order notifications can identify the desktop container,
                // rather than the taskbar that was raised. Coalesce those scans.
                if(kind==0x8004){if(!pending){var owner=covers.FirstOrDefault(c=>!c.IsDisposed && c.IsHandleCreated);if(owner!=null){pending=true;owner.BeginInvoke((Action)(()=>{pending=false;if(disposed)return;try{Maintain();}catch(Exception error){failed(error.Message);}}));}}return;}
                if(kind!=3 && (objectId!=0 || childId!=0))return;if(classify(window))Reassert(window);
            }catch(Exception error){failed(error.Message);}
        }
        void Reassert(IntPtr taskbar){
            if(correcting || !IsWindowVisible(taskbar))return;correcting=true;try{foreach(var cover in covers){if(cover.IsDisposed || !cover.Visible)continue;bool above=false;int remaining=4096;for(var cursor=GetWindow(cover.Handle,3);cursor!=IntPtr.Zero && --remaining>0;cursor=GetWindow(cursor,3))if(cursor==taskbar){above=true;break;}if(above){if(!SetWindowPos(cover.Handle,new IntPtr(-1),0,0,0,0,0x13))throw new System.ComponentModel.Win32Exception();Corrections++;}}}finally{correcting=false;}
        }
        internal void Maintain(){if(disposed)return;Exception failure=null;EnumWindows((window,ignored)=>{try{if(classify(window))Reassert(window);return true;}catch(Exception error){failure=error;return false;}},IntPtr.Zero);if(failure!=null)throw failure;}
        public void Dispose(){if(disposed)return;disposed=true;foreach(var hook in hooks)UnhookWinEvent(hook);hooks.Clear();if(callbackRoot.IsAllocated)callbackRoot.Free();}
    }
    sealed class WallpaperWindow : Form {
        readonly Image image;readonly bool preview;public event EventHandler DisplayLayoutChanged;
        [DllImport("user32.dll")]static extern IntPtr SetCursor(IntPtr cursor);
        internal bool HideClientPointer{get{return !preview;}}
        public WallpaperWindow(Image image,Rectangle bounds,bool preview=false,Func<Status> endSession=null){
            this.image=image;this.preview=preview;AutoScaleMode=AutoScaleMode.None;Text=L10n.T("实体屏壁纸预览");FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;Bounds=bounds;TopMost=true;DoubleBuffered=true;BackColor=Color.Black;
            if(!preview){Text=L10n.T("实体屏壁纸");return;}
            var escape=new WallpaperExitButton{Text=L10n.T("退出试运行"),Width=360,Height=52};
            var trialHint=new Label{Text=L10n.T("退出将结束本轮远控；试运行最长 3 分钟。"),AutoSize=false,TextAlign=ContentAlignment.MiddleRight,Font=new Font("Microsoft YaHei UI",9),ForeColor=Color.White,BackColor=Color.FromArgb(31,38,51),Size=new Size(600,48),Visible=preview};
            Controls.Add(escape);Controls.Add(trialHint);
            Action place=()=>{trialHint.Width=Math.Min(600,Math.Max(1,ClientSize.Width-48));escape.Width=Math.Min(360,Math.Max(1,ClientSize.Width-48));escape.Location=new Point(Math.Max(12,ClientSize.Width-escape.Width-24),Math.Max(12,ClientSize.Height-escape.Height-24));trialHint.Location=new Point(Math.Max(12,ClientSize.Width-trialHint.Width-24),Math.Max(12,escape.Top-56));};Resize+=(s,e)=>place();place();
            escape.Click+=async(s,e)=>{
                escape.Enabled=false;escape.Text=L10n.T("正在结束远控…");
                try{var result=await System.Threading.Tasks.Task.Run(endSession??(()=>PipeClient.Send(new Command{Action="deactivate"},false)));if(!IsDisposed&&(result==null||!result.Ok)){escape.Text=L10n.T("退出失败，请重试");escape.Enabled=true;}}
                catch{if(!IsDisposed){escape.Text=L10n.T("退出失败，请重试");escape.Enabled=true;}}
            };
        }
        protected override bool ShowWithoutActivation{get{return true;}}
        protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000080;return p;}}
        protected override void OnShown(EventArgs e){base.OnShown(e);if(HideClientPointer && Bounds.Contains(Cursor.Position))SetCursor(IntPtr.Zero);}
        protected override void WndProc(ref Message message){
            // Only the cursor above this physical-cover client area is hidden.
            // No ShowCursor counter, global cursor replacement or remote-screen hook.
            if(HideClientPointer && message.Msg==0x0020 && (message.LParam.ToInt64()&0xffff)==1){SetCursor(IntPtr.Zero);message.Result=new IntPtr(1);return;}
            // Withdraw a cover immediately when Windows changes display layout;
            // the host validates again before it is allowed to reappear.
            if(message.Msg==0x007e){Hide();var changed=DisplayLayoutChanged;if(changed!=null)changed(this,EventArgs.Empty);}
            base.WndProc(ref message);
        }
        protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(Color.Black);float ratio=Math.Max((float)ClientSize.Width/image.Width,(float)ClientSize.Height/image.Height);float w=image.Width*ratio,h=image.Height*ratio;e.Graphics.InterpolationMode=InterpolationMode.HighQualityBicubic;e.Graphics.DrawImage(image,(ClientSize.Width-w)/2,(ClientSize.Height-h)/2,w,h);}
    }
    // A visible mouse exit, styled locally so this cover never loads the control panel.
    sealed class WallpaperExitButton : Button {
        bool hover;
        public WallpaperExitButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;Font=new Font("Microsoft YaHei UI",10,FontStyle.Bold);}
        protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.Black);using(var path=new GraphicsPath()){float r=14,w=Width-2,h=Height-2;path.AddArc(1,1,r,r,180,90);path.AddArc(w-r,1,r,r,270,90);path.AddArc(w-r,h-r,r,r,0,90);path.AddArc(1,h-r,r,r,90,90);path.CloseFigure();using(var fill=new SolidBrush(Enabled?(hover?Color.FromArgb(236,243,255):Color.White):Color.FromArgb(233,237,244)))g.FillPath(fill,path);using(var pen=new Pen(Color.FromArgb(207,214,226)))g.DrawPath(pen,path);}
            var ink=Enabled?Color.FromArgb(15,88,255):Color.FromArgb(93,101,117);using(var pen=new Pen(ink,1.8f)){g.DrawLine(pen,18,18,28,28);g.DrawLine(pen,28,18,18,28);}TextRenderer.DrawText(g,Text,Font,new Rectangle(40,2,Width-50,Height-4),ink,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.WordBreak);}
    }
    sealed class WallpaperLaunchOptions {
        public bool Preview,PagedIcons,AutoIcons,IconsOnly;public uint TargetDpi;
        public static WallpaperLaunchOptions Parse(string[] args){
            if(args==null||args.Length<3||args.Length>6||String.IsNullOrWhiteSpace(args[0])||!args[1].StartsWith("Global\\niguang-wallpaper-",StringComparison.Ordinal))throw new ArgumentException("壁纸组件仅由 niguang 服务启动");
            var value=new WallpaperLaunchOptions();bool hasDpi=false;
            for(int i=2;i<args.Length;i++){
                if(args[i]=="--trial"||args[i]=="--uncovered"){if(value.Preview)throw new ArgumentException("重复试运行参数");value.Preview=true;}
                else if(args[i]=="--icons-only"){if(value.IconsOnly)throw new ArgumentException("重复图标参数");value.IconsOnly=true;}
                else if(args[i]=="--paged-icons"){if(value.PagedIcons||value.AutoIcons)throw new ArgumentException("桌面模式参数重复或冲突");value.PagedIcons=true;}
                else if(args[i]=="--auto-icons"){if(value.PagedIcons||value.AutoIcons)throw new ArgumentException("桌面模式参数重复或冲突");value.AutoIcons=true;}
                else if(args[i].StartsWith("--target-dpi=",StringComparison.Ordinal)){uint dpi;if(hasDpi||!UInt32.TryParse(args[i].Substring(13),out dpi)||(dpi<96||dpi>480||dpi%24!=0))throw new ArgumentException("壁纸目标缩放参数无效");hasDpi=true;value.TargetDpi=dpi;}
                else throw new ArgumentException("未知壁纸组件参数");
            }
            if(!hasDpi)throw new ArgumentException("缺少壁纸目标缩放参数");return value;
        }
    }
    static class WallpaperHost {
        static void Log(string message){try{string directory=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"niguang");Directory.CreateDirectory(directory);File.AppendAllText(Path.Combine(directory,"wallpaper.log"),DateTime.Now.ToString("s")+" "+message+Environment.NewLine);}catch{}}
        [STAThread]static int Main(string[] args){try{
            var clock=System.Diagnostics.Stopwatch.StartNew();var launch=WallpaperLaunchOptions.Parse(args);bool preview=launch.Preview;Log(preview?"starting full wallpaper trial":"starting");Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);string virtualName=launch.IconsOnly?Screen.PrimaryScreen.DeviceName:WindowsDesktop.VirtualDeviceName();var layout=new WallpaperLayout(virtualName,WallpaperLayout.ReadDisplays(),launch.IconsOnly);var physical=layout.Physical;Log("independent displays found; targetDpi="+launch.TargetDpi+"; autoIcons="+launch.AutoIcons);
            using(var image=launch.IconsOnly?null:Image.FromFile(args[0]))using(var ready=EventWaitHandle.OpenExisting(args[1],System.Security.AccessControl.EventWaitHandleRights.Modify))using(var desktopRequest=EventWaitHandle.OpenExisting(args[1]+"-desktop",System.Security.AccessControl.EventWaitHandleRights.Synchronize))using(var clientControls=EventWaitHandle.OpenExisting(args[1]+"-client",System.Security.AccessControl.EventWaitHandleRights.Synchronize))using(var forcePages=EventWaitHandle.OpenExisting(args[1]+"-force",System.Security.AccessControl.EventWaitHandleRights.Synchronize))using(var policyRequest=EventWaitHandle.OpenExisting(args[1]+"-policy",System.Security.AccessControl.EventWaitHandleRights.Synchronize))using(var policyReady=EventWaitHandle.OpenExisting(args[1]+"-policy-ready",System.Security.AccessControl.EventWaitHandleRights.Modify))using(var policyError=EventWaitHandle.OpenExisting(args[1]+"-policy-error",System.Security.AccessControl.EventWaitHandleRights.Modify)){
                var windows=launch.IconsOnly?new WallpaperWindow[0]:physical.Select(s=>new WallpaperWindow(image,s.Bounds,preview)).ToArray();bool displayChanged=false;WallpaperShellGuard shell=null;PagedDesktopHost pager=null;string shellError=null;
                try{
                    foreach(var window in windows){window.DisplayLayoutChanged+=(s,e)=>displayChanged=true;window.Show();window.Update();}
                    if(!launch.IconsOnly)shell=new WallpaperShellGuard(windows,physical.Select(p=>p.Bounds).ToArray(),error=>shellError=error);
                    Log("desktop timing: cover_visible_ms="+clock.ElapsedMilliseconds);DesktopIcons.RequireSaved();
                    DesktopIcons.WaitForTarget(launch.TargetDpi,ms=>{Application.DoEvents();if(displayChanged)throw new InvalidOperationException("等待目标缩放时显示布局发生变化");Thread.Sleep(ms);});
                    var targetLayout=new WallpaperLayout(virtualName,WallpaperLayout.ReadDisplays(),launch.IconsOnly);if(displayChanged||!layout.SameGeometry(targetLayout))throw new InvalidOperationException("图标放置前显示布局发生变化");
                    Log("desktop timing: target_geometry_ready_ms="+clock.ElapsedMilliseconds);
                    bool usePages=WallpaperStartup.ChoosePaged(launch.PagedIcons,launch.AutoIcons,()=>DesktopIcons.TryPlaceOnAtDpi(targetLayout.Remote.Work,launch.TargetDpi),()=>DesktopIcons.PlaceOnAtDpi(targetLayout.Remote.Work,launch.TargetDpi));
                    Log("desktop timing: mode_decided_ms="+clock.ElapsedMilliseconds+"; mode="+(usePages?"paged":"native"));
                    if(usePages){pager=new PagedDesktopHost(targetLayout.Remote.Work,DesktopIcons.DesktopSurface(),DesktopIcons.ReadCatalog,DesktopIcons.CatalogImage,DesktopIcons.OpenCatalogItem);Log("paged desktop first frame ready; icons load in background; cumulative_ms="+clock.ElapsedMilliseconds);}
                    if(!launch.IconsOnly)DesktopLayout.MoveWindowsTo(targetLayout.Remote.Work,physical.Select(s=>s.Bounds).ToArray());
                    Application.DoEvents();if(displayChanged || !layout.SameGeometry(new WallpaperLayout(virtualName,WallpaperLayout.ReadDisplays(),launch.IconsOnly)))throw new InvalidOperationException("壁纸准备期间显示布局发生变化，已取消本次远控");ready.Set();Log("ready; cumulative_ms="+clock.ElapsedMilliseconds);
                    var elapsed=System.Diagnostics.Stopwatch.StartNew();bool ending=false;using(var controls=new System.Windows.Forms.Timer{Interval=100})using(var timer=new System.Windows.Forms.Timer{Interval=1000}){controls.Tick+=(s,e)=>{try{if(policyRequest.WaitOne(0)){try{bool pages=WallpaperStartup.ChoosePaged(forcePages.WaitOne(0),!forcePages.WaitOne(0),()=>DesktopIcons.TryPlaceOnAtDpi(layout.Remote.Work,launch.TargetDpi),()=>{});if(pages&&pager==null)pager=new PagedDesktopHost(layout.Remote.Work,DesktopIcons.DesktopSurface(),DesktopIcons.ReadCatalog,DesktopIcons.CatalogImage,DesktopIcons.OpenCatalogItem);else if(!pages&&pager!=null){pager.Dispose();pager=null;}Log("desktop live policy applied; forced="+forcePages.WaitOne(0)+"; mode="+(pages?"paged":"native"));}catch(Exception error){policyError.Set();Log("desktop policy retained: "+error.GetType().Name);}finally{policyReady.Set();}}if(desktopRequest.WaitOne(0)){if(pager!=null)pager.ShowPages();else DesktopLayout.MinimizeApplications(layout.Remote.Work);}}catch(Exception error){Log("desktop controls: "+error.GetType().Name);Application.ExitThread();}};controls.Start();timer.Tick+=(s,e)=>{try{
                        if(WindowsDesktop.Locked()){Application.ExitThread();return;}
                        if(shellError!=null)throw new InvalidOperationException("实体屏任务栏遮挡维护失败："+shellError);
                        var current=new WallpaperLayout(virtualName,WallpaperLayout.ReadDisplays(),launch.IconsOnly);
                        if(!layout.SameGeometry(current))throw new InvalidOperationException("显示布局已改变，撤去壁纸并交由服务恢复实体屏");
                        if(displayChanged){displayChanged=false;foreach(var window in windows)window.Show();}
                        if(shell!=null)shell.Maintain();if(pager!=null)pager.Maintain();
                        if(!launch.IconsOnly && preview && elapsed.Elapsed>=TimeSpan.FromMinutes(3) && !ending){ending=true;System.Threading.Tasks.Task.Run(()=>{try{PipeClient.Send(new Command{Action="deactivate"},false);}catch{}});}
                        int moved=launch.IconsOnly?0:DesktopLayout.MoveWindowsTo(current.Remote.Work,current.Physical.Select(p=>p.Bounds).ToArray());if(moved>0)Log("application windows redirected="+moved);
                    }catch(Exception error){Log("wallpaper guard: "+error.Message);foreach(var window in windows)window.Hide();Application.ExitThread();}};timer.Start();Application.Run();}
                }finally{if(pager!=null)pager.Dispose();if(shell!=null)shell.Dispose();foreach(var window in windows)window.Dispose();}
            }return 0;
        }catch(DesktopIcons.CapacityException e){Log(e.ToString());return 21;}catch(DesktopIcons.DpiNotReadyException e){Log(e.ToString());return 22;}catch(Exception e){Log(e.ToString());return 1;}}
    }
}


