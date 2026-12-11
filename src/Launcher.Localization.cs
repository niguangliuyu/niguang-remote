using System;
using System.Drawing;
using System.Windows.Forms;
namespace Niguang {
    public sealed partial class Launcher {
        readonly UiButton languageButton=new UiButton();readonly ContextMenuStrip languageMenu=new ContextMenuStrip();
        void InitLocalization(){
            languageButton.Glyph="language";languageButton.Text=L10n.DisplayName;languageButton.BackColor=Color.FromArgb(242,245,251);languageButton.AccessibleName="Language / 语言";tips.SetToolTip(languageButton,"Language / 语言");sidebar.Controls.Add(languageButton);SetUiFont(languageButton,9.2f,false);
            languageMenu.Font=UiFont(10);languageMenu.BackColor=Color.White;languageMenu.ForeColor=Ink;
            for(int i=0;i<L10n.Codes.Length;i++){string code=L10n.Codes[i];var item=new ToolStripMenuItem(L10n.Names[i]){Tag=code};item.Click+=(s,e)=>{try{L10n.Select(code);}catch(Exception error){MessageBox.Show(this,error.Message,"Language / 语言");}};languageMenu.Items.Add(item);}
            languageMenu.Opening+=(s,e)=>{foreach(ToolStripMenuItem item in languageMenu.Items)item.Checked=(string)item.Tag==L10n.Selected;};
            languageButton.Click+=(s,e)=>{if(languageMenu.Visible)languageMenu.Close();else languageMenu.Show(languageButton,new Point(0,0),ToolStripDropDownDirection.AboveRight);};
            L10n.Changed+=LanguageChanged;FormClosed+=(s,e)=>{L10n.Changed-=LanguageChanged;languageMenu.Dispose();};lastLayoutSize=Size.Empty;LayoutUi();
        }
        void LanguageChanged(object sender,EventArgs e){
            if(IsDisposed||Disposing)return;if(InvokeRequired){BeginInvoke((Action)(()=>LanguageChanged(sender,e)));return;}
            L10n.Apply(this);L10n.ApplyItems(trayMenu.Items);if(mixerDropDown!=null)L10n.Apply(mixerDropDown);
            TranslateTips(this);languageButton.Text=L10n.DisplayName;RenderCurrentDetails();RefreshControls();RefreshComponents();lastLayoutSize=Size.Empty;LayoutUi();
        }
        void TranslateTips(Control root){string prior=tips.GetToolTip(root),next=L10n.T(prior);if(prior!=next)tips.SetToolTip(root,next);foreach(Control child in root.Controls)TranslateTips(child);}
        void RenderCurrentDetails(){
            var result=current;if(result==null)return;
            detail.Text=L10n.T(result.Message??result.AudioMessage??(preview?L10n.T("这是可操作的本机控制预览。"):result.RelayOnline?L10n.T("服务器已连接，可从安卓启动器启用远控。"):L10n.T("正在连接服务器；本机控制仍可使用。")));
            if(result.WaitingForUnlock&&result.Message==null)detail.Text=L10n.T("请在 iPad 上解锁 Windows，随后进入独立虚拟扩展屏。");
            if(result.HostSwitchNeedsReconnect)detail.Text=L10n.T(result.Message??L10n.T("串流主机已切换，请从平板重新连接原来的主机。"));
            saved.Text=L10n.T("当前设置：")+(result.SessionProfile!=null&&result.SessionProfile.StartsWith("mobile-",StringComparison.Ordinal)?L10n.T("手机适配 · ")+result.StreamWidth+"×"+result.StreamHeight:result.BlackScreenOnRemote?L10n.T("适配 iPad · 黑屏"):L10n.T(DisplayModes.Name(result.DisplayMode))+L10n.T(" · 亮屏"))+"  /  "+(result.LockOnEnd?L10n.T("结束锁屏"):L10n.T("结束不锁屏"));
        }
        int LocalizedBadgeWidth(){return Math.Max(72,Math.Min(200,(int)Math.Ceiling(TextRenderer.MeasureText(state.Text,state.Font).Width/uiScale)+18));}
    }
}
