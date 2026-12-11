using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Niguang {
    public sealed class AudioMixerFlyout : ToolStripDropDown {
        public readonly AudioMixerPanel Mixer;
        readonly ToolStripControlHost host;
        public AudioMixerFlyout(IAudioMixer backend,bool preview){
            AutoSize=false;AutoClose=true;Padding=new Padding(1);Margin=Padding.Empty;BackColor=Color.White;DropShadowEnabled=true;
            Mixer=new AudioMixerPanel(backend,preview);host=new ToolStripControlHost(Mixer){AutoSize=false,Margin=Padding.Empty,Padding=Padding.Empty};Items.Add(host);SetScale(1);
            Closed+=(s,e)=>Mixer.Pause();
        }
        public void SetScale(float scale){Mixer.SetScale(scale);Font=host.Font=Mixer.Font;int width=(int)Math.Round(480*scale),height=(int)Math.Round(320*scale);Mixer.Size=host.Size=new Size(width,height);Size=new Size(width+2,height+2);}
    }
    public sealed class AudioMixerPanel : Surface {
        readonly IAudioMixer backend;
        readonly TableLayoutPanel root=new TableLayoutPanel(),footer=new TableLayoutPanel();readonly Label heading=new Label(),sectionTitle=new Label();float unit=1;Font bodyFont,titleFont,sectionFont;
        readonly Label device=new Label(),message=new Label(),empty=new Label();
        readonly MixerAppList list=new MixerAppList();readonly MixerRow master=new MixerRow();
        readonly Timer refresh=new Timer(),debounce=new Timer();
        readonly Dictionary<string,MixerRow> rows=new Dictionary<string,MixerRow>();
        readonly Dictionary<string,PendingVolume> pending=new Dictionary<string,PendingVolume>();
        bool busy,layingOutRows;string endpointId,lastError;
        static readonly Color Ink=Color.FromArgb(18,23,32),Muted=Color.FromArgb(93,101,117),Blue=Color.FromArgb(15,88,255);
        public AudioMixerPanel(IAudioMixer backend,bool preview=false){
            this.backend=backend;BackColor=Color.White;DoubleBuffered=true;
            root.Dock=DockStyle.Fill;root.ColumnCount=1;root.RowCount=7;root.BackColor=Color.FromArgb(249,251,255);root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));Controls.Add(root);
            heading.Visible=false;root.RowStyles.Add(new RowStyle(SizeType.Absolute,0));root.Controls.Add(heading,0,0);
            device.Text=L10n.T("正在读取播放设备…");device.Dock=DockStyle.Fill;device.ForeColor=Muted;device.AutoEllipsis=true;root.RowStyles.Add(new RowStyle(SizeType.Absolute,28));root.Controls.Add(device,0,1);
            master.Dock=DockStyle.Fill;master.Change+=Queue;root.RowStyles.Add(new RowStyle(SizeType.Absolute,70));root.Controls.Add(master,0,2);
            sectionTitle.Text=L10n.T("各应用音量");sectionTitle.ForeColor=Ink;sectionTitle.Dock=DockStyle.Fill;sectionTitle.TextAlign=ContentAlignment.MiddleLeft;root.RowStyles.Add(new RowStyle(SizeType.Absolute,24));root.Controls.Add(sectionTitle,0,3);
            list.Dock=DockStyle.Fill;list.AutoScroll=true;list.BackColor=Color.White;root.RowStyles.Add(new RowStyle(SizeType.Percent,100));root.Controls.Add(list,0,4);
            empty.Text=L10n.T("正在读取应用…");empty.ForeColor=Muted;empty.TextAlign=ContentAlignment.MiddleCenter;empty.Dock=DockStyle.Fill;list.Controls.Add(empty);
            message.Text=preview?L10n.T("预览音量不会改变电脑；再次点击应用音量可收起。"):L10n.T("应用音量即时生效，可叠加平板音量调节。");message.ForeColor=Muted;message.Dock=DockStyle.Fill;message.AutoEllipsis=true;message.TextAlign=ContentAlignment.MiddleLeft;root.RowStyles.Add(new RowStyle(SizeType.Absolute,32));root.Controls.Add(message,0,5);
            footer.Visible=false;root.RowStyles.Add(new RowStyle(SizeType.Absolute,0));root.Controls.Add(footer,0,6);
            ApplyScale(1);Size=new Size(480,320);
            refresh.Interval=2000;refresh.Tick+=async(s,e)=>await RefreshAudio();debounce.Interval=100;debounce.Tick+=async(s,e)=>await Flush();
            VisibleChanged+=async(s,e)=>{if(IsDisposed || Disposing)return;if(Visible){await RefreshAudio();if(!IsDisposed && Visible)refresh.Start();}else refresh.Stop();};list.SizeChanged+=(s,e)=>LayoutRows();
        }
        public void SetScale(float scale){if(Math.Abs(unit-scale)>.001f)ApplyScale(scale);}
        public void Pause(){refresh.Stop();}
        int S(int value){return (int)Math.Round(value*unit);}
        void ApplyScale(float scale){unit=scale;var oldBody=bodyFont;var oldSection=sectionFont;bodyFont=new Font("Microsoft YaHei UI",9*96f/72f*unit,FontStyle.Regular,GraphicsUnit.Pixel);sectionFont=new Font(bodyFont,FontStyle.Bold);Font=bodyFont;sectionTitle.Font=sectionFont;if(oldBody!=null)oldBody.Dispose();if(oldSection!=null)oldSection.Dispose();Padding=new Padding(S(1));root.Padding=new Padding(S(10));int[] heights={0,28,70,24,0,32,0};for(int i=0;i<heights.Length;i++)if(i!=4)root.RowStyles[i].Height=S(heights[i]);master.Margin=new Padding(0,S(2),0,S(4));empty.Padding=new Padding(S(8),S(2),S(8),S(2));master.SetScale(unit);list.WheelScale=unit;foreach(var row in rows.Values)row.SetScale(unit);LayoutRows();}
        protected override void Dispose(bool disposing){if(disposing){refresh.Dispose();debounce.Dispose();}base.Dispose(disposing);if(disposing){if(bodyFont!=null){bodyFont.Dispose();bodyFont=null;}if(titleFont!=null){titleFont.Dispose();titleFont=null;}if(sectionFont!=null){sectionFont.Dispose();sectionFont=null;}}}
        async Task RefreshAudio(){
            if(!Visible || busy || IsDisposed || pending.Count!=0 || master.Editing || rows.Values.Any(r=>r.Editing))return;busy=true;
            try{var snapshot=await Task.Run(()=>backend.Read());if(!Visible || IsDisposed || pending.Count!=0 || master.Editing || rows.Values.Any(r=>r.Editing))return;Apply(snapshot);message.Text=lastError??L10n.T("应用音量即时生效；远控设备的音量仍在平板上调节。");message.ForeColor=lastError==null?Muted:Color.FromArgb(165,54,44);}
            catch(Exception error){if(IsDisposed)return;message.Text=L10n.T("无法读取音量：")+error.Message;message.ForeColor=Color.FromArgb(165,54,44);master.Enabled=false;foreach(var row in rows.Values)row.Enabled=false;empty.Visible=rows.Count==0;empty.Text=L10n.T("当前没有可用的播放设备，恢复后会自动重试。");}
            finally{busy=false;}
        }
        void Apply(MixerSnapshot snapshot){
            if(snapshot==null || snapshot.Master==null)throw new InvalidOperationException(L10n.T("没有可用的播放设备"));
            if(endpointId!=snapshot.EndpointId){foreach(var row in rows.Values){list.Controls.Remove(row);row.Dispose();}rows.Clear();endpointId=snapshot.EndpointId;list.AutoScrollPosition=Point.Empty;}
            device.Tag=L10n.Verbatim;device.Text=L10n.T("播放设备：")+snapshot.DeviceName;device.AccessibleName=device.Text;master.Bind(snapshot.Master);master.Enabled=true;
            var apps=snapshot.Apps??new MixerItem[0];var keys=new HashSet<string>(apps.Select(a=>a.Key));
            foreach(var key in rows.Keys.Where(k=>!keys.Contains(k)).ToArray()){var row=rows[key];list.Controls.Remove(row);row.Dispose();rows.Remove(key);}
            foreach(var app in apps){MixerRow row;if(!rows.TryGetValue(app.Key,out row)){row=new MixerRow();row.SetScale(unit);row.Change+=Queue;list.RouteWheel(row,()=>unit);rows.Add(app.Key,row);list.Controls.Add(row);}row.Bind(app);row.Enabled=true;row.Order=Array.IndexOf(apps,app);}
            empty.Visible=apps.Length==0;empty.Text=L10n.T("尚未发现发声应用。\r\n请先让播放器、浏览器等应用播放声音。");LayoutRows();
        }
        void LayoutRows(){
            if(IsDisposed || layingOutRows)return;layingOutRows=true;try{int rowHeight=(int)Math.Round(64*ScaleUnit());list.AutoScrollMinSize=new Size(0,rows.Count*rowHeight);int y=0,scroll=list.AutoScrollPosition.Y,width=list.ClientSize.Width;
            foreach(var row in rows.Values.OrderBy(r=>r.Order)){row.SetBounds(0,y+scroll,Math.Max(100,width),rowHeight);y+=rowHeight;}}finally{layingOutRows=false;}
        }
        float ScaleUnit(){return unit;}
        void Queue(MixerItem item,int? volume,bool? muted){
            if(item==null || IsDisposed)return;PendingVolume command;if(!pending.TryGetValue(item.Key,out command)){command=new PendingVolume{Target=item.Target};pending.Add(item.Key,command);}if(volume.HasValue)command.Volume=volume;if(muted.HasValue)command.Muted=muted;debounce.Stop();debounce.Start();
        }
        async Task Flush(){
            debounce.Stop();if(IsDisposed || pending.Count==0)return;if(busy){debounce.Start();return;}busy=true;var writes=pending.Values.ToArray();pending.Clear();
            try{await Task.Run(()=>{foreach(var write in writes)backend.Write(write.Target,write.Volume,write.Muted);});lastError=null;}
            catch(Exception error){lastError=L10n.T("调节未完成：")+error.Message;if(!IsDisposed){message.Text=lastError;message.ForeColor=Color.FromArgb(165,54,44);}}
            finally{busy=false;}
            if(!IsDisposed){if(pending.Count!=0)debounce.Start();else await RefreshAudio();}
        }
        sealed class PendingVolume{public MixerTarget Target;public int? Volume;public bool? Muted;}
    }
    sealed class MixerAppList : Panel {
        public float WheelScale=1;public MixerAppList(){DoubleBuffered=true;AutoScroll=true;}
        public void RouteWheel(Control control,Func<float> scale){control.MouseWheel+=(s,e)=>ScrollWheel(e,scale());foreach(Control child in control.Controls)RouteWheel(child,scale);}
        void ScrollWheel(MouseEventArgs e,float scale){
            int lines=SystemInformation.MouseWheelScrollLines;double step=lines<0?ClientSize.Height:Math.Max(1,lines)*18*scale;
            int current=-AutoScrollPosition.Y,maximum=Math.Max(0,DisplayRectangle.Height-ClientSize.Height);
            int next=Math.Max(0,Math.Min(maximum,current-(int)Math.Round(e.Delta*step/120.0)));AutoScrollPosition=new Point(0,next);
            var handled=e as HandledMouseEventArgs;if(handled!=null)handled.Handled=true;
        }
        protected override void OnMouseWheel(MouseEventArgs e){ScrollWheel(e,WheelScale);}
    }
    sealed class MixerRow : Panel {
        readonly PictureBox icon=new PictureBox();readonly Label name=new Label(),percent=new Label();readonly VolumeSlider slider=new VolumeSlider();readonly Button mute=new Button();
        MixerItem item;string iconPath;Image ownedImage;public int Order;float unit=1;
        public bool Editing{get{return slider.Capture;}}
        public event Action<MixerItem,int?,bool?> Change;
        public MixerRow(){
            BackColor=Color.White;Padding=new Padding(12);Height=84;icon.SizeMode=PictureBoxSizeMode.Zoom;Controls.Add(icon);name.Tag=L10n.Verbatim;name.AutoEllipsis=true;name.ForeColor=Color.FromArgb(18,23,32);Controls.Add(name);percent.TextAlign=ContentAlignment.MiddleRight;percent.ForeColor=Color.FromArgb(93,101,117);Controls.Add(percent);Controls.Add(slider);mute.FlatStyle=FlatStyle.Flat;mute.FlatAppearance.BorderColor=Color.FromArgb(207,214,226);mute.BackColor=Color.White;Controls.Add(mute);
            slider.UserChanged+=(s,e)=>{if(item==null)return;item.Volume=slider.Value;percent.Text=slider.Value+"%";if(Change!=null)Change(item,slider.Value,null);};
            mute.Click+=(s,e)=>{if(item==null)return;item.Muted=!item.Muted;RenderMute();if(Change!=null)Change(item,null,item.Muted);};Resize+=(s,e)=>LayoutRow();Disposed+=(s,e)=>{if(ownedImage!=null)ownedImage.Dispose();};
        }
        public void Bind(MixerItem value){
            item=value;name.Text=value.Key!=null&&value.Key.StartsWith("device:",StringComparison.Ordinal)?L10n.T(value.Name):value.Name;slider.Value=value.Volume;slider.AccessibleName=value.Name+L10n.T("音量");percent.Text=value.Volume+"%";RenderMute();
            if(icon.Image==null || iconPath!=value.IconPath){iconPath=value.IconPath;Image next=null;try{if(!String.IsNullOrEmpty(iconPath)){using(var extracted=Icon.ExtractAssociatedIcon(iconPath)){if(extracted!=null)next=extracted.ToBitmap();}}}catch(ArgumentException){}catch(System.ComponentModel.Win32Exception){}catch(System.IO.IOException){}
                if(next==null)next=SystemIcons.Application.ToBitmap();icon.Image=next;if(ownedImage!=null)ownedImage.Dispose();ownedImage=next;}
            LayoutRow();
        }
        void RenderMute(){mute.Text=item.Muted?L10n.T("取消静音"):L10n.T("静音");mute.ForeColor=item.Muted?Color.FromArgb(15,88,255):Color.FromArgb(18,23,32);mute.AccessibleName=item.Name+"："+mute.Text;}
        public void SetScale(float scale){unit=scale;slider.ScaleFactor=scale;LayoutRow();}
        void LayoutRow(){float u=unit;int pad=(int)(12*u),size=(int)(30*u),button=(int)(82*u);icon.SetBounds(pad,(Height-size)/2,size,size);int left=pad+size+(int)(12*u);int right=Width-pad-button-(int)(12*u);mute.SetBounds(Width-pad-button,(Height-(int)(40*u))/2,button,(int)(40*u));name.SetBounds(left,(int)(4*u),Math.Max(30,right-left-(int)(54*u)),(int)(24*u));percent.SetBounds(right-(int)(52*u),(int)(4*u),(int)(52*u),(int)(24*u));slider.SetBounds(left,(int)(28*u),Math.Max(30,right-left),(int)(36*u));}
    }
    public sealed class VolumeSlider : Control {
        int value;float scaleFactor=1;public float ScaleFactor{get{return scaleFactor;}set{if(Math.Abs(scaleFactor-value)<.001f)return;scaleFactor=value;Invalidate();}}public event EventHandler UserChanged;
        public int Value{get{return value;}set{int next=Math.Max(0,Math.Min(100,value));if(this.value==next)return;this.value=next;Invalidate();AccessibilityNotifyClients(AccessibleEvents.ValueChange,-1);}}
        public VolumeSlider(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.Selectable,true);TabStop=true;Cursor=Cursors.Hand;AccessibleRole=AccessibleRole.Slider;Height=36;BackColor=Color.White;}
        void SetUser(int next){Value=next;if(UserChanged!=null)UserChanged(this,EventArgs.Empty);}
        void Pointer(int x){float u=Unit();SetUser((int)Math.Round((x-12*u)*100/Math.Max(1,Width-24*u)));}
        float Unit(){return scaleFactor;}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;Focus();Capture=true;Pointer(e.X);}
        protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Capture)Pointer(e.X);}
        protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left)Capture=false;}
        protected override bool IsInputKey(Keys key){return new[]{Keys.Left,Keys.Right,Keys.Up,Keys.Down,Keys.Home,Keys.End,Keys.PageUp,Keys.PageDown}.Contains(key & Keys.KeyCode)||base.IsInputKey(key);}
        protected override void OnKeyDown(KeyEventArgs e){base.OnKeyDown(e);int next=Value;switch(e.KeyCode){case Keys.Left:case Keys.Down:next--;break;case Keys.Right:case Keys.Up:next++;break;case Keys.PageUp:next+=10;break;case Keys.PageDown:next-=10;break;case Keys.Home:next=0;break;case Keys.End:next=100;break;default:return;}SetUser(next);e.Handled=true;e.SuppressKeyPress=true;}
        protected override void OnGotFocus(EventArgs e){base.OnGotFocus(e);Invalidate();}protected override void OnLostFocus(EventArgs e){base.OnLostFocus(e);Invalidate();}
        protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;float u=Unit(),left=12*u,right=Width-12*u,y=Height/2f,x=left+(right-left)*Value/100f;using(var p=new Pen(Color.FromArgb(210,215,224),4*u)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,left,y,right,y);}using(var p=new Pen(Enabled?Color.FromArgb(15,88,255):Color.Gray,4*u)){p.StartCap=p.EndCap=LineCap.Round;g.DrawLine(p,left,y,x,y);}using(var b=new SolidBrush(Color.White))g.FillEllipse(b,x-9*u,y-9*u,18*u,18*u);using(var p=new Pen(Color.FromArgb(207,214,226),u))g.DrawEllipse(p,x-9*u,y-9*u,18*u,18*u);using(var b=new SolidBrush(Enabled?Color.FromArgb(15,88,255):Color.Gray))g.FillEllipse(b,x-6*u,y-6*u,12*u,12*u);if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(1,1,Math.Max(0,Width-2),Math.Max(0,Height-2)));}
        protected override AccessibleObject CreateAccessibilityInstance(){return new SliderAccessible(this);}
        sealed class SliderAccessible : ControlAccessibleObject{readonly VolumeSlider slider;public SliderAccessible(VolumeSlider owner):base(owner){slider=owner;}public override string Value{get{return slider.Value+"%";}set{int parsed;if(Int32.TryParse((value??"").TrimEnd('%'),out parsed))slider.SetUser(parsed);}}}
    }
    public sealed class PreviewAudioMixer : IAudioMixer {
        readonly MixerSnapshot snapshot;
        public PreviewAudioMixer(){snapshot=new MixerSnapshot{EndpointId="preview",DeviceName=L10n.T("Steam Streaming Speakers · 演示"),Master=new MixerItem{Key="master",Name=L10n.T("当前设备音量"),Volume=100,Target=new MixerTarget{EndpointId="preview",Device=true}},Apps=new[]{new MixerItem{Key="music",Name=L10n.T("音乐播放器"),Volume=50,Target=new MixerTarget{EndpointId="preview",Sessions=new[]{"music"}}},new MixerItem{Key="browser",Name=L10n.T("浏览器"),Volume=80,Target=new MixerTarget{EndpointId="preview",Sessions=new[]{"browser"}}}}};}
        public MixerSnapshot Read(){return snapshot;}
        public void Write(MixerTarget target,int? volume,bool? muted){var item=target.Device?snapshot.Master:snapshot.Apps.First(a=>a.Target.Sessions.SequenceEqual(target.Sessions));if(volume.HasValue)item.Volume=volume.Value;if(muted.HasValue)item.Muted=muted.Value;}
    }
}
