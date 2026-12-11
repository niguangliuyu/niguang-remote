// Opt-in integration test: temporarily changes the real desktop through the agent.
using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Niguang;
class LauncherDisplayTests {
    static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
    static void Pump(int ms){var until=DateTime.UtcNow.AddMilliseconds(ms);while(DateTime.UtcNow<until){Application.DoEvents();Thread.Sleep(10);}}
    static object Field(Launcher form,string name){return typeof(Launcher).GetField(name,Flags).GetValue(form);}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static Status Real(Command command){var task=Task.Run(()=>PipeClient.Send(command,false));while(!task.IsCompleted)Pump(25);var result=task.Result;Check(result.Ok,result.Message??command.Action);return result;}
    static void Save(Launcher form,string name){using(var bitmap=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".png"));}}
    [STAThread]static int Main(){Status original=null;bool changed=false;Launcher form=null;try{
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        original=Real(new Command{Action="status"});Check(original.State=="idle","Live test requires idle agent");
        using(var preview=new AgentHost(new Settings{OwnerSid=WindowsIdentity.GetCurrent().User.Value},true)){
            preview.Start();form=new Launcher(true);form.Show();Pump(250);float initial=(float)Field(form,"uiScale");Save(form,"live-before");
            changed=true;Real(new Command{Action="set_runtime_preferences",BlackScreenOnRemote=false,LockOnEnd=false});
            Real(new Command{Action="activate_mobile",MobileWidth=1280,MobileHeight=608});Pump(1200);
            float mobile=(float)Field(form,"uiScale");Check(Math.Abs(mobile-1f)<.01f,"Actual mobile desktop must use 100% DPI");
            var nav=((Button[])Field(form,"navigation"))[0];Check(Math.Abs(nav.Font.Size-10.7f*96f/72f)<.1f,"Actual mobile font scale");Save(form,"live-mobile");
            var page=((Panel[])Field(form,"pages"))[0];page.AutoScrollPosition=new Point(0,220);Pump(100);int offset=page.AutoScrollPosition.Y;Check(offset<-50,"Live mobile scroll range");Pump(4500);Check(page.AutoScrollPosition.Y==offset,"Actual mobile timer keeps scroll position");Save(form,"live-mobile-scroll");
            Real(new Command{Action="deactivate"});Pump(1200);float restored=(float)Field(form,"uiScale");Check(Math.Abs(restored-initial)<.01f,"Actual desktop DPI restored");Check(Math.Abs(nav.Font.Size-10.7f*96f/72f*initial)<.1f,"Restored font scale");
            Save(form,"live-restored");Console.WriteLine("PASS: real desktop DPI "+initial+" -> "+mobile+" -> "+restored+", fonts and scrolling preserved");
            form.Dispose();form=null;
        }return 0;
    }catch(Exception e){Console.Error.WriteLine(e.Message);Console.Error.WriteLine(e.StackTrace);return 1;}
    finally{if(changed){try{Real(new Command{Action="set_runtime_preferences",BlackScreenOnRemote=false,LockOnEnd=false});Real(new Command{Action="deactivate"});Real(new Command{Action="set_runtime_preferences",BlackScreenOnRemote=original.BlackScreenOnRemote,LockOnEnd=original.LockOnEnd});}catch(Exception e){Console.Error.WriteLine("CLEANUP: "+e.Message);}}if(form!=null)form.Dispose();}}
}
