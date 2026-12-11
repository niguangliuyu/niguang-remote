using System;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace Niguang {
    public sealed partial class Launcher : Form {
        readonly bool preview;
        readonly Label state=new StateBadge(),detail=new Label(),saved=new Label(),settingsNote=new Label();
        readonly ProfilePicker profiles=new ProfilePicker();
        readonly SessionSwitch black=new SessionSwitch(),locked=new SessionSwitch(),muteHost=new SessionSwitch(),muteAfter=new SessionSwitch(),forceDesktop=new SessionSwitch();
        readonly ModeOption tablet=new ModeOption(),sync=new ModeOption(),extended=new ModeOption();
        readonly Label modeHint=new Label();
        readonly UiButton start=new UiButton(),stop=new UiButton(),apply=new UiButton(),pair=new UiButton();
        readonly Timer timer=new Timer();bool busy,loaded,dirty,updating,awaitingControlResult;
        Status current;bool polling;long controlRevision;Func<Command,bool,Status> sendControl=PipeClient.Send;
        public Launcher(bool preview):this(preview,false){}
        public Launcher(bool preview,bool startInTray){
            this.preview=preview;Text=preview?L10n.T("niguang的远控 · 功能预览"):L10n.T("niguang的远控 · 远控管理");
            LoadIcon();BuildUi();InitLocalization();
            black.CheckedChanged+=async(s,e)=>await RuntimeChanged();locked.CheckedChanged+=async(s,e)=>await RuntimeChanged();profiles.SelectedIndexChanged+=(s,e)=>Changed();foreach(var choice in new[]{tablet,sync,extended})choice.CheckedChanged+=(s,e)=>Changed();
            foreach(var audioSwitch in new[]{muteHost,muteAfter})audioSwitch.CheckedChanged+=async(s,e)=>{if(!updating && loaded && !busy && current!=null)await Send("set_audio_preferences");};
            forceDesktop.CheckedChanged+=async(s,e)=>{if(!updating&&loaded&&!busy&&current!=null)await Send("set_desktop_policy");};
            start.Click+=async(s,e)=>await Send("activate");stop.Click+=async(s,e)=>await Send("deactivate");apply.Click+=async(s,e)=>await Send("set_preferences");pair.Click+=(s,e)=>OpenPairing();
            SetupTray();timer.Interval=2000;timer.Tick+=async(s,e)=>await Send("status");Shown+=async(s,e)=>{if(startInTray && !preview)Hide();await Send("status");if(!IsDisposed)timer.Start();};FormClosed+=(s,e)=>{timer.Dispose();DisposeTray();};
            Resize+=(s,e)=>{if(!preview && WindowState==FormWindowState.Minimized)Hide();};if(startInTray && !preview){WindowState=FormWindowState.Minimized;ShowInTaskbar=false;}RefreshControls();
        }
        static Label Hint(string text){return new Label{Text=text,AutoSize=true,MaximumSize=new Size(450,0),Font=new Font("Microsoft YaHei UI",9),ForeColor=Color.FromArgb(92,99,109)};}
        static void Add(TableLayoutPanel panel,Control control,int gap){control.Margin=new Padding(0,0,0,gap);control.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));panel.Controls.Add(control,0,panel.RowCount++);}
        static void StyleButton(Button button,bool primary){button.Height=42;button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderColor=Color.FromArgb(203,209,218);button.BackColor=primary?Color.FromArgb(31,92,198):Color.White;button.ForeColor=primary?Color.White:Color.FromArgb(30,39,52);button.UseVisualStyleBackColor=false;}
        void Changed(){if(updating)return;dirty=true;RefreshControls();}
        async Task RuntimeChanged(){if(updating || !loaded || busy || current==null)return;await Send("set_runtime_preferences");}
        async Task ChoosePhysical(string mode,byte[] image=null,string name=null){if(busy)return;pendingPhysicalMode=mode;pendingWallpaper=image;pendingWallpaperName=name;try{await Send("set_physical_screen");}finally{pendingPhysicalMode=null;pendingWallpaper=null;pendingWallpaperName=null;}}
        void RefreshControls(){
            bool idle=current!=null && current.State=="idle" && !awaitingControlResult,policy=current!=null && current.State!="error" && !awaitingControlResult;
            start.Enabled=!busy && current!=null && !current.DesktopRecoveryPending && (idle || current.State=="error") && !dirty && !viewingPhone;
            stop.Enabled=recover.Enabled=!busy && !awaitingControlResult && current!=null && current.State!="idle";
            black.Enabled=locked.Enabled=!busy && policy;
            muteHost.Enabled=muteAfter.Enabled=forceDesktop.Enabled=!busy && policy;
            tablet.Enabled=sync.Enabled=extended.Enabled=!busy && idle;
            profiles.Enabled=!viewingPhone && !busy && idle && (black.Checked || (current!=null && current.WallpaperOnRemote) || !sync.Checked);
            modeHint.Text=current!=null&&current.WallpaperOnRemote?L10n.T("壁纸方案使用独立虚拟屏；下面的亮屏模式供普通桌面方案使用。"):!idle?L10n.T("远控中保持当前串流尺寸；会话开关可随时调整。"):black.Checked?L10n.T("优先适配平板；启用时关闭实体屏，退出恢复本机布局。"):tablet.Checked?L10n.T("两屏共享适配 iPad 的桌面，125% 缩放。"):sync.Checked?L10n.T("保留电脑原分辨率和文字大小，iPad 等比显示。"):L10n.T("iPad 使用独立虚拟桌面，实体屏保留原布局。");
            phoneInfo.Text=current!=null && current.SessionProfile!=null && current.SessionProfile.StartsWith("mobile-",StringComparison.Ordinal)?L10n.T("本轮手机桌面：")+current.StreamWidth+" × "+current.StreamHeight+L10n.T("\n模式和手势在安卓侧边栏切换。"):L10n.T("横屏自动适配 · 1280 × 至少 608\n手机端默认 HEVC / 30 FPS / 2 Mbps\n运行时自动隐藏任务栏，结束恢复。");
            apply.Enabled=!busy && idle && dirty;pair.Enabled=!busy && !awaitingControlResult && !preview && current!=null;
            settingsNote.Text=awaitingControlResult?L10n.T("正在确认后台操作结果，请勿重复操作。"):busy?L10n.T("正在应用，请稍候…"):current==null?L10n.T("等待后台服务。"):current.State=="error"?L10n.T("请先恢复实体屏，再继续操作。"):current.State=="reconnect"?L10n.T("开关已保存；重连采用新设置，不会重新关闭本机屏幕。"):!idle?L10n.T("开关即时应用并保存；改变结束锁屏不会立刻锁屏。"):dirty?L10n.T("显示方案有未保存修改；会话开关独立即时保存。"):L10n.T("会话开关即时保存；显示方案用“保存方案”确认。");
            connection.Text=current==null?L10n.T("后台服务未连接"):preview?L10n.T("本机预览 · 不执行显示操作"):current.RelayOnline?L10n.T("服务正常 · 服务器已连接"):L10n.T("服务正常 · 正在连接服务器");
            RefreshVisualState();RefreshTray(idle);
        }
        async Task Send(string action,string mode=null){
            bool passive=action=="status";
            if(busy || (passive && polling) || (awaitingControlResult && action!="status" && action!="diagnostics"))return;
            if(passive)polling=true;else{busy=true;controlRevision++;RefreshControls();}
            long revision=controlRevision;
            if(action=="set_host_edition"){state.Text=L10n.T("正在切换串流主机");detail.Text=L10n.T("当前串流会断开，完成后请从平板重新连接。");}
            if(action=="activate"){state.Text=L10n.T("正在启用 · 等待 Sunshine 就绪");detail.Text=L10n.T("完成启动检查后即可从 iPad 连接。");}
            try{
                var command=new Command{Action=action,Profile=action=="set_preferences"?(mode==null?((Profile)profiles.SelectedItem).Id:current.Profile):null};
                if(action=="set_host_edition")command.HostEdition=mode;
                if(action=="set_desktop_policy"){command.Action="set_session_switch";command.Switch="paged_desktop";command.Enabled=forceDesktop.Checked;}
                if(action=="set_audio_preferences"){command.MuteHostOnRemote=muteHost.Checked;command.MuteAfterRemote=muteAfter.Checked;}
                if(action=="set_physical_screen"){command.PhysicalScreenMode=pendingPhysicalMode;command.WallpaperBase64=pendingWallpaper==null?null:Convert.ToBase64String(pendingWallpaper);command.WallpaperName=pendingWallpaperName;}
                if(action=="set_runtime_preferences"){command.BlackScreenOnRemote=black.Checked;command.LockOnEnd=locked.Checked;}
                if(action=="set_preferences"){command.BlackScreenOnRemote=mode==null?black.Checked:current.BlackScreenOnRemote;command.LockOnEnd=mode==null?locked.Checked:current.LockOnEnd;command.DisplayMode=mode??(tablet.Checked?DisplayModes.Tablet:sync.Checked?DisplayModes.Sync:DisplayModes.Extended);}
                var result=await Task.Run(()=>sendControl(command,preview));if(IsDisposed || (passive && revision!=controlRevision))return;awaitingControlResult=false;string priorHost=current==null?null:current.HostEdition;current=result;if(priorHost!=result.HostEdition)componentsRead=DateTime.MinValue;

                RenderCurrentDetails();
                if(result.Ok && action=="set_preferences")dirty=false;
                updating=true;try{
                    black.Checked=result.BlackScreenOnRemote;locked.Checked=result.LockOnEnd;muteHost.Checked=result.MuteHostOnRemote;muteAfter.Checked=result.MuteAfterRemote;forceDesktop.Checked=result.ForcePagedDesktop;
                    if(!loaded || !dirty){if(result.Profile!=null)profiles.SelectedItem=Profile.Get(result.Profile);tablet.Checked=result.DisplayMode==DisplayModes.Tablet;sync.Checked=result.DisplayMode==DisplayModes.Sync;extended.Checked=result.DisplayMode==DisplayModes.Extended;loaded=true;}
                }finally{updating=false;}
                if(action=="diagnostics")diagnostics.Text=result.LogExcerpt??L10n.T("暂无记录。");
                if(!result.Ok && action!="status")MessageBox.Show(this,result.Message,L10n.T("niguang的远控"),MessageBoxButtons.OK,MessageBoxIcon.Information);
                if(result.Ok && !String.IsNullOrEmpty(result.PairingCode))MessageBox.Show(this,L10n.T("一次性配对码：")+result.PairingCode+L10n.T("\n\n在安卓 niguang的远控 中输入。15 分钟有效，使用一次后失效。"),L10n.T("配对手机"),MessageBoxButtons.OK,MessageBoxIcon.Information);
            }catch(ControlOutcomeUnknownException error){if(IsDisposed || (passive && revision!=controlRevision))return;awaitingControlResult=true;detail.Text=error.Message;}
            catch(Exception){if(IsDisposed || (passive && revision!=controlRevision))return;if(awaitingControlResult){detail.Text=L10n.T("后台操作结果尚未确认，正在继续刷新状态；请勿重复操作。");}else{current=null;state.Text=preview?L10n.T("预览代理尚未启动"):L10n.T("无法连接待命代理");detail.Text=preview?L10n.T("先启动预览代理，再打开此窗口。"):L10n.T("请检查 niguang 后台服务；本次请求未获得确认。");}}
            finally{if(passive)polling=false;else busy=false;if(!IsDisposed && (!passive || revision==controlRevision))RefreshControls();}
        }
        [STAThread] public static void Main(string[] args){RunPanel(args);}
    }
}
