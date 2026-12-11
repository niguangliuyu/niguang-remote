using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace Niguang {
    internal static class DesktopPageFonts {internal static readonly Font Regular=new Font("Microsoft YaHei UI",14,FontStyle.Regular,GraphicsUnit.Pixel),Small=new Font("Microsoft YaHei UI",13,FontStyle.Regular,GraphicsUnit.Pixel),Hint=new Font("Microsoft YaHei UI",15,FontStyle.Regular,GraphicsUnit.Pixel),Title=new Font("Microsoft YaHei UI",22,FontStyle.Bold,GraphicsUnit.Pixel),Strong=new Font("Microsoft YaHei UI",14,FontStyle.Bold,GraphicsUnit.Pixel);}
    internal static class DesktopPageText {
        public static void Draw(Graphics g,string text,Font font,Rectangle bounds,Color ink,bool center=true,bool middle=true,bool wrap=false){
            if(bounds.Width<=0||bounds.Height<=0)return;
            var saved=g.Save();try{g.CompositingMode=CompositingMode.SourceOver;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                using(var format=new StringFormat(StringFormat.GenericDefault)){format.Alignment=center?StringAlignment.Center:StringAlignment.Near;format.LineAlignment=middle?StringAlignment.Center:StringAlignment.Near;format.Trimming=StringTrimming.EllipsisCharacter;if(!wrap)format.FormatFlags|=StringFormatFlags.NoWrap;using(var brush=new SolidBrush(ink))g.DrawString(text??"",font,brush,bounds,format);}
            }finally{g.Restore(saved);}
        }
    }
    internal class DesktopPageLabel : Label {
        public DesktopPageLabel(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);}
        protected override void OnPaint(PaintEventArgs e){e.Graphics.Clear(BackColor.A==255?BackColor:Parent.BackColor);DesktopPageText.Draw(e.Graphics,Text,Font,ClientRectangle,ForeColor,TextAlign==ContentAlignment.MiddleCenter||TextAlign==ContentAlignment.TopCenter,true);}
    }
    internal sealed class DesktopPageNotice : DesktopPageLabel {
        protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent==null?Color.FromArgb(245,247,252):Parent.BackColor);if(Width<2||Height<2)return;using(var path=PageButton.Rounded(new Rectangle(0,0,Width-1,Height-1),18))using(var fill=new SolidBrush(BackColor))g.FillPath(fill,path);DesktopPageText.Draw(g,Text,Font,new Rectangle(8,0,Width-16,Height),ForeColor);}
    }
    // Pagination owns only an in-memory catalog. It cannot reposition, rename,
    // move or delete a Shell item, and has no network/relay API.
    internal sealed class DesktopPages {
        public readonly List<DesktopIcons.CatalogItem> Items=new List<DesktopIcons.CatalogItem>();
        public int Page{get;private set;}public int Capacity{get;private set;}
        public int Count{get{return Math.Max(1,(int)(((long)Items.Count+Capacity-1)/Capacity));}}
        public DesktopPages(){Capacity=1;}
        public void SetCapacity(int value){if(value<1||value>4096)throw new ArgumentOutOfRangeException("value");if(value==Capacity)return;string first=Visible().Select(i=>i.Identity).FirstOrDefault();Capacity=value;if(first!=null)Page=Math.Max(0,Items.FindIndex(i=>i.Identity==first))/Capacity;Clamp();}
        public void Replace(IEnumerable<DesktopIcons.CatalogItem> source){var fresh=source.ToList();if(fresh.Any(i=>i==null||String.IsNullOrEmpty(i.Identity))||fresh.Select(i=>i.Identity).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=fresh.Count)throw new ArgumentException("桌面项目标识重复或缺失");var map=fresh.ToDictionary(i=>i.Identity,StringComparer.OrdinalIgnoreCase);var ordered=Items.Where(i=>map.ContainsKey(i.Identity)).Select(i=>map[i.Identity]).ToList();var known=new HashSet<string>(ordered.Select(i=>i.Identity),StringComparer.OrdinalIgnoreCase);ordered.AddRange(fresh.Where(i=>!known.Contains(i.Identity)).OrderBy(i=>i.Name,StringComparer.CurrentCultureIgnoreCase).ThenBy(i=>i.Identity,StringComparer.OrdinalIgnoreCase));Items.Clear();Items.AddRange(ordered);Clamp();}
        void Clamp(){Page=Math.Max(0,Math.Min(Page,Count-1));}
        public bool Turn(int delta){int before=Page;Page=(int)Math.Max(0L,Math.Min((long)Count-1,(long)Page+delta));return before!=Page;}
        public IEnumerable<DesktopIcons.CatalogItem> Visible(){return Items.Skip(Page*Capacity).Take(Capacity);}
    }
    internal sealed class DesktopPageGrid {
        public readonly int Columns,Rows,Capacity;public readonly Rectangle Body,Footer;
        public DesktopPageGrid(Size size){if(size.Width<480||size.Height<320)throw new InvalidOperationException("图标分页工作区过小");Body=new Rectangle(24,94,size.Width-48,size.Height-190);Footer=new Rectangle(24,size.Height-86,size.Width-48,82);Columns=Math.Max(1,Math.Min(16,Body.Width/100));Rows=Math.Max(1,Math.Min(8,Body.Height/100));Capacity=Columns*Rows;}
        public Rectangle Cell(int index){int w=Body.Width/Columns,h=Body.Height/Rows;return new Rectangle(Body.Left+(index%Columns)*w,Body.Top+(index/Columns)*h,w-8,h-6);}
    }
    internal sealed class PageButton : Button {
        public bool Accent,IconTile;public Image Glyph;public string Symbol;public Action<int> Horizontal;bool hover;
        public PageButton(){SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;Cursor=Cursors.Hand;Font=DesktopPageFonts.Regular;}
        protected override void OnMouseEnter(EventArgs e){hover=true;Invalidate();base.OnMouseEnter(e);}protected override void OnMouseLeave(EventArgs e){hover=false;Invalidate();base.OnMouseLeave(e);}
        protected override void WndProc(ref Message m){if(IconTile&&m.Msg==0x20e&&Horizontal!=null){Horizontal((short)((m.WParam.ToInt64()>>16)&65535));return;}base.WndProc(ref m);}
        protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Parent==null?Color.FromArgb(245,247,252):Parent.BackColor);var ink=!Enabled?Color.FromArgb(151,164,186):Accent?Color.White:Color.FromArgb(24,31,43);
            if(!IconTile||hover||Focused)using(var path=Rounded(new Rectangle(1,1,Width-3,Height-3),IconTile?14:12)){using(var fill=new SolidBrush(!Enabled?Color.FromArgb(237,241,248):Accent?Color.FromArgb(15,88,255):hover||IconTile?Color.FromArgb(222,234,255):Color.White))g.FillPath(fill,path);if(!IconTile&&!Accent)using(var p=new Pen(Color.FromArgb(207,218,236)))g.DrawPath(p,path);}
            if(IconTile){int x=(Width-44)/2;if(Glyph!=null){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(Glyph,new Rectangle(x,10,44,44));}else using(var p=new Pen(Color.FromArgb(90,122,176),1.7f)){g.DrawRectangle(p,x+9,15,27,34);g.DrawLine(p,x+15,28,x+30,28);g.DrawLine(p,x+15,36,x+30,36);}DesktopPageText.Draw(g,Text,Font,new Rectangle(4,58,Width-8,Math.Max(1,Math.Min(40,Height-58))),Color.FromArgb(24,31,43),true,false,true);}
            else{int left=0;if(Symbol=="refresh"){using(var p=new Pen(ink,1.5f)){g.DrawArc(p,14,(Height-20)/2,20,20,35,295);g.DrawLine(p,32,(Height-20)/2+1,33,(Height-20)/2+8);g.DrawLine(p,33,(Height-20)/2+8,26,(Height-20)/2+7);}left=30;}else if(Symbol=="left"||Symbol=="right"){using(var p=new Pen(ink,2)){int c=Width/2,y=Height/2,d=Symbol=="right"?1:-1;g.DrawLines(p,new[]{new Point(c-d*3,y-7),new Point(c+d*4,y),new Point(c-d*3,y+7)});}return;}DesktopPageText.Draw(g,Text,Font,new Rectangle(left+4,2,Width-left-8,Height-4),ink);}
            if(Focused)ControlPaint.DrawFocusRectangle(g,new Rectangle(5,5,Width-11,Height-11));}
        internal static GraphicsPath Rounded(Rectangle r,int radius){var p=new GraphicsPath();p.AddArc(r.Left,r.Top,radius,radius,180,90);p.AddArc(r.Right-radius,r.Top,radius,radius,270,90);p.AddArc(r.Right-radius,r.Bottom-radius,radius,radius,0,90);p.AddArc(r.Left,r.Bottom-radius,radius,radius,90,90);p.CloseFigure();return p;}
    }
    internal sealed class PageSwipeSurface : Panel {
        public Action<int> Turn;Point down;bool held;int wheel;DateTime packet,last;
        public PageSwipeSurface(){DoubleBuffered=true;Cursor=Cursors.Hand;AccessibleName=L10n.T("左右滑动翻页");}
        protected override void OnMouseDown(MouseEventArgs e){if(e.Button==MouseButtons.Left){down=e.Location;held=true;Capture=true;}base.OnMouseDown(e);}
        protected override void OnMouseUp(MouseEventArgs e){if(held){held=false;Capture=false;if(Math.Abs(e.X-down.X)>=48&&Math.Abs(e.X-down.X)>Math.Abs(e.Y-down.Y)*2)Turn(e.X<down.X?1:-1);}base.OnMouseUp(e);}
        protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)held=false;base.OnMouseCaptureChanged(e);}
        internal void HorizontalWheel(int delta){var now=DateTime.UtcNow;if((now-packet).TotalMilliseconds>300)wheel=0;packet=now;wheel+=delta;if(Math.Abs(wheel)>=80&&(now-last).TotalMilliseconds>=350){Turn(wheel>0?1:-1);last=now;wheel=0;}}
        protected override void WndProc(ref Message m){if(m.Msg==0x20e){HorizontalWheel((short)((m.WParam.ToInt64()>>16)&65535));return;}base.WndProc(ref m);}
    }
    internal sealed class PagedDesktopWindow : Form {
        readonly DesktopPages pages;readonly Func<List<DesktopIcons.CatalogItem>> read;readonly DesktopIconCache cache;readonly bool ownsCache;readonly Action<string,IntPtr> open;readonly Action opened;
        readonly List<PageButton> items=new List<PageButton>();readonly ToolTip tips=new ToolTip();
        readonly Label title=new DesktopPageLabel(),detail=new DesktopPageLabel(),notice=new DesktopPageNotice(),page=new DesktopPageLabel();readonly PageButton refresh=new PageButton(),back=new PageButton(),next=new PageButton();readonly PageSwipeSurface swipe=new PageSwipeSurface();
        DateTime lastOpen;bool arranging;public bool Popup{get;private set;}public int RenderedCount{get{return items.Count(b=>b.Visible);}}public string ErrorText{get;private set;}
        public PagedDesktopWindow(DesktopPages pages,Func<List<DesktopIcons.CatalogItem>> read,Func<DesktopIcons.CatalogItem,Bitmap> icon,Action<string,IntPtr> open,bool popup,Action opened,DesktopIconCache sharedCache=null){
            this.pages=pages;this.read=read;cache=sharedCache??new DesktopIconCache(icon);ownsCache=sharedCache==null;cache.Ready+=IconReady;this.open=open;this.opened=opened;Popup=popup;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;ShowInTaskbar=false;BackColor=Color.FromArgb(245,247,252);DoubleBuffered=true;KeyPreview=true;Text=L10n.T("图标桌面");
            title.Text=L10n.T("桌面");title.Font=DesktopPageFonts.Title;title.ForeColor=Color.FromArgb(24,31,43);detail.Font=DesktopPageFonts.Small;detail.ForeColor=Color.FromArgb(96,110,134);notice.Text=L10n.T("已自动启用图标分页");notice.Font=DesktopPageFonts.Small;notice.ForeColor=Color.FromArgb(15,88,255);notice.BackColor=Color.FromArgb(221,234,255);notice.TextAlign=ContentAlignment.MiddleCenter;notice.AutoEllipsis=true;page.BackColor=Color.White;page.TextAlign=ContentAlignment.MiddleCenter;page.ForeColor=Color.FromArgb(24,31,43);page.Font=DesktopPageFonts.Strong;
            refresh.Text=L10n.T("刷新");refresh.Symbol="refresh";refresh.AccessibleName=refresh.Text;refresh.Click+=(s,e)=>RefreshCatalog();back.Symbol="left";next.Symbol="right";next.Accent=true;back.AccessibleName=L10n.T("上一页");next.AccessibleName=L10n.T("下一页");back.Click+=(s,e)=>Turn(-1);next.Click+=(s,e)=>Turn(1);swipe.Turn=Turn;
            Controls.AddRange(new Control[]{title,detail,notice,refresh,swipe});swipe.Controls.AddRange(new Control[]{back,next,page});Resize+=(s,e)=>Arrange();VisibleChanged+=(s,e)=>{if(Visible)Arrange();};KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Right||e.KeyCode==Keys.PageDown){Turn(1);e.Handled=true;}if(e.KeyCode==Keys.Left||e.KeyCode==Keys.PageUp){Turn(-1);e.Handled=true;}if(e.KeyCode==Keys.F5){RefreshCatalog();e.Handled=true;}if(e.KeyCode==Keys.Escape&&Popup)Hide();};
            if(popup)Deactivate+=(s,e)=>Hide();
        }
        protected override CreateParams CreateParams{get{var p=base.CreateParams;if(Popup)p.ExStyle|=0x80;return p;}}
        public void RefreshCatalog(){try{pages.Replace(read());cache.Clear();ErrorText=null;Arrange();}catch{ErrorText=L10n.T("读取桌面失败，请刷新后重试");detail.Text=ErrorText;}}
        public void Turn(int value){if(pages.Turn(value)){ErrorText=null;Arrange();}}
        internal void Synchronize(){Arrange();}
        internal void OpenVisible(int index){var entry=pages.Visible().ElementAt(index);if((DateTime.UtcNow-lastOpen).TotalMilliseconds<700)return;lastOpen=DateTime.UtcNow;try{open(entry.Identity,Handle);ErrorText=null;if(opened!=null)opened();}catch{ErrorText=L10n.T("无法打开，请刷新后重试");detail.Text=ErrorText;}}
        void IconReady(string key){if(IsDisposed||Disposing||!IsHandleCreated)return;try{BeginInvoke((Action)(()=>{if(IsDisposed||Disposing)return;foreach(var button in items)if(button.Visible&&Object.Equals(button.Tag,key)){var old=button.Glyph;button.Glyph=cache.Clone(key);if(old!=null)old.Dispose();button.Invalidate();}}));}catch(InvalidOperationException){}}
        void Arrange(){if(arranging||ClientSize.Width<480||ClientSize.Height<320)return;arranging=true;SuspendLayout();try{
            var grid=new DesktopPageGrid(ClientSize);pages.SetCapacity(grid.Capacity);int titleWidth=Math.Max(66,TextRenderer.MeasureText(title.Text,title.Font).Width+4);title.Bounds=new Rectangle(76,8,titleWidth,30);detail.Bounds=new Rectangle(76,43,Math.Max(80,ClientSize.Width-380),21);refresh.Bounds=new Rectangle(ClientSize.Width-290,16,108,40);int noticeLeft=76+titleWidth+22,noticeRoom=refresh.Left-noticeLeft-16;notice.Visible=ClientSize.Width>=820&&noticeRoom>=100;notice.Bounds=new Rectangle(noticeLeft,10,Math.Max(1,Math.Min(noticeRoom,Math.Max(160,TextRenderer.MeasureText(notice.Text,notice.Font).Width+20))),28);
            swipe.Bounds=grid.Footer;int center=swipe.Width/2;back.Bounds=new Rectangle(center-148,4,44,40);next.Bounds=new Rectangle(center+104,4,44,40);page.Bounds=new Rectangle(center-94,0,188,26);back.Enabled=pages.Page>0;next.Enabled=pages.Page+1<pages.Count;page.Text=String.Format(L10n.T("第 {0} / {1} 页"),pages.Page+1,pages.Count);detail.Text=ErrorText??String.Format(L10n.T("{0} 个项目"),pages.Items.Count);
            var visible=pages.Visible().ToList();while(items.Count<visible.Count){int index=items.Count;var button=new PageButton{IconTile=true,TabIndex=index};button.Click+=(s,e)=>OpenVisible(index);button.Horizontal=swipe.HorizontalWheel;items.Add(button);Controls.Add(button);}
            for(int i=0;i<items.Count;i++){var button=items[i];var old=button.Glyph;button.Glyph=null;if(old!=null)old.Dispose();if(i>=visible.Count){button.Visible=false;button.Tag=null;continue;}var entry=visible[i];button.Bounds=grid.Cell(i);button.Text=entry.Name;button.AccessibleName=entry.Name;button.Tag=entry.Identity;button.Glyph=cache.Clone(entry.Identity);tips.SetToolTip(button,entry.Name);button.Visible=true;}
            if(Visible&&IsHandleCreated)cache.Request(visible);swipe.Paint-=PaintSwipe;swipe.Paint+=PaintSwipe;swipe.Invalidate();Invalidate();
        }finally{ResumeLayout(false);arranging=false;}}
        void PaintSwipe(object sender,PaintEventArgs e){var g=e.Graphics;g.Clear(BackColor);g.SmoothingMode=SmoothingMode.AntiAlias;int center=swipe.Width/2;using(var path=PageButton.Rounded(new Rectangle(center-160,1,320,48),24))using(var fill=new SolidBrush(Color.White))g.FillPath(fill,path);int dots=Math.Min(7,pages.Count),start=Math.Max(0,Math.Min(pages.Page-3,pages.Count-dots));for(int n=0;n<dots;n++)using(var brush=new SolidBrush(start+n==pages.Page?Color.FromArgb(15,88,255):Color.FromArgb(207,218,237)))g.FillEllipse(brush,center-(dots*14-6)/2+n*14,33,7,7);DesktopPageText.Draw(g,L10n.T("左右滑动翻页，点击图标打开"),DesktopPageFonts.Hint,new Rectangle(0,54,swipe.Width,27),Color.FromArgb(65,82,108));}
        protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);using(var p=new Pen(Color.FromArgb(207,218,236)))e.Graphics.DrawLine(p,0,71,Width,71);using(var p=new Pen(Color.FromArgb(15,88,255),1.8f)){e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;e.Graphics.DrawRectangle(p,29,22,25,18);e.Graphics.DrawLine(p,42,40,42,45);e.Graphics.DrawLine(p,33,46,51,46);}if(!pages.Items.Any())DesktopPageText.Draw(e.Graphics,L10n.T("桌面暂无项目"),DesktopPageFonts.Regular,new Rectangle(24,100,Width-48,Height-200),Color.FromArgb(110,128,154));}
        protected override void WndProc(ref Message m){if(m.Msg==0x20e){long p=m.LParam.ToInt64();var point=PointToClient(new Point((short)(p&65535),(short)((p>>16)&65535)));if(point.Y>=72){swipe.HorizontalWheel((short)((m.WParam.ToInt64()>>16)&65535));return;}}base.WndProc(ref m);}
        protected override void Dispose(bool disposing){if(disposing){cache.Ready-=IconReady;tips.Dispose();foreach(var button in items)if(button.Glyph!=null){button.Glyph.Dispose();button.Glyph=null;}if(ownsCache)cache.Dispose();}base.Dispose(disposing);}
    }
    // This attaches only OUR child window to the existing Shell view. It never
    // reparents/hides Explorer, changes icons or creates another display.
    internal sealed class PagedDesktopHost : IDisposable {
        [DllImport("user32.dll",SetLastError=true)]static extern IntPtr SetParent(IntPtr child,IntPtr parent);
        [DllImport("user32.dll")]static extern bool IsWindow(IntPtr handle);
        [DllImport("user32.dll")]static extern IntPtr GetParent(IntPtr handle);
        [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr handle,uint command);
        [DllImport("user32.dll",SetLastError=true)]static extern bool SetWindowPos(IntPtr handle,IntPtr after,int x,int y,int width,int height,uint flags);
        [DllImport("user32.dll")]static extern int MapWindowPoints(IntPtr from,IntPtr to,ref Point point,uint count);
        readonly IntPtr parent;readonly Rectangle work;readonly PagedDesktopWindow desktop;PagedDesktopWindow popup;readonly DesktopPages pages=new DesktopPages();readonly DesktopIconCache cache;readonly Func<List<DesktopIcons.CatalogItem>> read;readonly Action<string,IntPtr> open;bool disposed;
        public PagedDesktopHost(Rectangle work,IntPtr surface,Func<List<DesktopIcons.CatalogItem>> read,Func<DesktopIcons.CatalogItem,Bitmap> icon,Action<string,IntPtr> open){
            this.work=work;this.read=read;this.open=open;cache=new DesktopIconCache(icon);parent=surface;if(parent==IntPtr.Zero||!IsWindow(parent)){cache.Dispose();throw new InvalidOperationException("找不到 Windows 桌面视图");}
            try{pages.Replace(read());desktop=new PagedDesktopWindow(pages,read,icon,open,false,null,cache){TopLevel=false,Size=work.Size};var handle=desktop.Handle;SetParent(handle,parent);if(GetParent(handle)!=parent)throw new InvalidOperationException("无法附加图标分页桌面");var origin=work.Location;MapWindowPoints(IntPtr.Zero,parent,ref origin,1);desktop.Location=origin;desktop.Show();RaiseOwnChild();desktop.Update();
            }catch{Dispose();throw;}
        }
        void RaiseOwnChild(){if(GetWindow(desktop.Handle,3)!=IntPtr.Zero&&!SetWindowPos(desktop.Handle,IntPtr.Zero,0,0,0,0,0x13))throw new System.ComponentModel.Win32Exception();}
        public void Maintain(){if(disposed||!IsWindow(parent)||desktop.IsDisposed||!desktop.IsHandleCreated||GetParent(desktop.Handle)!=parent)throw new InvalidOperationException("Windows 桌面已重启，已撤去分页桌面并保留原排列备份");RaiseOwnChild();}
        internal void ShowPages(){if(popup==null||popup.IsDisposed){popup=new PagedDesktopWindow(pages,read,null,open,true,()=>popup.Hide(),cache){Bounds=work};popup.VisibleChanged+=(s,e)=>{if(!popup.Visible&&!disposed&&!desktop.IsDisposed&&desktop.IsHandleCreated)desktop.BeginInvoke((Action)(()=>{if(!disposed&&!desktop.IsDisposed)desktop.Synchronize();}));};}popup.Bounds=work;popup.Synchronize();popup.Show();popup.Activate();}
        internal PagedDesktopWindow DesktopWindow{get{return desktop;}}internal PagedDesktopWindow PopupWindow{get{return popup;}}
        // Detach only our hidden child before WinForms destroys a foreign-parented form.
        public void Dispose(){if(disposed)return;disposed=true;if(popup!=null)popup.Dispose();if(desktop!=null){if(desktop.IsHandleCreated){desktop.Hide();SetParent(desktop.Handle,IntPtr.Zero);}desktop.Dispose();}cache.Dispose();}
    }
}
