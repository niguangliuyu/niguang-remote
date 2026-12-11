using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Niguang;
class PairingUiTests {
 static void Check(bool ok,string m){if(!ok)throw new Exception(m);}static void Pump(int ms){var end=DateTime.UtcNow.AddMilliseconds(ms);while(DateTime.UtcNow<end){Application.DoEvents();Thread.Sleep(10);}}
 static T Field<T>(object o,string name){return (T)o.GetType().GetField(name,BindingFlags.NonPublic|BindingFlags.Instance).GetValue(o);}
 [STAThread]static int Main(string[] args){
  if(args.Length==0){string folder=AppDomain.CurrentDomain.BaseDirectory;using(var worker=new GuardedTestProcess()){uint code;worker.Start(Application.ExecutablePath,new[]{"worker"},folder,Path.Combine(folder,"pairing-ui.log"));Check(worker.Wait(30000,out code)&&code==0,"hidden desktop worker failed");worker.Dispose();Check(worker.CleanupVerified,"worker cleaned up");}Console.WriteLine("PASS: pairing UI hidden desktop layout, selection, PIN gating and one-submit; no real API or screen changes");return 0;}
  Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
  foreach(string language in new[]{"zh-Hans","en","fr","ja"}){
   L10n.Select(language,false);int submits=0;bool many=false;
   using(var form=new SunshinePairingDialog("foundation",command=>{Check(command.Action=="host_pairings"||command.Action=="host_pair_pin","restricted dialog command");if(command.Action=="host_pair_pin"){Check(command.HostPin=="0123"&&command.HostPairingId=="phone","selected PIN payload");submits++;return Task.FromResult(new Status{Ok=true});}return Task.FromResult(new Status{Ok=true,HostPairings=many?new[]{new HostPairingRequest{Id="phone",Name="Android"},new HostPairingRequest{Id="tablet",Name="Tablet"}}:new[]{new HostPairingRequest{Id="phone",Name="Android"}}});})){
    form.Show();Pump(50);var pin=Field<TextBox>(form,"pin");var submit=Field<UiButton>(form,"submit");var refresh=Field<UiButton>(form,"refresh");var pending=Field<ComboBox>(form,"pending");
    Check(!submit.Enabled&&submits==0,"opening cannot submit");pin.Text="123";Check(!submit.Enabled,"three-digit input blocked");pin.Text="0123";Check(submit.Enabled,"four digits plus explicit pending request enables");
    Check(form.ClientRectangle.Contains(submit.Parent.Parent.Bounds),"footer stays in viewport");Check(!Field<Label>(form,"feedback").Bounds.IntersectsWith(submit.Parent.Parent.Bounds),"feedback does not overlap footer");
    using(var screenshot=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(screenshot,new Rectangle(Point.Empty,screenshot.Size));screenshot.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"pairing-"+language+".png"));}
    submit.PerformClick();Pump(20);Check(submits==1&&pin.Text==""&&!submit.Enabled,"single submit clears PIN and disables");many=true;refresh.PerformClick();Pump(20);Check(pending.SelectedIndex==-1,"multiple requests require manual selection");form.Close();
   }
  }return 0;
 }
}
