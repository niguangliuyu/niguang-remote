// Private desktop only; the control sender is a fixture and never calls the Agent.
using System;using System.Drawing;using System.IO;using System.Reflection;using System.Threading;using System.Threading.Tasks;using System.Windows.Forms;using Niguang;
class DisplayChoiceUiTests {
 static SynchronizationContext uiContext;
 const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static T Field<T>(object owner,string name){return (T)owner.GetType().GetField(name,Flags).GetValue(owner);}
 static object Call(object owner,string name,params object[] args){return owner.GetType().GetMethod(name,Flags).Invoke(owner,args);}
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
 static void Pump(int ms=60){var until=DateTime.UtcNow.AddMilliseconds(ms);while(DateTime.UtcNow<until){Application.DoEvents();SynchronizationContext.SetSynchronizationContext(uiContext);Thread.Sleep(3);}}
 static void Wait(Launcher form){for(int i=0;i<300;i++){Pump(10);if(!Field<bool>(form,"busy")&&!Field<bool>(form,"polling"))return;}throw new Exception("UI wait timeout");}
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint thread);
 [System.Runtime.InteropServices.DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
 [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]static extern bool GetUserObjectInformationW(IntPtr h,int index,System.Text.StringBuilder text,int bytes,out int needed);
 static void Save(Control control,string path){using(var b=new Bitmap(control.Width,control.Height)){control.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));b.Save(path);}}
 [STAThread]static int Main(string[] args){try{
  var desktop=new System.Text.StringBuilder(256);int needed;GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()),2,desktop,512,out needed);Check(desktop.ToString().StartsWith("niguang-test-"),"Private desktop required");
  Directory.CreateDirectory(args[0]);Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);WindowsFormsSynchronizationContext.AutoInstall=false;uiContext=new WindowsFormsSynchronizationContext();SynchronizationContext.SetSynchronizationContext(uiContext);Control.CheckForIllegalCrossThreadCalls=true;L10n.Select("zh-Hans",false);
  var status=new Status{Ok=true,State="idle",RelayOnline=true,Profile="balanced",DisplayMode=DisplayModes.Tablet,HostEdition=HostEditions.Foundation,OriginalHostAvailable=true,FoundationHostAvailable=true,WallpaperName="sample-landscape.png"};
  int mutations=0;Command last=null;var gate=new ManualResetEventSlim(true);var entered=new ManualResetEventSlim(false);
  using(var form=new Launcher(true)){try{
   typeof(Launcher).GetField("sendControl",Flags).SetValue(form,(Func<Command,bool,Status>)((request,preview)=>{
    Check(preview,"Fixture cannot address real controls");if(request.Action=="status")return status;
    Check(request.Action=="set_physical_screen","Unexpected mutation: "+request.Action);mutations++;last=request;entered.Set();gate.Wait(4000);
    status.BlackScreenOnRemote=request.PhysicalScreenMode=="black";status.WallpaperOnRemote=request.PhysicalScreenMode=="wallpaper"||request.PhysicalScreenMode=="wallpaper-preview";status.WallpaperPreview=request.PhysicalScreenMode=="wallpaper-preview";return status;
   }));form.Show();Wait(form);Field<System.Windows.Forms.Timer>(form,"timer").Stop();
   Call(form,"ChangeUiScale",1f,new Rectangle(0,0,1100,900));Call(form,"ShowPage",1);Pump();var choices=Field<DisplayChoice[]>(form,"physicalChoices");
   string[] modes={"desktop","black","wallpaper","wallpaper-preview"};
   for(int i=0;i<4;i++){choices[i].PerformClick();Wait(form);Check(last.PhysicalScreenMode==modes[i],"Stable wire mode "+i);for(int j=0;j<4;j++)Check(choices[j].Selected==(i==j),"Confirmed selection "+i+"/"+j);}
   gate.Reset();entered.Reset();choices[0].PerformClick();for(int n=0;n<100&&!entered.IsSet;n++)Pump(5);Check(entered.IsSet,"Delayed action entered");Check(choices[3].Selected&&!choices[0].Selected,"Do not claim unconfirmed selection");foreach(var choice in choices)Check(!choice.Enabled,"All choices gated during mutation");int prior=mutations;choices[1].PerformClick();Check(mutations==prior,"Pending action cannot repeat");gate.Set();Wait(form);Check(choices[0].Selected,"Confirmed action updates selection");
   int invalidates=0;foreach(var choice in choices)choice.Invalidated+=(s,e)=>invalidates++;int before=mutations;for(int i=0;i<3;i++){Call(form,"Send","status",null);Wait(form);}Check(invalidates==0&&mutations==before,"Unchanged poll does not flash cards or send mutations");
   status.State="connected";Call(form,"Send","status",null);Wait(form);foreach(var choice in choices)Check(!choice.Enabled,"Live display modes remain gated");Check(Field<CheckBox>(form,"black").Enabled&&Field<CheckBox>(form,"locked").Enabled&&Field<CheckBox>(form,"muteHost").Enabled&&Field<CheckBox>(form,"muteAfter").Enabled,"Four live switches preserved");Check(Field<Button>(form,"audioMixerButton").Enabled,"Mixer preserved");status.State="idle";Call(form,"Send","status",null);Wait(form);
   foreach(int pageIndex in new[]{0,1})foreach(float scale in new[]{1f,1.25f,1.5f})foreach(int width in new[]{880,1100,1440}){
    Call(form,"ShowPage",pageIndex);
    Call(form,"ChangeUiScale",scale,new Rectangle(0,0,(int)(width*scale),(int)(900*scale)));Pump();
    foreach(string code in new[]{"zh-Hans","zh-Hant","en","fr","ja","de","es","ko","pt-BR"}){
     L10n.Select(code,false);Pump(10);
     foreach(var choice in choices){Check(choice.Right<=choice.Parent.ClientSize.Width&&choice.Bottom<=choice.Parent.ClientSize.Height,"Tile containment");var title=TextRenderer.MeasureText(choice.Text,choice.Font,new Size(choice.Width-(int)(78*scale),1000),TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);Check(title.Height<=(int)(40*scale)+1,code+" title overflow "+choice.Text+" width="+width+" height="+title.Height);using(var font=new Font("Microsoft YaHei UI",8.3f*96/72*scale,FontStyle.Regular,GraphicsUnit.Pixel)){var text=TextRenderer.MeasureText(choice.Description,font,new Size(choice.Width-(int)(28*scale),1000),TextFormatFlags.WordBreak|TextFormatFlags.NoPadding);Check(text.Height<=choice.Height-(int)(54*scale)+1,code+" description overflow width="+width+" tile="+choice.Width+" height="+choice.Height+" measured="+text.Height+" unit="+typeof(Launcher).GetProperty("UiScale",Flags).GetValue(form,null)+" text="+choice.Description);}}
     for(int i=0;i<4;i++)for(int j=i+1;j<4;j++)Check(!choices[i].Bounds.IntersectsWith(choices[j].Bounds),"Tiles cannot overlap");
     if(pageIndex==1&&scale==1f&&width==1100&&(code=="zh-Hans"||code=="en"||code=="fr")){var panel=Field<Control>(form,"options");Save(panel,Path.Combine(args[0],"display-"+code+".png"));}
    }
   }
   L10n.Select("zh-Hans",false);Call(form,"ShowPage",1);Call(form,"ChangeUiScale",1f,new Rectangle(0,0,1100,900));var page=Field<Panel[]>(form,"pages")[1];page.AutoScrollPosition=new Point(0,330);Pump();int offset=page.AutoScrollPosition.Y;Call(form,"Send","status",null);Wait(form);Check(page.AutoScrollPosition.Y==offset,"Polling preserves scroll position");Save(form,Path.Combine(args[0],"display-window.png"));form.Close();
  }catch(Exception error){Console.Error.WriteLine("BEFORE DISPOSE: "+error);throw;} }gate.Dispose();entered.Dispose();Console.WriteLine("PASS: four wire modes, confirmed selection, mutation gate, no polling flicker, live switches/mixer, 162 locale/size/DPI combinations, scroll stability; private desktop, fixture sender only");return 0;
 }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
