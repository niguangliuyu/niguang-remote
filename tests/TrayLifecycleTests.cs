using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Niguang;
static class TrayLifecycleTests {
    static T Field<T>(Launcher form,string name){return (T)typeof(Launcher).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);}
    static void Check(bool condition,string message){if(!condition)throw new Exception(message);}
    [STAThread] static int Main(string[] args){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        string before=PipeClient.Send(new Command{Action="status"},false).State;
        var form=new Launcher(false){ShowInTaskbar=false,Opacity=0};int step=0;Exception error=null;var timer=new Timer{Interval=1200};
        timer.Tick+=(s,e)=>{try{
            if(step==0){Check(Field<NotifyIcon>(form,"tray").Visible,"Actual tray icon must be visible");form.Close();Check(!form.IsDisposed && !form.Visible,"Closing the panel must hide it instead of exiting");typeof(Launcher).GetMethod("ShowPanel",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,null);Check(form.Visible && form.ShowInTaskbar,"Tray restore must show the panel");step++;}
            else {var exit=Field<ToolStripMenuItem>(form,"trayExit");if(!exit.Enabled)return;exit.PerformClick();Check(form.IsDisposed,"Exit panel must dispose the GUI");timer.Stop();}
        }catch(Exception ex){error=ex;timer.Stop();typeof(Launcher).GetField("exitPanel",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(form,true);form.Close();}};
        form.Shown+=(s,e)=>timer.Start();Application.Run(form);timer.Dispose();
        string after=PipeClient.Send(new Command{Action="status"},false).State;
        if(before!=after)error=new Exception("Closing or exiting the GUI changed remote-control state");
        File.WriteAllText(args[0],Json.Write(new {ok=error==null,before=before,after=after,error=error==null?null:error.Message}));return error==null?0:1;
    }
}
