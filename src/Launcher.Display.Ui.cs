using System;
using System.Drawing;
using System.Windows.Forms;
namespace Niguang {
    public sealed partial class Launcher {
        readonly Label physicalTitle=new Label(),physicalHint=new Label(),wallpaperFile=new Label();
        readonly DisplayChoice[] physicalChoices={new DisplayChoice(),new DisplayChoice(),new DisplayChoice(),new DisplayChoice()};
        const int OptionsHeight=924;
        void BuildPhysicalDisplay(){
            LabelStyle(physicalTitle,L10n.T("电脑实体屏"),11.2f,true);options.Controls.Add(physicalTitle);
            LabelStyle(physicalHint,L10n.T("点击选择，待命时可切换；选择后立即保存。"),8.5f);options.Controls.Add(physicalHint);
            string[] modes={"desktop","black","wallpaper","wallpaper-preview"};
            string[] titles={"显示远控桌面","关闭实体屏","显示指定壁纸","壁纸试运行"};
            string[] descriptions={"电脑正常显示桌面内容。","电脑屏幕关闭，远控画面正常。","电脑显示壁纸，远控使用独立桌面。","随远控试看；点击退出会结束本轮。"};
            string[] icons={"monitor","screen-off","image","play"};
            for(int i=0;i<physicalChoices.Length;i++){
                var choice=physicalChoices[i];choice.Text=L10n.T(titles[i]);choice.Description=L10n.T(descriptions[i]);choice.Glyph=icons[i];choice.AccessibleName=choice.Text;choice.AccessibleDescription=choice.Description;options.Controls.Add(choice);
                string mode=modes[i];choice.Click+=async(s,e)=>await ChoosePhysical(mode);
            }
            chooseWallpaper.Glyph="image";chooseWallpaper.Text=L10n.T("选择壁纸");chooseWallpaper.Click+=async(s,e)=>{
                using(var dialog=new OpenFileDialog{Title=L10n.T("选择实体屏壁纸"),Filter=L10n.T("图片|*.png;*.jpg;*.jpeg;*.bmp;*.webp|所有文件|*.*")}){
                    if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                    try{
                        if(new System.IO.FileInfo(dialog.FileName).Length>64*1024*1024)throw new ArgumentException(L10n.T("图片超过 64 MB，请另选图片或先缩小尺寸"));
                        var image=WallpaperAssets.Normalize(System.IO.File.ReadAllBytes(dialog.FileName));
                        // Selecting an asset preserves the confirmed display policy.
                        string mode=current!=null&&current.BlackScreenOnRemote?"black":current!=null&&current.WallpaperOnRemote?(current.WallpaperPreview?"wallpaper-preview":"wallpaper"):"desktop";
                        await ChoosePhysical(mode,image,System.IO.Path.GetFileName(dialog.FileName));
                    }catch(Exception error){MessageBox.Show(this,error.Message,L10n.T("壁纸图片"),MessageBoxButtons.OK,MessageBoxIcon.Information);}
                }
            };options.Controls.Add(chooseWallpaper);
            LabelStyle(wallpaperFile,"",8.5f);wallpaperFile.Tag=L10n.Verbatim;wallpaperFile.AutoEllipsis=true;options.Controls.Add(wallpaperFile);
        }
        void LayoutPhysicalDisplay(float w){
            Place(physicalTitle,18,326,w-36,26);Place(physicalHint,18,353,w-36,24);
            float tile=(w-42)/2;for(int i=0;i<4;i++)Place(physicalChoices[i],16+(i%2)*(tile+10),383+(i/2)*104,tile,96);
            Place(chooseWallpaper,16,595,148,34);Place(wallpaperFile,176,595,w-194,34);
        }
        void RefreshPhysicalDisplay(){
            bool available=!busy&&!awaitingControlResult&&current!=null&&current.State=="idle";
            for(int i=0;i<4;i++)physicalChoices[i].Enabled=available;
            chooseWallpaper.Enabled=available;
            physicalChoices[0].Selected=current!=null&&!current.BlackScreenOnRemote&&!current.WallpaperOnRemote;
            physicalChoices[1].Selected=current!=null&&current.BlackScreenOnRemote;
            physicalChoices[2].Selected=current!=null&&!current.BlackScreenOnRemote&&current.WallpaperOnRemote&&!current.WallpaperPreview;
            physicalChoices[3].Selected=current!=null&&!current.BlackScreenOnRemote&&current.WallpaperOnRemote&&current.WallpaperPreview;
            physicalHint.Text=L10n.T(current==null?"正在读取后台服务状态":current.State=="idle"?"点击选择，待命时可切换；选择后立即保存。":"远控中保持当前显示方案；下方黑屏开关可即时切换。");
            string file=current==null?null:current.WallpaperName;
            wallpaperFile.Text=String.IsNullOrEmpty(file)?L10n.T("尚未选择壁纸"):file;
            if(tips.GetToolTip(wallpaperFile)!=wallpaperFile.Text)tips.SetToolTip(wallpaperFile,wallpaperFile.Text);
        }
    }
    public sealed class DisplayChoice : UiButton {
        string description;bool hover;
        public string Description{get{return description;}set{if(description==value)return;description=value;Invalidate();}}
        public DisplayChoice(){AccessibleRole=AccessibleRole.RadioButton;BackColor=Color.White;Font=UiDraw.Font(9.8f,true);}
        protected override AccessibleObject CreateAccessibilityInstance(){return new ChoiceAccessibility(this);}
        sealed class ChoiceAccessibility : Control.ControlAccessibleObject {
            readonly DisplayChoice owner;
            public ChoiceAccessibility(DisplayChoice owner):base(owner){this.owner=owner;}
            public override void DoDefaultAction(){owner.PerformClick();}
            public override AccessibleStates State{get{return base.State|(owner.Selected?AccessibleStates.Checked:AccessibleStates.None);}}
        }
        protected override void OnMouseEnter(EventArgs e){hover=true;base.OnMouseEnter(e);}
        protected override void OnMouseLeave(EventArgs e){hover=false;base.OnMouseLeave(e);}
        protected override void OnPaint(PaintEventArgs e){
            float u=UiDraw.Unit(this);var g=e.Graphics;g.Clear(BackColor);
            Color fill=Selected?Color.FromArgb(236,243,255):hover&&Enabled?Color.FromArgb(245,248,255):Color.FromArgb(253,254,255);
            Color edge=Selected?UiDraw.Blue:UiDraw.Line,ink=Enabled?UiDraw.Ink:Color.FromArgb(139,146,158);
            UiDraw.Box(g,new RectangleF(u,u,Width-2*u,Height-2*u),fill,edge,8*u,(Selected?1.3f:.8f)*u);
            UiDraw.Icon(g,Glyph,new RectangleF(14*u,14*u,22*u,22*u),Selected?UiDraw.Blue:ink);
            UiDraw.Text(g,Text,Font,ink,new Rectangle((int)(45*u),(int)(7*u),Width-(int)(78*u),(int)(40*u)),TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
            using(var p=new Pen(Selected?UiDraw.Blue:Color.FromArgb(151,160,176),1.2f*u))g.DrawEllipse(p,Width-29*u,16*u,15*u,15*u);if(Selected)using(var b=new SolidBrush(UiDraw.Blue))g.FillEllipse(b,Width-25.5f*u,19.5f*u,8*u,8*u);
            using(var font=UiDraw.PixelFont(8.3f,false,u))UiDraw.Text(g,Description,font,Enabled?UiDraw.Muted:ink,new Rectangle((int)(14*u),(int)(50*u),Width-(int)(28*u),Height-(int)(54*u)),TextFormatFlags.Top|TextFormatFlags.WordBreak|TextFormatFlags.EndEllipsis);
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(5,5,Width-10,Height-10));
        }
    }
}
