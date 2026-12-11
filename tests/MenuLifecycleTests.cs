using System;using System.Reflection;using System.Security.Principal;using System.Threading;using System.Windows.Forms;using Niguang;
class MenuLifecycleTests {
    static SynchronizationContext uiContext;
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Field(object owner,string name){return owner.GetType().GetField(name,Private).GetValue(owner);}
    static void Pump(int ms){var until=DateTime.UtcNow.AddMilliseconds(ms);while(DateTime.UtcNow<until){Application.DoEvents();SynchronizationContext.SetSynchronizationContext(uiContext);Thread.Sleep(5);}}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    static void Wait(Launcher form){for(int i=0;i<600;i++){Pump(5);if(!(bool)Field(form,"busy"))return;}throw new Exception("UI command timeout");}
    static void Key(ContextMenuStrip menu,Keys key){typeof(ContextMenuStrip).GetMethod("ProcessDialogKey",Private).Invoke(menu,new object[]{key});Pump(15);}
    static void OpenPicker(ProfilePicker picker){typeof(ProfilePicker).GetMethod("OnClick",Private).Invoke(picker,new object[]{EventArgs.Empty});Pump(10);}
    [STAThread]static int Main(){try{Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);WindowsFormsSynchronizationContext.AutoInstall=false;uiContext=new WindowsFormsSynchronizationContext();SynchronizationContext.SetSynchronizationContext(uiContext);
        using(var host=new AgentHost(new Settings{OwnerSid=WindowsIdentity.GetCurrent().User.Value},true)){host.Start();
            for(int restart=0;restart<3;restart++)using(var form=new Launcher(true)){
                form.Show();Wait(form);var choices=(DisplayChoice[])Field(form,"physicalChoices");var picker=(ProfilePicker)Field(form,"profiles");var pickerMenu=(ContextMenuStrip)Field(picker,"menu");
                for(int i=0;i<24;i++){
                    int selected=i%4;choices[selected].PerformClick();Wait(form);Check(choices[selected].Selected,"display choice confirmation");
                    var status=PipeClient.Send(new Command{Action="status"},true);Check(status.BlackScreenOnRemote==(selected==1) && status.WallpaperOnRemote==(selected>=2) && status.WallpaperPreview==(selected==3),"physical menu selection reaches agent");
                    OpenPicker(picker);Check(pickerMenu.Visible,"profile popup opens");int profile=i%picker.Items.Count;pickerMenu.Items[profile].Select();Key(pickerMenu,Keys.Enter);Check(picker.SelectedIndex==profile && !pickerMenu.IsDisposed,"profile popup selection remains usable");
                    OpenPicker(picker);Key(pickerMenu,Keys.Escape);
                    Check(!choices[selected].IsDisposed,"choice remains usable");
                }
                OpenPicker(picker);form.Dispose();Pump(20);Check(choices[0].IsDisposed && pickerMenu.IsDisposed,"owner disposal releases cards and open profile popup");
            }
        }
        Console.WriteLine("PASS: 72 display card selections, profile selections, Escape, open-menu disposal and 3 panel restarts; real service untouched");return 0;
    }catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
