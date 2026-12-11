using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Niguang;
static class UiPreview {
    static T Field<T>(Launcher form,string name){return (T)typeof(Launcher).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);}
    static void Save(Launcher form,string path){form.PerformLayout();using(var bitmap=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save(path,System.Drawing.Imaging.ImageFormat.Png);}}
    [STAThread] static int Main(string[] args){
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        var form=new Launcher(true){ShowInTaskbar=false,Opacity=0};int step=0;string folder=args[0];var timer=new Timer{Interval=2200};
        timer.Tick+=(s,e)=>{try{
            if(step==0){if(!Field<RadioButton>(form,"tablet").Enabled || form.Icon==null)throw new Exception("Tablet selector and icon must be available");Save(form,Path.Combine(folder,"ui-default.png"));Field<CheckBox>(form,"black").Checked=false;Field<CheckBox>(form,"locked").Checked=false;Field<RadioButton>(form,"tablet").Checked=true;}
            else if(step==1){
                if(!Field<Button>(form,"apply").Enabled)throw new Exception("Save button must enable for dirty standby settings");
                if(Field<CheckBox>(form,"black").Checked || Field<CheckBox>(form,"locked").Checked)throw new Exception("Status polling overwrote pending settings");
                if(!Field<RadioButton>(form,"tablet").Checked || !Field<ComboBox>(form,"profiles").Enabled)throw new Exception("Tablet mode and resolution gating must survive status polling");
                Save(form,Path.Combine(folder,"ui-unsaved.png"));Field<Button>(form,"apply").PerformClick();
            }
            else if(step==2){Save(form,Path.Combine(folder,"ui-tablet.png"));Field<ToolStripMenuItem[]>(form,"quickModes")[1].PerformClick();}
            else if(step==3){if(!Field<RadioButton>(form,"sync").Checked || Field<ComboBox>(form,"profiles").Enabled)throw new Exception("Tray sync shortcut failed");Save(form,Path.Combine(folder,"ui-sync.png"));Field<ToolStripMenuItem[]>(form,"quickModes")[2].PerformClick();}
            else if(step==4){if(!Field<RadioButton>(form,"extended").Checked || !Field<ComboBox>(form,"profiles").Enabled)throw new Exception("Tray extension shortcut failed");Save(form,Path.Combine(folder,"ui-extended.png"));Field<Button>(form,"start").PerformClick();}
            else if(step==5){if(Field<RadioButton>(form,"tablet").Enabled || Field<Button>(form,"apply").Enabled || Field<ToolStripMenuItem>(form,"trayModes").Enabled)throw new Exception("Display settings must be frozen during a session");Save(form,Path.Combine(folder,"ui-active.png"));Field<Button>(form,"stop").PerformClick();}
            else if(step==6){form.Scale(new SizeF(1.5f,1.5f));form.PerformLayout();}
            else {Save(form,Path.Combine(folder,"ui-scaled.png"));File.WriteAllText(Path.Combine(folder,"ui-preview-result.json"),"{\"ok\":true,\"dirtySettingsPreserved\":true,\"threeModesSaved\":true,\"trayQuickModes\":true,\"activeSettingsReadOnly\":true}");timer.Stop();form.Close();}
            step++;
        }catch(Exception ex){File.WriteAllText(Path.Combine(folder,"ui-preview-error.txt"),ex.ToString());timer.Stop();form.Close();}};
        form.Shown+=(s,e)=>timer.Start();Application.Run(form);timer.Dispose();return File.Exists(Path.Combine(folder,"ui-preview-error.txt"))?1:0;
    }
}
