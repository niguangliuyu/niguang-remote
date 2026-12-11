using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Niguang;
class AudioMixerTests {
    static readonly BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
    static SynchronizationContext context;
    static void Check(bool result,string message){if(!result)throw new Exception(message);}
    static object Field(object value,string name){return value.GetType().GetField(name,Hidden).GetValue(value);}
    static void Invoke(object value,string name,params object[] args){value.GetType().GetMethod(name,Hidden).Invoke(value,args);}
    static void Pump(int ms){var until=DateTime.UtcNow.AddMilliseconds(ms);while(DateTime.UtcNow<until){Application.DoEvents();SynchronizationContext.SetSynchronizationContext(context);Thread.Sleep(5);}}
    static void Wait(AudioMixerPanel form){for(int i=0;i<400;i++){Pump(10);if(!(bool)Field(form,"busy"))return;}throw new Exception("mixer UI operation timeout");}
    static void Save(Control form,string name){using(var image=new Bitmap(form.Width,form.Height)){form.DrawToBitmap(image,new Rectangle(0,0,image.Width,image.Height));image.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".png"));}}
    sealed class Fake : IAudioMixer {
        public MixerSnapshot Snapshot=new PreviewAudioMixer().Read();public int Writes;public bool FailRead;public MixerTarget Last;
        public MixerSnapshot Read(){if(FailRead)throw new Exception("device unavailable");return Json.Read<MixerSnapshot>(Json.Write(Snapshot));}
        public void Write(MixerTarget target,int? volume,bool? muted){Writes++;Last=target;var item=target.Device?Snapshot.Master:Snapshot.Apps.First(a=>a.Target.Sessions.SequenceEqual(target.Sessions));if(volume.HasValue)item.Volume=volume.Value;if(muted.HasValue)item.Muted=muted.Value;}
    }
    static void Ui(){
        var fake=new Fake();using(var host=new Form{ClientSize=new Size(720,480)})using(var window=new AudioMixerPanel(fake,true){Dock=DockStyle.Fill}){
            window.SetScale(1.5f);host.Controls.Add(window);host.Show();Wait(window);Check(fake.Writes==0,"opening mixer must not alter any volume");Save(window,"mixer-preview");
            var list=(Panel)Field(window,"list");Check(list.Controls.Cast<Control>().Count(c=>c.GetType().Name=="MixerRow")==2,"application rows appear");
            var row=list.Controls.Cast<Control>().First(c=>c.GetType().Name=="MixerRow");var slider=(VolumeSlider)Field(row,"slider");
            int before=slider.Value;Invoke(slider,"OnKeyDown",new KeyEventArgs(Keys.Left));Pump(180);Wait(window);Check(fake.Writes==1 && fake.Last.Sessions.Length==1,"slider writes only selected app");Check(slider.Value==before-1 && fake.Snapshot.Master.Volume==100,"keyboard volume changes app without changing master");
            ((Button)Field(row,"mute")).PerformClick();Pump(180);Wait(window);Check(fake.Writes==2 && fake.Snapshot.Apps[0].Muted,"application mute writes without changing device mute");Check(!fake.Snapshot.Master.Muted,"device mute remains separate");
            fake.Snapshot.Apps[0].Volume=26;Invoke(window,"RefreshAudio");Wait(window);Check(slider.Value==26,"Windows/external volume changes refresh into slider");
            Check(fake.Writes==2,"external refresh never writes volume back");
            fake.Snapshot.Apps=new MixerItem[0];Invoke(window,"RefreshAudio");Wait(window);Check(((Label)Field(window,"empty")).Visible,"empty state visible");Save(window,"mixer-empty");
            fake.FailRead=true;Invoke(window,"RefreshAudio");Wait(window);Check(!((Control)Field(window,"master")).Enabled,"unavailable device disables controls");Save(window,"mixer-error");
            fake.FailRead=false;fake.Snapshot.EndpointId="new-device";fake.Snapshot.Master.Target.EndpointId="new-device";fake.Snapshot.DeviceName="耳机 · 演示";Invoke(window,"RefreshAudio");Wait(window);Check(((Label)Field(window,"device")).Text.Contains("耳机"),"default endpoint replacement is reflected");
            host.ClientSize=new Size(650,480);Save(window,"mixer-small");var blank=(Label)Field(window,"empty");Check(blank.ClientSize.Height-blank.Padding.Vertical>=blank.Font.Height*2,"two-line empty state fits smallest window");host.Close();Check(!((System.Windows.Forms.Timer)Field(window,"refresh")).Enabled,"closing mixer stops refresh timer");
        }
    }
    static void ManyApps(){
        var fake=new Fake();using(var host=new Form{ClientSize=new Size(900,750)})using(var popup=new AudioMixerFlyout(fake,true)){
            host.Show();popup.SetScale(1.5f);popup.Show(host,new Point(20,20));Wait(popup.Mixer);Size fixedSize=popup.Size;
            fake.Snapshot.Apps=Enumerable.Range(0,30).Select(i=>new MixerItem{Key="bulk"+i,Name="测试应用 "+i.ToString("00"),Volume=50,Target=new MixerTarget{EndpointId="preview",Sessions=new[]{"bulk"+i}}}).ToArray();
            Invoke(popup.Mixer,"RefreshAudio");Wait(popup.Mixer);Pump(50);var list=(Panel)Field(popup.Mixer,"list");
            Check(popup.Size==fixedSize && list.VerticalScroll.Visible,"many apps keep popup fixed and enable vertical scrollbar");
            var row=list.Controls.Cast<Control>().First(c=>c.GetType().Name=="MixerRow");var slider=(VolumeSlider)Field(row,"slider");var down=new HandledMouseEventArgs(MouseButtons.None,0,10,10,-120);Invoke(slider,"OnMouseWheel",down);Pump(20);
            Check(down.Handled && list.AutoScrollPosition.Y<0 && fake.Writes==0,"wheel over slider scrolls app list without altering volume");
            int position=list.AutoScrollPosition.Y;Invoke(popup.Mixer,"RefreshAudio");Wait(popup.Mixer);Check(list.AutoScrollPosition.Y==position && popup.Size==fixedSize,"refresh preserves internal scroll and popup dimensions");
            for(int i=0;i<80;i++)Invoke(slider,"OnMouseWheel",new HandledMouseEventArgs(MouseButtons.None,0,10,10,-120));Pump(20);
            var last=list.Controls.Cast<Control>().Where(c=>c.GetType().Name=="MixerRow").OrderBy(c=>(int)c.GetType().GetField("Order").GetValue(c)).Last();Check(last.Bounds.IntersectsWith(list.ClientRectangle),"last app can be reached with wheel");Save(popup.Mixer,"mixer-many-apps");
            for(int i=0;i<80;i++)Invoke(slider,"OnMouseWheel",new HandledMouseEventArgs(MouseButtons.None,0,10,10,120));Check(list.AutoScrollPosition.Y==0,"wheel can return to first app");
            Check(popup.Size==fixedSize && fake.Writes==0,"scrolling never resizes popup or writes any app volume");popup.Close();host.Close();
        }
    }
    static byte[] Silence(){using(var stream=new MemoryStream()){using(var w=new BinaryWriter(stream)){int bytes=48000*2*2;w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+bytes);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)2);w.Write(48000);w.Write(48000*4);w.Write((short)4);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(bytes);w.Write(new byte[bytes]);return stream.ToArray();}}}
    static void Native(){
        var backend=new WindowsAudioMixer();var original=backend.Read();Check(original.Master!=null,"real Core Audio endpoint read");
        bool rejected=false;try{backend.Write(new MixerTarget{EndpointId="stale-endpoint",Device=true},10,null);}catch(InvalidOperationException){rejected=true;}Check(rejected,"stale default device write rejected");
        rejected=false;try{backend.Write(original.Master.Target,101,null);}catch(ArgumentOutOfRangeException){rejected=true;}Check(rejected,"out-of-range volume rejected");
        using(var stream=new MemoryStream(Silence()))using(var player=new SoundPlayer(stream)){
            player.Load();player.PlayLooping();
            string own=System.Diagnostics.Process.GetCurrentProcess().MainModule.FileName;MixerItem app=null;
            for(int i=0;i<40;i++){Thread.Sleep(100);app=backend.Read().Apps.FirstOrDefault(a=>String.Equals(a.IconPath,own,StringComparison.OrdinalIgnoreCase));if(app!=null)break;}
            Check(app!=null,"own silent playback creates a real audio session");int saved=app.Volume;bool muted=app.Muted;
            try{
                backend.Write(app.Target,37,null);var after=backend.Read();var ownAfter=after.Apps.Single(a=>a.Key==app.Key);Check(ownAfter.Volume==37,"real ISimpleAudioVolume write/read");
                backend.Write(app.Target,null,true);Check(backend.Read().Apps.Single(a=>a.Key==app.Key).Muted,"real app mute write/read");
                Check(after.Master.Volume==original.Master.Volume && after.Master.Muted==original.Master.Muted,"app writes preserve device master and mute");
                foreach(var other in original.Apps){var now=after.Apps.FirstOrDefault(a=>a.Key==other.Key);if(now!=null)Check(now.Volume==other.Volume && now.Muted==other.Muted,"other application volumes unchanged");}
                rejected=false;try{backend.Write(new MixerTarget{EndpointId=after.EndpointId,Sessions=new[]{"expired-session-test"}},20,null);}catch(InvalidOperationException){rejected=true;}Check(rejected,"expired session cannot affect an unrelated app");
            }finally{backend.Write(app.Target,saved,muted);player.Stop();}
        }
        var final=backend.Read();Check(final.EndpointId==original.EndpointId && final.Master.Volume==original.Master.Volume && final.Master.Muted==original.Master.Muted,"native tests leave routing and master unchanged");
    }
    [STAThread]static int Main(){try{Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);WindowsFormsSynchronizationContext.AutoInstall=false;context=new WindowsFormsSynchronizationContext();SynchronizationContext.SetSynchronizationContext(context);Ui();ManyApps();Task.Run((Action)Native).GetAwaiter().GetResult();Console.WriteLine("PASS: mixer UI, no writes on open/refresh, keyboard app volume, independent mute, external sync, empty/error/device switch, closed timer; real silent-session volume/mute and stale-target guards");return 0;}catch(Exception e){Console.Error.WriteLine(e);return 1;}}
}
