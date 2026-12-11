using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace Niguang {
    public sealed partial class Launcher {
        readonly ContextMenuStrip pairingMenu=new ContextMenuStrip();
        void OpenPairing(){
            if(pairingMenu.Items.Count==0){
                pairingMenu.Font=UiFont(10);pairingMenu.BackColor=Color.White;pairingMenu.ForeColor=Ink;
                var control=new ToolStripMenuItem(L10n.T("控制配对 · 八位码"));control.Click+=async(s,e)=>await Send("pair_phone");
                var sunshine=new ToolStripMenuItem(L10n.T("Sunshine 配对 · 四位 PIN"));sunshine.Click+=(s,e)=>{if(current==null)return;using(var dialog=new SunshinePairingDialog(current.HostEdition,command=>Task.Run(()=>sendControl(command,false))))dialog.ShowDialog(this);};
                pairingMenu.Items.Add(control);pairingMenu.Items.Add(sunshine);Disposed+=(s,e)=>pairingMenu.Dispose();
            }
            foreach(ToolStripItem item in pairingMenu.Items)item.Text=L10n.T(item.Text);
            if(pairingMenu.Visible)pairingMenu.Close();else pairingMenu.Show(pair,new Point(0,pair.Height));
        }
    }
    internal sealed class SunshinePairingDialog : Form {
        readonly string edition;readonly Func<Command,Task<Status>> send;
        readonly ComboBox pending=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Name="pendingRequests"};
        readonly TextBox pin=new TextBox{MaxLength=4,Name="sunshinePin"},clientName=new TextBox{MaxLength=128,Text="niguang Android",Name="clientName"},username=new TextBox{Name="hostUsername",MaxLength=128},password=new TextBox{Name="hostPassword",UseSystemPasswordChar=true,MaxLength=512};
        readonly Label feedback=new Label();readonly UiButton refresh=new UiButton(),submit=new UiButton();bool busy;
        public SunshinePairingDialog(string edition,Func<Command,Task<Status>> send){
            this.edition=edition;this.send=send;Text=L10n.T("Sunshine 配对 · 四位 PIN");StartPosition=FormStartPosition.CenterParent;ShowInTaskbar=false;MinimizeBox=MaximizeBox=false;FormBorderStyle=FormBorderStyle.FixedDialog;BackColor=UiDraw.Canvas;Font=UiDraw.Font(10);AutoScaleMode=AutoScaleMode.Dpi;AutoScaleDimensions=new SizeF(96,96);ClientSize=new Size(550,620);MinimumSize=new Size(440,460);
            var bottom=new Panel{Dock=DockStyle.Bottom,Height=68,Padding=new Padding(20,10,20,14)};
            var actions=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2};actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,42));actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,58));
            refresh.Text=L10n.T("刷新待配对设备");refresh.Glyph="refresh";submit.Text=L10n.T("确认并提交 PIN");submit.Glyph="link";submit.Primary=true;refresh.Dock=submit.Dock=DockStyle.Fill;refresh.Margin=new Padding(0,0,10,0);submit.Margin=Padding.Empty;actions.Controls.Add(refresh,0,0);actions.Controls.Add(submit,1,0);bottom.Controls.Add(actions);Controls.Add(bottom);
            feedback.Dock=DockStyle.Bottom;feedback.Height=88;feedback.Padding=new Padding(22,8,22,8);feedback.ForeColor=UiDraw.Muted;Controls.Add(feedback);
            var scroll=new Panel{Dock=DockStyle.Fill,AutoScroll=true,Padding=new Padding(22,18,22,8)};
            var fields=new TableLayoutPanel{Dock=DockStyle.Top,AutoSize=true,ColumnCount=1};fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));scroll.Controls.Add(fields);Controls.Add(scroll);scroll.BringToFront();Controls.SetChildIndex(bottom,2);
            Action<Control> add=control=>{control.Margin=new Padding(0,0,0,12);control.Dock=DockStyle.Top;fields.Controls.Add(control,0,fields.RowCount++);};
            add(Label(L10n.T("手机显示四位 PIN 时，在这里完成配对。"),13,true));
            add(Label(L10n.T("首次配对先选“显示远控桌面”，完成后结束本轮，再选择壁纸或黑屏。"),9,false));
            add(Label(L10n.T(HostEditions.Name(edition)),9,false));
            add(Label(L10n.T("待配对设备"),10,true));add(pending);add(Label(L10n.T("手机上的四位 PIN"),10,true));pin.AccessibleName=L10n.T("手机上的四位 PIN");add(pin);
            add(Label(L10n.T("设备名称"),10,true));add(clientName);
            add(Label(L10n.T("管理账号（已有安全配置可留空）"),10,true));username.AccessibleName=L10n.T("Sunshine 管理账号");add(username);password.AccessibleName=L10n.T("Sunshine 管理密码");add(password);
            add(Label(L10n.T("填写 Sunshine 的网页管理账号和密码，仅用于本次本机请求，不保存、不上传。"),9,false));
            pending.SelectedIndexChanged+=(s,e)=>RefreshEnabled();pin.TextChanged+=(s,e)=>RefreshEnabled();clientName.TextChanged+=(s,e)=>RefreshEnabled();
            refresh.Click+=async(s,e)=>await Call(false);submit.Click+=async(s,e)=>await Call(true);AcceptButton=submit;
            Shown+=async(s,e)=>{int height=Screen.FromControl(this).WorkingArea.Height;Height=Math.Min(Height,height-32);await Call(false);};FormClosing+=(s,e)=>{if(busy)e.Cancel=true;};FormClosed+=(s,e)=>{pin.Clear();password.Clear();username.Clear();};RefreshEnabled();
        }
        static Label Label(string value,float size,bool bold){return new Label{Text=value,AutoSize=true,MaximumSize=new Size(480,0),Font=UiDraw.Font(size,bold),ForeColor=bold?UiDraw.Ink:UiDraw.Muted};}
        void RefreshEnabled(){pending.Enabled=pin.Enabled=clientName.Enabled=username.Enabled=password.Enabled=!busy;refresh.Enabled=!busy;submit.Enabled=!busy&&pending.SelectedItem is HostPairingRequest&&System.Text.RegularExpressions.Regex.IsMatch(pin.Text,@"\A[0-9]{4}\z")&&!String.IsNullOrWhiteSpace(clientName.Text);}
        async Task Call(bool posting){
            if(busy)return;var selected=pending.SelectedItem as HostPairingRequest;if(posting&&selected==null)return;
            busy=true;RefreshEnabled();feedback.Text=L10n.T(posting?"正在提交 PIN…":"正在读取待配对设备…");
            var command=new Command{Action=posting?"host_pair_pin":"host_pairings",HostEdition=edition,HostUsername=username.Text,HostPassword=password.Text,HostPin=posting?pin.Text:null,HostPairingId=posting?selected.Id:null,HostClientName=posting?clientName.Text:null};
            try{
                var result=await send(command);if(IsDisposed)return;
                if(result==null||!result.Ok)throw new InvalidOperationException(result==null?L10n.T("后台未返回配对结果。"):L10n.T(result.Message));
                if(posting){pin.Clear();pending.Items.Clear();feedback.Text=L10n.T("PIN 已提交，请在手机上确认配对结果。");}
                else{string old=selected==null?null:selected.Id;pending.Items.Clear();foreach(var request in result.HostPairings??new HostPairingRequest[0])pending.Items.Add(request);for(int i=0;i<pending.Items.Count;i++)if(((HostPairingRequest)pending.Items[i]).Id==old)pending.SelectedIndex=i;if(pending.Items.Count==1)pending.SelectedIndex=0;
                    feedback.Text=L10n.T(pending.Items.Count==0?"暂无请求。请让手机停在四位 PIN 页面，然后刷新。":pending.Items.Count>1?"发现多个请求，请选择自己的设备后提交。":"已找到设备，请输入手机显示的四位 PIN。");}
            }catch(Exception error){if(!IsDisposed)feedback.Text=error is ControlOutcomeUnknownException?L10n.T("PIN 提交结果未确认，请先查看手机状态，不要连续重复提交。"):L10n.T(error.Message);}
            finally{command.HostPassword=command.HostUsername=command.HostPin=null;busy=false;if(!IsDisposed)RefreshEnabled();}
        }
    }
}
