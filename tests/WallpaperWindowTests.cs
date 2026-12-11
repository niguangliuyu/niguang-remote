// Tests real topology without showing a wallpaper/cover window.
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using Niguang;
class WallpaperWindowTests {
    static void Pump(int ms){var until=DateTime.UtcNow.AddMilliseconds(ms);while(DateTime.UtcNow<until){Application.DoEvents();Thread.Sleep(15);}}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static int Fixture(string mode,string report){using(var form=new Form{Text="niguang test fixture "+mode,StartPosition=FormStartPosition.Manual,Bounds=new Rectangle(-2460,100,600,360),FormBorderStyle=mode=="frameless"?FormBorderStyle.None:FormBorderStyle.Sizable}){
        var button=new Button{Text="Test interaction",Dock=DockStyle.Fill};int clicks=0;button.Click+=(s,e)=>clicks++;form.Controls.Add(button);form.Shown+=(s,e)=>{if(mode=="minimized")form.WindowState=FormWindowState.Minimized;};using(var timer=new System.Windows.Forms.Timer{Interval=80}){timer.Tick+=(s,e)=>{try{string command=report+".command";if(File.Exists(command)){string value=File.ReadAllText(command);File.Delete(command);if(value=="restore")form.WindowState=FormWindowState.Normal;else if(value=="maximize")form.WindowState=FormWindowState.Maximized;else if(value=="click")button.PerformClick();else if(value=="close")form.Close();}File.WriteAllText(report,Json.Write(new{X=form.Bounds.X,Y=form.Bounds.Y,W=form.Width,H=form.Height,Minimized=form.WindowState==FormWindowState.Minimized,Clicks=clicks}));}catch{}};timer.Start();Application.Run(form);}}return 0;}
    class Report{public int X{get;set;}public int Y{get;set;}public int W{get;set;}public int H{get;set;}public int Clicks{get;set;}public bool Minimized{get;set;}}
    static Report Read(string path){for(int n=0;n<40;n++){try{return Json.Read<Report>(File.ReadAllText(path));}catch{Pump(50);}}throw new Exception("Fixture report timeout");}
    static void Helper(string verb){string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"DisplayLab.exe");using(var child=Process.Start(new ProcessStartInfo(path,verb+" balanced"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true})){while(!child.HasExited)Pump(30);if(child.ExitCode!=0)throw new Exception(child.StandardError.ReadToEnd());}}
    [STAThread]static int Main(string[] args){Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);if(args.Length==3 && args[0]=="fixture")return Fixture(args[1],args[2]);var children=new System.Collections.Generic.List<Process>();string folder=AppDomain.CurrentDomain.BaseDirectory;bool changed=false;try{
        Check(PipeClient.Send(new Command{Action="status"},false).State=="idle","Agent must be idle");changed=true;Helper("prepare-wallpaper");string virtualName=WindowsDesktop.VirtualDeviceName();var remote=Screen.AllScreens.Single(s=>s.DeviceName==virtualName);Check(remote.Primary,"Virtual display must be the actual GDI primary");Check(remote.Bounds.Location==Point.Empty,"Virtual primary origin");var physical=Screen.AllScreens.Where(s=>s.DeviceName!=virtualName).Select(s=>s.Bounds).ToArray();
        foreach(string mode in new[]{"normal","frameless","minimized","new-window"}){
            string report=Path.Combine(folder,"fixture-"+mode+".json");if(File.Exists(report))File.Delete(report);var child=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"fixture "+mode+" \""+report+"\""){UseShellExecute=false});children.Add(child);Pump(400);Read(report);DesktopLayout.MoveWindowsTo(remote.WorkingArea,physical,child.Id);Pump(300);if(mode=="minimized"){File.WriteAllText(report+".command","restore");Pump(400);DesktopLayout.MoveWindowsTo(remote.WorkingArea,physical,child.Id);Pump(300);}var actual=Read(report);Check(!actual.Minimized && remote.Bounds.Contains(new Point(actual.X+actual.W/2,actual.Y+actual.H/2)),"Fixture must open on remote display: "+mode);File.WriteAllText(report+".command","click");Pump(200);Check(Read(report).Clicks>0,"Fixture interaction: "+mode);Console.WriteLine("PASS: "+mode+" restored/moved to virtual screen and interactive");File.WriteAllText(report+".command","maximize");Pump(300);for(int i=0;i<6;i++){Check(DesktopLayout.MoveWindowsTo(remote.WorkingArea,physical,child.Id)==0,"Maximized remote window must not be repositioned repeatedly");Pump(100);}Console.WriteLine("PASS: "+mode+" maximized state remains stable without relocation loop");
        }Console.WriteLine("PASS: independent wallpaper topology tested without cover");return 0;
    }catch(Exception e){Console.Error.WriteLine(e);return 1;}finally{foreach(var p in children){try{if(!p.HasExited)p.Kill();p.WaitForExit(3000);p.Dispose();}catch{}}if(changed){string snapshot=Path.Combine(folder,"display-snapshot.json");int scale=File.Exists(snapshot)?Json.Read<DisplaySnapshot>(File.ReadAllText(snapshot)).PhysicalScalePercent??150:150;Helper("restore-only");WindowsDesktop.SetScale(scale,false,true);foreach(string name in new[]{"display-snapshot.json","live-bright-display.json"}){string path=Path.Combine(folder,name);if(File.Exists(path))File.Delete(path);}}}}
}


