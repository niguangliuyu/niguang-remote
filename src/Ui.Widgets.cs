using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Collections.Generic;
using System.Windows.Forms;
namespace Niguang {
    internal static class UiDraw {
        public static readonly Color Blue=Color.FromArgb(15,88,255),Ink=Color.FromArgb(18,23,32),Muted=Color.FromArgb(93,101,117),Line=Color.FromArgb(207,214,226),Canvas=Color.FromArgb(245,247,252);
        public static float Unit(Control control){var owner=control.FindForm();var form=owner as Launcher;if(form!=null)return form.UiScale;var notice=owner as ReconnectNotice;return notice==null?1f:notice.UiScale;}
        public static Font Font(float size,bool bold=false){return new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular);}
        public static Font PixelFont(float size,bool bold,float unit){return new Font("Microsoft YaHei UI",size*96f/72f*unit,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
        public static GraphicsPath Round(RectangleF r,float radius){var p=new GraphicsPath();float d=Math.Min(radius*2,Math.Min(r.Width,r.Height));p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
        public static void Box(Graphics g,RectangleF r,Color fill,Color stroke,float radius,float width){g.SmoothingMode=SmoothingMode.AntiAlias;using(var path=Round(r,radius)){using(var b=new SolidBrush(fill))g.FillPath(b,path);if(stroke!=Color.Empty)using(var pen=new Pen(stroke,width))g.DrawPath(pen,path);}}
        public static void Text(Graphics g,string text,Font font,Color color,Rectangle r,TextFormatFlags extra=TextFormatFlags.Left|TextFormatFlags.VerticalCenter){if(r.Width<=0 || r.Height<=0)return;TextRenderer.DrawText(g,text??"",font,r,color,extra|TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);}
        public static void Icon(Graphics g,string icon,RectangleF r,Color color){
            var saved=g.Save();g.TranslateTransform(r.X,r.Y);g.ScaleTransform(r.Width/24f,r.Height/24f);g.SmoothingMode=SmoothingMode.AntiAlias;
            using(var p=new Pen(color,1.65f)){p.StartCap=p.EndCap=LineCap.Round;p.LineJoin=LineJoin.Round;
                if(icon=="language"){g.DrawEllipse(p,3,3,18,18);g.DrawEllipse(p,8,3,8,18);g.DrawLine(p,3,12,21,12);g.DrawLine(p,5,7,19,7);g.DrawLine(p,5,17,19,17);}
                else if(icon=="monitor" || icon=="extend"){if(icon=="extend"){g.DrawRectangle(p,9,3,13,10);g.DrawLine(p,14,15,19,15);g.DrawLine(p,16.5f,13,16.5f,15);}g.DrawRectangle(p,2,icon=="extend"?8:3,icon=="extend"?13:20,icon=="extend"?11:14);g.DrawLine(p,8,22,16,22);g.DrawLine(p,12,icon=="extend"?19:17,12,22);}
                else if(icon=="screen-off"){g.DrawRectangle(p,2,3,20,14);g.DrawLine(p,8,22,16,22);g.DrawLine(p,12,17,12,22);g.DrawLine(p,4,1,21,20);}
                else if(icon=="image"){g.DrawRectangle(p,3,3,18,18);g.DrawEllipse(p,6,6,4,4);g.DrawLines(p,new[]{new PointF(4,18),new PointF(10,12),new PointF(14,16),new PointF(17,12),new PointF(21,16)});}
                else if(icon=="home"){g.DrawLines(p,new[]{new PointF(2,11),new PointF(12,2),new PointF(22,11),new PointF(22,22),new PointF(15,22),new PointF(15,15),new PointF(9,15),new PointF(9,22),new PointF(3,22),new PointF(3,11)});}
                else if(icon=="network"){g.DrawLine(p,11,7,5,18);g.DrawLine(p,13,7,19,18);g.DrawEllipse(p,9,1,6,6);g.DrawEllipse(p,1,17,6,6);g.DrawEllipse(p,17,17,6,6);}
                else if(icon=="file"){g.DrawLines(p,new[]{new PointF(5,2),new PointF(15,2),new PointF(21,8),new PointF(21,22),new PointF(5,22),new PointF(5,2)});g.DrawLines(p,new[]{new PointF(15,2),new PointF(15,8),new PointF(21,8)});g.DrawLine(p,9,12,17,12);g.DrawLine(p,9,16,17,16);}
                else if(icon=="tablet" || icon=="phone"){g.DrawRectangle(p,icon=="phone"?6:3,2,icon=="phone"?12:18,20);if(icon=="phone")g.DrawLine(p,11,19,13,19);}
                else if(icon=="lock"){g.DrawRectangle(p,4,10,16,12);g.DrawArc(p,8,1,8,13,180,180);g.DrawEllipse(p,11,14,2,2);g.DrawLine(p,12,16,12,18);}
                else if(icon=="audio"){g.DrawPolygon(p,new[]{new PointF(3,9),new PointF(8,9),new PointF(14,4),new PointF(14,20),new PointF(8,15),new PointF(3,15)});g.DrawLine(p,18,9,23,15);g.DrawLine(p,23,9,18,15);}
                else if(icon=="mixer"){g.DrawPolygon(p,new[]{new PointF(3,9),new PointF(7,9),new PointF(12,5),new PointF(12,19),new PointF(7,15),new PointF(3,15)});g.DrawArc(p,10,5,10,14,-50,100);}
                else if(icon=="sun"){g.DrawEllipse(p,7,7,10,10);for(int i=0;i<8;i++){double a=Math.PI*i/4;g.DrawLine(p,12+(float)Math.Cos(a)*8,12+(float)Math.Sin(a)*8,12+(float)Math.Cos(a)*11,12+(float)Math.Sin(a)*11);}}
                else if(icon=="shield"){g.DrawLines(p,new[]{new PointF(12,2),new PointF(21,6),new PointF(20,15),new PointF(12,22),new PointF(4,15),new PointF(3,6),new PointF(12,2)});g.DrawLines(p,new[]{new PointF(8,12),new PointF(11,15),new PointF(17,9)});}
                else if(icon=="play"){g.DrawPolygon(p,new[]{new PointF(6,3),new PointF(21,12),new PointF(6,21)});}
                else if(icon=="stop")g.DrawRectangle(p,4,4,16,16);
                else if(icon=="link"){g.DrawArc(p,10,1,11,11,180,270);g.DrawArc(p,2,12,11,11,0,270);g.DrawLine(p,8,16,16,8);}
                else if(icon=="settings"){g.DrawEllipse(p,8,8,8,8);for(int i=0;i<8;i++){double a=Math.PI*i/4;g.DrawLine(p,12+(float)Math.Cos(a)*7,12+(float)Math.Sin(a)*7,12+(float)Math.Cos(a)*10,12+(float)Math.Sin(a)*10);}g.DrawEllipse(p,4,4,16,16);}
                else if(icon=="close"){g.DrawLine(p,6,6,18,18);g.DrawLine(p,18,6,6,18);}
                else if(icon=="maximize")g.DrawRectangle(p,6,6,12,12);
                else if(icon=="minimize")g.DrawLine(p,6,12,18,12);
                else if(icon=="chevron")g.DrawLines(p,new[]{new PointF(6,9),new PointF(12,15),new PointF(18,9)});
            }g.Restore(saved);
        }
    }
    public class UiButton : Button {
        public string Glyph{get;set;} public bool Primary{get;set;} public bool Quiet{get;set;} bool selected;public bool Selected{get{return selected;}set{if(selected==value)return;selected=value;Invalidate();}} public bool Navigation{get;set;}
        bool hover;
        public UiButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;Font=UiDraw.Font(10.5f);BackColor=UiDraw.Canvas;}
        protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
        protected override void OnPaint(PaintEventArgs e){float u=UiDraw.Unit(this);var g=e.Graphics;g.Clear(BackColor);Color fill=Primary?UiDraw.Blue:Selected?Color.FromArgb(229,238,255):Quiet?BackColor:Color.White;Color ink=Primary?Color.White:Selected||Quiet?UiDraw.Blue:UiDraw.Ink;Color border=Primary||Selected?UiDraw.Blue:UiDraw.Line;if(Navigation){fill=Selected?Color.FromArgb(220,231,255):hover?Color.FromArgb(232,238,250):BackColor;ink=Selected?UiDraw.Blue:UiDraw.Ink;}if(Glyph=="minimize" || Glyph=="maximize" || Glyph=="close")ink=UiDraw.Ink;if(!Enabled){ink=Color.FromArgb(151,159,173);fill=Primary?Color.FromArgb(226,232,243):Color.FromArgb(246,248,252);border=Color.FromArgb(220,225,235);}else if(hover && !Navigation){fill=Primary?Color.FromArgb(0,72,228):Color.FromArgb(237,243,255);}UiDraw.Box(g,new RectangleF(.7f*u,.7f*u,Width-1.4f*u,Height-1.4f*u),fill,Quiet||Navigation?Color.Empty:border,7*u,(Selected?1.2f:.8f)*u);
            int icon=(int)(19*u),gap=(int)(9*u);int textWidth=TextRenderer.MeasureText(Text,Font).Width;int total=textWidth+(String.IsNullOrEmpty(Glyph)?0:icon+gap);int x=Navigation?(int)(15*u):Math.Max((int)(8*u),(Width-total)/2);if(!String.IsNullOrEmpty(Glyph)){UiDraw.Icon(g,Glyph,new RectangleF(x,(Height-icon)/2,icon,icon),ink);x+=icon+gap;}UiDraw.Text(g,Text,Font,ink,new Rectangle(x,0,Math.Max(0,Width-x-(int)(8*u)),Height),TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(4,4,Width-8,Height-8),ink,fill);
        }
    }
    public class ModeOption : RadioButton {
        public string Glyph{get;set;} string description;public string Description{get{return description;}set{if(description==value)return;description=value;Invalidate();}}
        public ModeOption(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Appearance=Appearance.Button;FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;BackColor=Color.White;Font=UiDraw.Font(10.2f,true);}
        protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;float u=UiDraw.Unit(this);g.Clear(BackColor);UiDraw.Box(g,new RectangleF(u,u,Width-2*u,Height-2*u),Checked?Color.FromArgb(236,243,255):Color.FromArgb(253,254,255),Checked?UiDraw.Blue:UiDraw.Line,8*u,(Checked?1.15f:.8f)*u);Color ink=Enabled?UiDraw.Ink:Color.FromArgb(123,132,146);UiDraw.Icon(g,Glyph,new RectangleF(15*u,18*u,24*u,24*u),ink);UiDraw.Text(g,Text,Font,ink,new Rectangle((int)(48*u),(int)(10*u),Math.Max(0,Width-(int)(78*u)),(int)(36*u)),TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);using(var p=new Pen(Checked?UiDraw.Blue:Color.FromArgb(151,160,176),1.3f*u))g.DrawEllipse(p,Width-31*u,20*u,17*u,17*u);if(Checked)using(var b=new SolidBrush(UiDraw.Blue))g.FillEllipse(b,Width-27.5f*u,23.5f*u,10*u,10*u);using(var f=UiDraw.PixelFont(8.3f,false,u))UiDraw.Text(g,Description,f,ink,new Rectangle((int)(15*u),(int)(49*u),Width-(int)(27*u),Height-(int)(51*u)),TextFormatFlags.Top|TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(5,5,Width-10,Height-10));}
    }
    public class SessionSwitch : CheckBox {
        public string Glyph{get;set;}string description;public string Description{get{return description;}set{if(description==value)return;description=value;Invalidate();}}
        public SessionSwitch(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);Cursor=Cursors.Hand;Font=UiDraw.Font(10.4f,true);BackColor=Color.White;}
        protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;float u=UiDraw.Unit(this);g.Clear(BackColor);Color ink=Enabled?UiDraw.Ink:Color.FromArgb(139,146,158);UiDraw.Icon(g,Glyph,new RectangleF(14*u,(Height-24*u)/2,24*u,24*u),ink);UiDraw.Text(g,Text,Font,ink,new Rectangle((int)(60*u),(int)(7*u),Width-(int)(124*u),(int)(24*u)));using(var f=UiDraw.PixelFont(8.8f,false,u))UiDraw.Text(g,Description,f,UiDraw.Muted,new Rectangle((int)(60*u),(int)(31*u),Width-(int)(124*u),(int)(20*u)));float w=40*u,h=21*u,x=Width-55*u,y=(Height-h)/2;UiDraw.Box(g,new RectangleF(x,y,w,h),Checked?(Enabled?UiDraw.Blue:Color.FromArgb(135,163,224)):Color.FromArgb(196,202,213),Color.Empty,h/2,0);using(var b=new SolidBrush(Color.White))g.FillEllipse(b,Checked?x+w-h+2*u:x+2*u,y+2*u,h-4*u,h-4*u);if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(4,4,Width-8,Height-8));}
    }
    public class ProfilePicker : Control {
        public readonly List<Profile> Items=new List<Profile>();int selected=-1;
        readonly ContextMenuStrip menu=new ContextMenuStrip();
        public event EventHandler SelectedIndexChanged;
        public int SelectedIndex {get{return selected;}set{if(value==selected)return;if(value<0 || value>=Items.Count)throw new ArgumentOutOfRangeException("value");selected=value;Invalidate();if(SelectedIndexChanged!=null)SelectedIndexChanged(this,EventArgs.Empty);}}
        public object SelectedItem {get{return selected>=0?Items[selected]:null;}set{int index=Items.IndexOf((Profile)value);if(index>=0)SelectedIndex=index;}}
        public ProfilePicker(){DoubleBuffered=true;SetStyle(ControlStyles.Selectable|ControlStyles.ResizeRedraw,true);TabStop=true;Cursor=Cursors.Hand;Font=UiDraw.Font(10.5f);BackColor=Color.White;AccessibleRole=AccessibleRole.ComboBox;AccessibleName=L10n.T("平板分辨率预设");}
        protected override void OnClick(EventArgs e){base.OnClick(e);if(menu.Visible){menu.Close();return;}while(menu.Items.Count>0){var item=menu.Items[0];menu.Items.RemoveAt(0);item.Dispose();}for(int i=0;i<Items.Count;i++){int index=i;var item=new ToolStripMenuItem(L10n.T(Items[i].Name)){Checked=i==selected};item.Click+=(s,args)=>SelectedIndex=index;menu.Items.Add(item);}menu.Show(this,new Point(0,Height));}
        protected override void Dispose(bool disposing){if(disposing)menu.Dispose();base.Dispose(disposing);}
        protected override void OnKeyDown(KeyEventArgs e){if(e.KeyCode==Keys.Space || e.KeyCode==Keys.Enter){OnClick(EventArgs.Empty);e.Handled=true;}else if(e.KeyCode==Keys.Up || e.KeyCode==Keys.Down){SelectedIndex=Math.Max(0,Math.Min(Items.Count-1,SelectedIndex+(e.KeyCode==Keys.Down?1:-1)));e.Handled=true;}base.OnKeyDown(e);}
        protected override bool IsInputKey(Keys keyData){return keyData==Keys.Up || keyData==Keys.Down || base.IsInputKey(keyData);}
        protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;float u=UiDraw.Unit(this);g.Clear(Parent==null?UiDraw.Canvas:Parent.BackColor);UiDraw.Box(g,new RectangleF(u/2,u/2,Width-u,Height-u),Color.FromArgb(253,254,255),UiDraw.Line,6*u,u);var p=SelectedItem as Profile;UiDraw.Text(g,p==null?"":p.Width+" × "+p.Height,Font,Enabled?UiDraw.Ink:UiDraw.Muted,new Rectangle((int)(14*u),0,Width-(int)(42*u),Height));UiDraw.Icon(g,"chevron",new RectangleF(Width-28*u,(Height-16*u)/2,16*u,16*u),UiDraw.Muted);if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(4,4,Width-8,Height-8));}
    }
    public class ValueBox : Label {
        public ValueBox(){DoubleBuffered=true;Font=UiDraw.Font(10.5f);AccessibleName=L10n.T("当前桌面缩放");}
        protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;float u=UiDraw.Unit(this);g.Clear(Parent==null?UiDraw.Canvas:Parent.BackColor);UiDraw.Box(g,new RectangleF(u/2,u/2,Width-u,Height-u),Color.FromArgb(253,254,255),UiDraw.Line,6*u,u);UiDraw.Text(g,Text,Font,UiDraw.Ink,ClientRectangle,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
    }
    public class Surface : Panel {
        public int Radius=8;
        public Surface(){DoubleBuffered=true;BackColor=Color.White;SetStyle(ControlStyles.ResizeRedraw,true);}
        protected override void OnPaintBackground(PaintEventArgs e){e.Graphics.Clear(Parent==null?UiDraw.Canvas:Parent.BackColor);float u=UiDraw.Unit(this);UiDraw.Box(e.Graphics,new RectangleF(.6f*u,.6f*u,Width-1.2f*u,Height-1.2f*u),BackColor,UiDraw.Line,Radius*u,.8f*u);}
    }
    public class StateBadge : Label {
        public StateBadge(){AutoSize=false;TextAlign=ContentAlignment.MiddleCenter;Font=UiDraw.Font(9f,true);ForeColor=UiDraw.Muted;BackColor=UiDraw.Canvas;}
        protected override void OnPaint(PaintEventArgs e){float u=UiDraw.Unit(this);e.Graphics.Clear(BackColor);UiDraw.Box(e.Graphics,new RectangleF(0,0,Width-1,Height-1),Color.FromArgb(228,232,239),Color.Empty,Height/2,0);UiDraw.Text(e.Graphics,Text,Font,ForeColor,ClientRectangle,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}
    }
    public class StatusBand : Control {
        bool agentOnline,relayOnline;string subtitle=L10n.T("正在读取后台服务状态");
        public bool AgentOnline{get{return agentOnline;}set{if(agentOnline==value)return;agentOnline=value;Invalidate();}}
        public bool RelayOnline{get{return relayOnline;}set{if(relayOnline==value)return;relayOnline=value;Invalidate();}}
        public string Subtitle{get{return subtitle;}set{if(subtitle==value)return;subtitle=value;Invalidate();}}
        public StatusBand(){DoubleBuffered=true;BackColor=Color.White;SetStyle(ControlStyles.ResizeRedraw,true);AccessibleName=L10n.T("本机电脑与服务状态");}
        protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;float u=UiDraw.Unit(this);g.Clear(UiDraw.Canvas);UiDraw.Box(g,new RectangleF(u/2,u/2,Width-u,Height-u),Color.FromArgb(253,254,255),UiDraw.Line,9*u,.8f*u);UiDraw.Icon(g,"monitor",new RectangleF(27*u,22*u,39*u,37*u),UiDraw.Ink);using(var f=UiDraw.PixelFont(15,true,u))UiDraw.Text(g,L10n.T("本机电脑"),f,UiDraw.Ink,new Rectangle((int)(94*u),(int)(14*u),(int)(210*u),(int)(28*u)));using(var f=UiDraw.PixelFont(10.2f,false,u))UiDraw.Text(g,Subtitle,f,UiDraw.Muted,new Rectangle((int)(94*u),(int)(43*u),(int)(215*u),(int)(24*u)));float divider=Math.Min(316*u,Width*.41f);using(var p=new Pen(UiDraw.Line,u))g.DrawLine(p,divider,20*u,divider,Height-20*u);DrawDot(g,divider+31*u,Height/2,AgentOnline,AgentOnline?L10n.T("服务正常"):L10n.T("服务未连接"),u);DrawDot(g,Math.Min(divider+166*u,Width-192*u),Height/2,RelayOnline,RelayOnline?L10n.T("服务器已连接"):L10n.T("服务器连接中"),u);}
        static void DrawDot(Graphics g,float x,float y,bool good,string text,float u){using(var b=new SolidBrush(good?Color.FromArgb(16,170,67):Color.FromArgb(169,177,190)))g.FillEllipse(b,x,y-5.5f*u,11*u,11*u);using(var f=UiDraw.PixelFont(10.6f,false,u))UiDraw.Text(g,text,f,UiDraw.Ink,new Rectangle((int)(x+22*u),(int)(y-15*u),(int)(166*u),(int)(30*u)));}
    }
    public class ComponentList : Control {
        public ComponentRecord[] Items=new ComponentRecord[0];
        public ComponentList(){DoubleBuffered=true;BackColor=Color.White;SetStyle(ControlStyles.ResizeRedraw,true);AccessibleName=L10n.T("组件与运行状态");}
        protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;float u=UiDraw.Unit(this);UiDraw.Box(g,new RectangleF(u/2,u/2,Width-u,Height-u),Color.FromArgb(253,254,255),UiDraw.Line,8*u,.75f*u);float row=Height/3f;for(int i=0;i<Items.Length && i<3;i++){var c=Items[i];float y=i*row;if(i>0)using(var pen=new Pen(UiDraw.Line,.75f*u))g.DrawLine(pen,13*u,y,Width-13*u,y);UiDraw.Icon(g,c.Glyph,new RectangleF(14*u,y+18*u,24*u,24*u),UiDraw.Ink);using(var f=UiDraw.PixelFont(10.1f,true,u))UiDraw.Text(g,c.Name,f,UiDraw.Ink,new Rectangle((int)(52*u),(int)(y+13*u),Width-(int)(60*u),(int)(24*u)));using(var f=UiDraw.PixelFont(8.5f,false,u))UiDraw.Text(g,c.Version,f,UiDraw.Muted,new Rectangle((int)(52*u),(int)(y+39*u),Width-(int)(58*u),(int)(22*u)));using(var f=UiDraw.PixelFont(8.3f,false,u)){int w=TextRenderer.MeasureText(c.Status,f).Width+(int)(12*u);float x=Width-w-13*u;UiDraw.Box(g,new RectangleF(x,y+16*u,w,21*u),c.Healthy?Color.FromArgb(223,245,231):Color.FromArgb(234,237,243),Color.Empty,7*u,0);UiDraw.Text(g,c.Status,f,c.Healthy?Color.FromArgb(30,116,57):UiDraw.Muted,new Rectangle((int)x,(int)(y+16*u),w,(int)(21*u)),TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);}}}
    }
}


