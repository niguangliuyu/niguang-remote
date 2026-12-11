using System;using System.IO;using System.Drawing;using System.Threading;using System.Threading.Tasks;using System.Windows.Forms;using System.Runtime.InteropServices;using Niguang;
class ReconnectUiTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static void Pump(int ms=100){var stop=DateTime.UtcNow.AddMilliseconds(ms);while(DateTime.UtcNow<stop){Application.DoEvents();Thread.Sleep(5);}}
 [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint id);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetUserObjectInformationW(IntPtr h,int index,System.Text.StringBuilder text,int bytes,out int required);
 [STAThread]static int Main(string[] args){try{int required;var name=new System.Text.StringBuilder(256);GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()),2,name,512,out required);Check(name.ToString().StartsWith("niguang-test-"),"native notice tests require a private desktop");Directory.CreateDirectory(args[0]);Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);int clicks=0;var completion=new TaskCompletionSource<bool>();
  using(var notice=new ReconnectNotice(()=>{clicks++;return completion.Task;})){
   var foreground=GetForegroundWindow();var waiting=new Status{State="reconnect",ReconnectRemaining=58};
   foreach(string code in new[]{"zh-Hans","zh-Hant","en","fr","ja","de","es","ko","pt-BR"}){L10n.Select(code,false);notice.UpdateStatus(waiting,false,false);Pump();Check(notice.Visible&&notice.EndButton.Enabled,"waiting notice/action visible");Check(GetForegroundWindow()==foreground,"notice cannot steal foreground focus");foreach(string field in new[]{"reconnectHeading","reconnectExplanation"}){var text=(Label)notice.Controls[field];Size measured=TextRenderer.MeasureText(text.Text,text.Font,new Size(text.Width,1000),TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);Check(measured.Height<=text.Height,code+" notice text overflow: "+field);}Check(notice.EndButton.Bottom<notice.ClientSize.Height,"action stays inside notice");using(var bitmap=new Bitmap(notice.Width,notice.Height)){notice.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(args[0],"reconnect-"+code+".png"));}}
   notice.UpdateStatus(new Status{State="reconnect",ReconnectRemaining=1},false,false);Pump(1200);notice.EndButton.PerformClick();Check(notice.SecondsLeft==0&&!notice.EndButton.Enabled&&clicks==0,"countdown cannot issue an automatic end command: left="+notice.SecondsLeft+", enabled="+notice.EndButton.Enabled+", clicks="+clicks);
   notice.UpdateStatus(waiting,true,false);Check(!notice.EndButton.Enabled,"unknown outcome prevents duplicate commands");notice.UpdateStatus(waiting,false,false);notice.EndButton.PerformClick();Pump();Check(clicks==1&&!notice.EndButton.Enabled,"single click waits for confirmation");completion.SetResult(true);Pump();notice.UpdateStatus(new Status{State="connected"},false,false);Check(!notice.Visible,"reconnected notice disappears");notice.UpdateStatus(waiting,false,false);notice.UpdateStatus(new Status{State="idle"},false,false);Check(!notice.Visible,"finished notice disappears");
  }
  Console.WriteLine("PASS: 9-language notice geometry, no focus theft, local countdown/no auto command, pending/unknown states and hide after reconnect/end; private desktop only");return 0;
 }catch(Exception error){Console.Error.WriteLine(error);return 1;}}
}
