// Uses only synthetic layouts and windows on a private Win32 desktop.
// Never switches the input desktop, changes display topology or calls the Agent.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Niguang;
class WallpaperSafetyTests {
    static int trialExits;
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateDesktopW(string name,IntPtr device,IntPtr mode,uint flags,uint access,IntPtr security);
    [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint thread);
    [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetUserObjectInformationW(IntPtr handle,int index,StringBuilder name,int bytes,out int needed);
    [DllImport("user32.dll")]static extern bool CloseDesktop(IntPtr desktop);
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Startup{public int cb;public string reserved,desktop,title;public uint x,y,xSize,ySize,xChars,yChars,fill,flags;public short show,cbReserved;public IntPtr reserved2,input,output,error;}
    [StructLayout(LayoutKind.Sequential)]struct ProcessInfo{public IntPtr process,thread;public uint pid,tid;}
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateProcessW(string app,StringBuilder command,IntPtr processSecurity,IntPtr threadSecurity,bool inherit,uint flags,IntPtr env,string cwd,ref Startup startup,out ProcessInfo info);
    [DllImport("kernel32.dll")]static extern uint WaitForSingleObject(IntPtr handle,uint timeout);
    [DllImport("kernel32.dll")]static extern bool GetExitCodeProcess(IntPtr process,out uint code);
    [DllImport("kernel32.dll")]static extern bool TerminateProcess(IntPtr process,uint code);
    [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
    [DllImport("user32.dll")]static extern IntPtr SendMessageW(IntPtr window,uint message,IntPtr w,IntPtr l);
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr window,IntPtr after,int x,int y,int w,int h,uint flags);
    [DllImport("user32.dll")]static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr window);
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static void Pump(int ms){var watch=Stopwatch.StartNew();while(watch.ElapsedMilliseconds<ms){Application.DoEvents();Thread.Sleep(10);}}
    static WallpaperDisplay Display(string name,Rectangle bounds,bool primary){return new WallpaperDisplay{Name=name,Bounds=bounds,Work=bounds,Primary=primary};}
    static WallpaperLayout Layout(Rectangle panel,Rectangle remote){return new WallpaperLayout("remote",new[]{Display("remote",remote,true),Display("panel",panel,false)});}
    static void Reject(Action create,string message){try{create();}catch(InvalidOperationException){return;}throw new Exception(message);}
    static string DesktopName(){int needed;var name=new StringBuilder(256);Check(GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()),2,name,512,out needed),"desktop name");return name.ToString();}
    static int Fixture(string expected,string folder,string mode){
        Check(DesktopName()==expected && expected.StartsWith("niguang-test-"),"fixture must stay on isolated desktop");
        using(var form=new Form{Text="Wallpaper test fixture",StartPosition=FormStartPosition.Manual,FormBorderStyle=mode=="frameless"?FormBorderStyle.None:FormBorderStyle.Sizable}){
            form.Show();var bounds=Screen.PrimaryScreen.Bounds;SetWindowPos(form.Handle,IntPtr.Zero,mode=="taskbar"?bounds.Left:bounds.Left-820,mode=="taskbar"?bounds.Bottom-48:bounds.Top+80,600,mode=="taskbar"?48:360,0x14);
            if(mode=="taskbar")form.TopMost=true;
            if(mode=="minimized")form.WindowState=FormWindowState.Minimized;
            File.WriteAllText(Path.Combine(folder,"ready"),form.Handle.ToInt64().ToString());
            var lifetime=Stopwatch.StartNew();using(var timer=new System.Windows.Forms.Timer{Interval=30}){timer.Tick+=(s,e)=>{if(lifetime.Elapsed.TotalSeconds>20){form.Close();return;}string command=Path.Combine(folder,"command");if(!File.Exists(command))return;string text=File.ReadAllText(command);File.Delete(command);if(text=="restore")form.WindowState=FormWindowState.Normal;else if(text=="maximize")form.WindowState=FormWindowState.Maximized;else if(text=="raise")SetWindowPos(form.Handle,new IntPtr(-1),0,0,0,0,0x13);else if(text=="close")form.Close();File.WriteAllText(Path.Combine(folder,"ack"),text);};timer.Start();Application.Run(form);}
        }return 0;
    }
    static void WaitFile(string path){var watch=Stopwatch.StartNew();while(!File.Exists(path) && watch.ElapsedMilliseconds<5000)Pump(20);Check(File.Exists(path),"fixture timeout");}
    static void Tell(string folder,string command){string ack=Path.Combine(folder,"ack");if(File.Exists(ack))File.Delete(ack);File.WriteAllText(Path.Combine(folder,"command"),command);WaitFile(ack);Pump(100);}
    [STAThread]static int Main(string[] args){try{
        if(args.Length==4 && args[0]=="fixture")return Fixture(args[1],args[2],args[3]);
        if(args.Length==3 && args[0]=="isolated"){
            using(var writer=new StreamWriter(args[2])){writer.AutoFlush=true;Console.SetOut(writer);Console.SetError(writer);try{string actual=DesktopName();Check(args[1]=="guarded"&&actual.StartsWith("niguang-test-"),"isolated worker desktop");VisualTests(actual);return 0;}catch(Exception error){writer.WriteLine(error);return 1;}}
        }
        var iconsOnly=WallpaperLaunchOptions.Parse(new[]{"unused","Global\\niguang-wallpaper-fixture","--icons-only","--auto-icons","--target-dpi=144"});Check(iconsOnly.IconsOnly&&iconsOnly.AutoIcons,"icons-only uses the same automatic grid policy");
        var solo=new WallpaperLayout("solo",new[]{Display("solo",new Rectangle(0,0,1280,608),true)},true);Check(solo.Physical.Length==0&&solo.Remote.Work.Width==1280,"black/clone mode needs no physical wallpaper cover");
        var phone=WallpaperLaunchOptions.Parse(new[]{"image.jpg","Global\\niguang-wallpaper-fixture","--target-dpi=96"});Check(phone.TargetDpi==96&&!phone.Preview,"phone target DPI launch contract");
        var automatic=WallpaperLaunchOptions.Parse(new[]{"image.jpg","Global\\niguang-wallpaper-fixture","--auto-icons","--target-dpi=96"});Check(automatic.AutoIcons&&!automatic.PagedIcons,"automatic desktop argument accepted");bool conflict=false;try{WallpaperLaunchOptions.Parse(new[]{"image.jpg","Global\\niguang-wallpaper-fixture","--target-dpi=96","--auto-icons","--paged-icons"});}catch(ArgumentException){conflict=true;}Check(conflict,"conflicting desktop flags rejected");
        var paged=WallpaperLaunchOptions.Parse(new[]{"image.jpg","Global\\niguang-wallpaper-fixture","--trial","--paged-icons","--target-dpi=96"});Check(paged.PagedIcons&&paged.Preview&&paged.TargetDpi==96,"paged trial keeps fixed DPI launch contract");bool duplicatePaged=false;try{WallpaperLaunchOptions.Parse(new[]{"image.jpg","Global\\niguang-wallpaper-fixture","--target-dpi=96","--paged-icons","--paged-icons"});}catch(ArgumentException){duplicatePaged=true;}Check(duplicatePaged,"duplicate paging flag rejected");Check(!phone.PagedIcons,"native mode remains available without paging flag");
        var tablet=WallpaperLaunchOptions.Parse(new[]{"image.jpg","Global\\niguang-wallpaper-fixture","--uncovered","--target-dpi=120"});Check(tablet.TargetDpi==120&&tablet.Preview,"tablet trial target DPI launch contract");
        foreach(var arguments in new[]{new[]{"image.jpg","Global\\niguang-wallpaper-fixture"},new[]{"image.jpg","Global\\niguang-wallpaper-fixture","--target-dpi=145"},new[]{"image.jpg","Global\\niguang-wallpaper-fixture","--target-dpi=96","--target-dpi=120"}}){bool rejected=false;try{WallpaperLaunchOptions.Parse(arguments);}catch(ArgumentException){rejected=true;}Check(rejected,"missing, unsupported or duplicated target DPI must be rejected");}
        var remote=new Rectangle(0,0,1600,1000);var panel=new Rectangle(-2560,0,2560,1600);var layout=Layout(panel,remote);
        Check(layout.SameGeometry(Layout(panel,remote)),"stable layout");
        Check(!layout.SameGeometry(Layout(new Rectangle(-1920,0,1920,1080),remote)),"physical resolution change detected");
        Check(!layout.SameGeometry(Layout(panel,new Rectangle(0,0,1280,800))),"capture resolution change detected");
        Reject(()=>Layout(new Rectangle(0,0,2560,1600),remote),"mirrored/overlapping layout rejected");
        Reject(()=>Layout(panel,new Rectangle(20,0,1600,1000)),"non-origin virtual display rejected");
        Reject(()=>new WallpaperLayout("missing",new[]{Display("remote",remote,true),Display("panel",panel,false)}),"missing virtual display rejected");
        Reject(()=>new WallpaperLayout("remote",new[]{Display("remote",remote,true)}),"missing physical display rejected");
        Reject(()=>new WallpaperLayout("remote",new[]{Display("remote",remote,true),Display("remote",panel,false)}),"duplicate display rejected");
        var monitor=new Rectangle(-2560,0,2560,1600);var work=new Rectangle(-2500,48,2500,1552);var placed=new Rectangle(-2200,100,600,360);
        var screen=DesktopLayout.PlacementCoordinates(placed,monitor,work,true);
        Check(screen==new Rectangle(-2140,148,600,360),"left/top taskbar workspace conversion");
        Check(DesktopLayout.PlacementCoordinates(screen,monitor,work,false)==placed,"placement roundtrip preserves restored bounds");
        Check(WallpaperShellGuard.Matches("Shell_SecondaryTrayWnd",panel,new[]{panel}),"physical secondary taskbar covered");
        Check(!WallpaperShellGuard.Matches("Shell_TrayWnd",remote,new[]{panel}),"remote taskbar untouched");
        Check(!WallpaperShellGuard.Matches("ordinary-window",panel,new[]{panel}),"ordinary window is not classified as taskbar");
        Console.WriteLine("PASS: synthetic topology, hotplug detection and minimized workspace coordinates");
        string report=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"isolated-results.txt");var worker=new GuardedTestProcess();uint code;bool done;
        try{worker.Start(Application.ExecutablePath,new[]{"isolated","guarded",report},AppDomain.CurrentDomain.BaseDirectory,Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"isolated-worker.log"));done=worker.Wait(45000,out code);}finally{worker.Dispose();}
        Check(worker.CleanupVerified,"all worker descendants cleaned");if(File.Exists(report))Console.Write(File.ReadAllText(report));Check(done&&code==0,"isolated worker failed or timed out");return 0;
    }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
    static void VisualTests(string name){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        using(var image=new Bitmap(64,32)){using(var g=Graphics.FromImage(image))g.Clear(Color.CornflowerBlue);
            foreach(bool preview in new[]{false,true})using(var form=new WallpaperWindow(image,new Rectangle(0,0,640,360),preview)){
                Check(form.HideClientPointer==!preview,"cursor hiding belongs only to formal wallpaper");
                Check(preview?form.Controls.Count==2:form.Controls.Count==0,"formal wallpaper has no exit or hint controls; trial keeps both");
                form.Show();Pump(40);using(var bitmap=new Bitmap(640,360))using(var graphics=Graphics.FromImage(bitmap)){typeof(WallpaperWindow).GetMethod("OnPaint",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(form,new object[]{new PaintEventArgs(graphics,new Rectangle(0,0,640,360))});Check(bitmap.GetPixel(320,100).B>150,"both modes render full wallpaper");}
                bool changed=false;form.DisplayLayoutChanged+=(s,e)=>changed=true;SendMessageW(form.Handle,0x007e,IntPtr.Zero,IntPtr.Zero);Check(changed && !form.Visible,"display-change withdraws cover immediately");
            }
        }
        using(var image=new Bitmap(64,32))using(var form=new WallpaperWindow(image,new Rectangle(0,0,640,360),true,()=>{System.Threading.Interlocked.Increment(ref trialExits);return new Status{Ok=true};})){
            form.Show();Pump(30);Button exit=null;foreach(Control child in form.Controls)if(child is Button)exit=(Button)child;
            Check(exit!=null&&exit.Visible&&exit.Text==L10n.T("退出试运行"),"obvious trial exit");Check(trialExits==0,"showing trial must not end remote session");
            exit.PerformClick();exit.PerformClick();for(int i=0;i<100&&trialExits==0;i++)Pump(10);Check(trialExits==1&&!exit.Enabled,"one exit request; duplicate click gated");
        }
        foreach(string code in new[]{"zh-Hans","zh-Hant","en","fr","ja","de","es","ko","pt-BR"}){
            L10n.Select(code,false);using(var image=new Bitmap(64,32))using(var form=new WallpaperWindow(image,new Rectangle(0,0,800,450),true,()=>new Status{Ok=true})){
                form.Show();Pump(10);foreach(Control child in form.Controls){Check(form.ClientRectangle.Contains(child.Bounds),"trial controls within screen: "+code);var measured=TextRenderer.MeasureText(child.Text,child.Font,new Size(child.Width-(child is Button?50:0),1000),TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);Check(measured.Height<=child.Height-4,"trial text fits: "+code+" "+child.Text);}
                if(code=="zh-Hans")using(var screenshot=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(screenshot,new Rectangle(Point.Empty,screenshot.Size));screenshot.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"trial-ui.png"));}
            }
        }L10n.Select("zh-Hans",false);
        Console.WriteLine("PASS: full wallpaper and trial, display-change withdrawal on isolated desktop");
        var boundsNow=Screen.PrimaryScreen.Bounds;var covered=new[]{new Rectangle(boundsNow.Left-1000,boundsNow.Top,1000,boundsNow.Height)};
        foreach(string mode in new[]{"normal","frameless","minimized"}){
            string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fixture-"+mode);Directory.CreateDirectory(folder);
            using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"fixture "+name+" \""+folder+"\" "+mode){UseShellExecute=false,CreateNoWindow=true})){
                try{WaitFile(Path.Combine(folder,"ready"));Check(DesktopLayout.MoveWindowsTo(Screen.PrimaryScreen.WorkingArea,covered,child.Id)==1,"window moves to capture area: "+mode);Pump(180);if(mode=="minimized"){
                        // Some applications retain their own restore rectangle.
                        // A restore may override Windows' updated placement; the
                        // existing patrol must route it once, then remain stable.
                        Tell(folder,"restore");DesktopLayout.MoveWindowsTo(Screen.PrimaryScreen.WorkingArea,covered,child.Id);Pump(180);
                    }
                    Check(DesktopLayout.MoveWindowsTo(Screen.PrimaryScreen.WorkingArea,covered,child.Id)==0,"restored window no longer needs moving: "+mode);Tell(folder,"maximize");
                    for(int n=0;n<8;n++){Check(DesktopLayout.MoveWindowsTo(Screen.PrimaryScreen.WorkingArea,covered,child.Id)==0,"no maximized relocation loop: "+mode);Pump(30);}
                    var appHandle=new IntPtr(Int64.Parse(File.ReadAllText(Path.Combine(folder,"ready"))));
                    Check(DesktopLayout.MinimizeApplications(new Rectangle(boundsNow.Right+100,0,200,200),child.Id)==0,"desktop action excludes other workspaces");
                    Check(!IsIconic(appHandle),"excluded app remains visible");
                    Check(DesktopLayout.MinimizeApplications(Screen.PrimaryScreen.WorkingArea,child.Id)==1,"desktop action minimizes capture application: "+mode);Pump(160);
                    Check(IsIconic(appHandle),"capture application minimized");
                    Check(DesktopLayout.MinimizeApplications(Screen.PrimaryScreen.WorkingArea,child.Id)==0,"desktop action skips already minimized app");
                    var toggler=new DesktopWindowController(new NativeDesktopWindows(()=>Screen.PrimaryScreen.WorkingArea,child.Id));
                    Check(toggler.State().Mode=="windows","native manual minimized state");toggler.Apply("windows");Pump(180);Check(!IsIconic(appHandle),"native manually minimized app restored");
                    Tell(folder,"maximize");Check(toggler.State().Mode=="desktop","native visible app state");toggler.Apply("desktop");Pump(180);Check(IsIconic(appHandle)&&toggler.State().Mode=="windows","native all windows hidden");
                    toggler.Apply("windows");Pump(180);Check(!IsIconic(appHandle)&&IsZoomed(appHandle),"native maximized state restored");
                    Tell(folder,"close");Check(child.WaitForExit(3000) && child.ExitCode==0,"fixture exit");
                }finally{if(!child.HasExited){child.Kill();child.WaitForExit(3000);}}
            }
        }
        Console.WriteLine("PASS: actual normal/frameless/minimized restoration and stable maximization on isolated desktop");
        string shellFolder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"fixture-taskbar");Directory.CreateDirectory(shellFolder);
        using(var coverImage=new Bitmap(32,32))using(var cover=new WallpaperWindow(coverImage,boundsNow)){
            cover.Show();Pump(30);
            using(var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"fixture "+name+" \""+shellFolder+"\" taskbar"){UseShellExecute=false,CreateNoWindow=true})){
                try{WaitFile(Path.Combine(shellFolder,"ready"));var shellHandle=new IntPtr(Int64.Parse(File.ReadAllText(Path.Combine(shellFolder,"ready"))));string failure=null;
                    using(var guard=new WallpaperShellGuard(new[]{cover},new[]{boundsNow},error=>failure=error,window=>window==shellHandle)){
                        int initial=guard.Corrections;Check(initial>0,"initial raised taskbar is covered");
                        Tell(shellFolder,"raise");Pump(160);Check(failure==null && guard.Corrections>initial,"WinEvent taskbar raise is covered without activation");
                        int settled=guard.Corrections;for(int n=0;n<8;n++){guard.Maintain();Pump(20);}Check(guard.Corrections==settled,"steady taskbar does not trigger a z-order loop");
                    }
                    Tell(shellFolder,"close");Check(child.WaitForExit(3000) && child.ExitCode==0,"taskbar fixture exit");
                }finally{if(!child.HasExited){child.Kill();child.WaitForExit(3000);}}
            }
        }
        Console.WriteLine("PASS: real cross-process topmost-window events, physical-only classification, stable cover z-order");
    }
}
