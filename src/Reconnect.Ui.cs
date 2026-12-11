using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Niguang {
    // Uses the panel's existing status reads. No additional pipe polling,
    // service, process or automatic end command is created for this notice.
    public sealed class ReconnectNotice : Form {
        readonly Label heading=new Label(),remaining=new CountdownBadge(),explanation=new Label();
        readonly UiButton end=new UiButton();readonly CountdownTrack track=new CountdownTrack();
        readonly Timer clock=new Timer{Interval=250};readonly Func<Task> finish;
        long deadline;bool pending,uncertain,blocked,positioned;float unit=1;
        internal float UiScale{get{return unit;}}
        public Button EndButton{get{return end;}}
        public int SecondsLeft{get{return Math.Max(0,(int)Math.Ceiling((deadline-Stopwatch.GetTimestamp())/(double)Stopwatch.Frequency));}}
        public ReconnectNotice(Func<Task> finish){
            this.finish=finish;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;TopMost=true;DoubleBuffered=true;BackColor=UiDraw.Canvas;
            heading.Name="reconnectHeading";remaining.Name="reconnectRemaining";explanation.Name="reconnectExplanation";Controls.AddRange(new Control[]{heading,remaining,explanation,track,end});heading.Font=UiDraw.Font(11,true);heading.ForeColor=UiDraw.Ink;heading.BackColor=Color.White;
            remaining.Font=UiDraw.Font(9.2f,true);remaining.ForeColor=UiDraw.Blue;remaining.BackColor=Color.FromArgb(232,240,255);remaining.TextAlign=ContentAlignment.MiddleCenter;
            explanation.Font=UiDraw.Font(9);explanation.ForeColor=UiDraw.Muted;explanation.BackColor=Color.White;explanation.UseMnemonic=false;
            end.Primary=true;end.Glyph="stop";end.BackColor=Color.White;end.AccessibleRole=AccessibleRole.PushButton;
            foreach(Control label in new Control[]{heading,remaining,explanation,track})label.MouseDown+=(s,e)=>{if(e.Button==MouseButtons.Left){ReleaseCapture();SendMessage(Handle,0xa1,new IntPtr(2),IntPtr.Zero);}};
            end.Click+=async(s,e)=>{if(pending||blocked||uncertain)return;if(SecondsLeft<=0){Render();return;}pending=true;Render();try{await finish();}finally{if(!IsDisposed){pending=false;Render();}}};
            clock.Tick+=(s,e)=>Render();L10n.Changed+=LanguageChanged;LayoutNotice(1);Render();
        }
        protected override bool ShowWithoutActivation{get{return true;}}
        protected override CreateParams CreateParams{get{var value=base.CreateParams;value.ExStyle|=0x08000080;return value;}}
        int S(float n){return (int)Math.Round(n*unit);}
        void LayoutNotice(float scale){
            unit=scale;ClientSize=new Size(S(390),S(198));heading.SetBounds(S(18),S(18),S(238),S(32));remaining.SetBounds(S(267),S(20),S(104),S(28));
            explanation.SetBounds(S(18),S(62),S(354),S(48));track.SetBounds(S(18),S(119),S(354),S(3));end.SetBounds(S(18),S(138),S(354),S(42));
            heading.Font=Scaled(11,true);remaining.Font=Scaled(9.2f,true);explanation.Font=Scaled(9,false);end.Font=Scaled(10.2f,false);
        }
        Font Scaled(float size,bool bold){return new Font("Microsoft YaHei UI",size*96f/72f*unit,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
        void PlaceNotice(){
            var screen=Screen.PrimaryScreen;float scale=1;using(var graphics=CreateGraphics())scale=Math.Max(1,graphics.DpiX/96f);LayoutNotice(scale);
            Rectangle work=screen.WorkingArea;Location=new Point(work.Right-Width-S(20),work.Bottom-Height-S(20));positioned=true;
        }
        public void UpdateStatus(Status status,bool unknown,bool busy){
            if(IsDisposed)return;
            if(status!=null && status.State!="reconnect"){clock.Stop();Hide();return;}
            if(status==null && !Visible)return;
            uncertain=unknown||status==null;blocked=busy;
            if(status!=null)deadline=Stopwatch.GetTimestamp()+(long)Math.Max(0,status.ReconnectRemaining)*Stopwatch.Frequency;
            if(!positioned)PlaceNotice();Render();if(!Visible)Show();if(!clock.Enabled)clock.Start();
        }
        void LanguageChanged(object sender,EventArgs e){if(!IsDisposed)Render();}
        void Render(){
            int seconds=SecondsLeft;Text=L10n.T("重连等待提示");heading.Text=L10n.T("等待重新连接");
            remaining.Text=String.Format(L10n.T("剩余 {0} 秒"),seconds);remaining.AccessibleName=L10n.T("剩余等待时间");
            explanation.Text=uncertain?L10n.T("状态暂未更新，重连等待结果仍待确认。"):seconds==0?L10n.T("正在完成显示恢复…"):L10n.T("等待结束时将完成虚拟屏恢复，电脑可能短暂闪烁。");
            end.Text=pending?L10n.T("正在结束等待…"):L10n.T("立即结束等待");end.Enabled=!pending&&!blocked&&!uncertain&&seconds>0;track.Progress=Math.Min(1,seconds/60f);
        }
        protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);UiDraw.Box(e.Graphics,new RectangleF(.5f,.5f,Width-1,Height-1),Color.White,UiDraw.Line,S(12),1);}
        protected override void Dispose(bool disposing){if(disposing){clock.Stop();clock.Dispose();L10n.Changed-=LanguageChanged;}base.Dispose(disposing);}
        [DllImport("user32.dll")]static extern bool ReleaseCapture();
        [DllImport("user32.dll")]static extern IntPtr SendMessage(IntPtr window,int message,IntPtr w,IntPtr l);
        sealed class CountdownBadge : Label {
            public CountdownBadge(){DoubleBuffered=true;}
            protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(Color.White);UiDraw.Box(e.Graphics,new RectangleF(0,0,Width-1,Height-1),BackColor,Color.Empty,Height/2,0);UiDraw.Text(e.Graphics,Text,Font,ForeColor,ClientRectangle,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
        }
        sealed class CountdownTrack : Control {
            float progress;public float Progress{get{return progress;}set{if(progress==value)return;progress=value;Invalidate();}}
            public CountdownTrack(){DoubleBuffered=true;}
            protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(Color.FromArgb(232,237,246));using(var brush=new SolidBrush(UiDraw.Blue))e.Graphics.FillRectangle(brush,0,0,Width*progress,Height);}
        }
    }
    public sealed partial class Launcher {
        ReconnectNotice reconnectNotice;
        void RefreshReconnectNotice(){
            if(reconnectNotice==null && current!=null && current.State=="reconnect"){
                reconnectNotice=new ReconnectNotice(async()=>await Send("end_reconnect_wait"));FormClosed+=(s,e)=>reconnectNotice.Dispose();
            }
            if(reconnectNotice!=null)reconnectNotice.UpdateStatus(current,awaitingControlResult,busy);
        }
    }
}
