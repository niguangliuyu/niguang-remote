using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;
namespace Niguang {
    public sealed partial class Launcher {
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern uint RegisterWindowMessage(string name);
        [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hwnd,uint message,IntPtr wparam,IntPtr lparam);
        static readonly uint showMessage=RegisterWindowMessage("niguang.show."+WindowsIdentity.GetCurrent().User.Value);
        readonly NotifyIcon tray=new NotifyIcon();readonly ContextMenuStrip trayMenu=new ContextMenuStrip();
        readonly ToolStripMenuItem trayState=new ToolStripMenuItem(L10n.T("正在读取状态…")),trayStart=new ToolStripMenuItem(L10n.T("启用远控")),trayStop=new ToolStripMenuItem(L10n.T("结束远控")),trayModes=new ToolStripMenuItem(L10n.T("快速选择模式")),trayExit=new ToolStripMenuItem(L10n.T("退出控制面板"));
        readonly ToolStripMenuItem[] quickModes={new ToolStripMenuItem(L10n.T("适配 iPad")),new ToolStripMenuItem(L10n.T("同步电脑")),new ToolStripMenuItem(L10n.T("扩展桌面"))};
        readonly string[] modeIds={DisplayModes.Tablet,DisplayModes.Sync,DisplayModes.Extended};
        Icon appIcon;bool exitPanel;
        void LoadIcon(){using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Niguang.AppIcon"))if(stream!=null)using(var icon=new Icon(stream))appIcon=(Icon)icon.Clone();if(appIcon!=null)Icon=appIcon;}
        void SetupTray(){
            trayState.Enabled=false;trayMenu.Items.Add(trayState);trayMenu.Items.Add(new ToolStripSeparator());
            var open=new ToolStripMenuItem(L10n.T("打开控制面板"));open.Click+=(s,e)=>ShowPanel();trayMenu.Items.Add(open);trayMenu.Items.Add(trayStart);trayMenu.Items.Add(trayStop);trayMenu.Items.Add(trayModes);
            for(int i=0;i<quickModes.Length;i++){string mode=modeIds[i];quickModes[i].Click+=async(s,e)=>{if(current!=null && current.State=="idle" && !dirty)await Send("set_preferences",mode);};trayModes.DropDownItems.Add(quickModes[i]);}
            trayMenu.Items.Add(new ToolStripSeparator());trayMenu.Items.Add(trayExit);trayExit.Click+=(s,e)=>{exitPanel=true;Close();};
            trayStart.Click+=async(s,e)=>await Send("activate");trayStop.Click+=async(s,e)=>await Send("deactivate");
            tray.Icon=appIcon??SystemIcons.Application;tray.Text=L10n.T("niguang的远控 · 待命");tray.ContextMenuStrip=trayMenu;tray.DoubleClick+=(s,e)=>ShowPanel();tray.Visible=!preview;
        }
        void ShowPanel(){ShowInTaskbar=true;Show();WindowState=FormWindowState.Normal;Activate();BringToFront();}
        void DisposeTray(){tray.Visible=false;tray.Dispose();trayMenu.Dispose();if(appIcon!=null)appIcon.Dispose();}
        void RefreshTray(bool idle){
            trayState.Text=L10n.T("niguang的远控 · ")+state.Text;tray.Text=L10n.T("niguang的远控 · ")+(current==null?L10n.T("无法连接代理"):idle?L10n.T("待命"):current.State=="connected"?L10n.T("远控中"):current.State=="reconnect"?L10n.T("等待重连"):current.State=="ready"?L10n.T("等待 iPad"):L10n.T("需要检查"));
            trayStart.Enabled=start.Enabled;trayStop.Enabled=stop.Enabled;trayModes.Enabled=!busy && idle && !dirty;trayExit.Enabled=!busy;
            for(int i=0;i<quickModes.Length;i++)quickModes[i].Checked=current!=null && current.DisplayMode==modeIds[i];
        }
        protected override void WndProc(ref Message message){if((uint)message.Msg==showMessage){ShowPanel();return;}if(HandleUiMessage(ref message))return;base.WndProc(ref message);}
        protected override void OnFormClosing(FormClosingEventArgs e){if(!preview && !exitPanel && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();ShowInTaskbar=false;}base.OnFormClosing(e);}
        static void RunPanel(string[] args){
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            bool preview=args.Contains("--preview") || Path.GetFileNameWithoutExtension(Application.ExecutablePath).EndsWith(".Preview",StringComparison.OrdinalIgnoreCase);
            bool created;using(var mutex=new Mutex(true,"Local\\niguang-panel-"+WindowsIdentity.GetCurrent().User.Value+(preview?"-preview":""),out created)){
                if(!created){if(!args.Contains("--tray"))PostMessage(new IntPtr(0xffff),showMessage,IntPtr.Zero,IntPtr.Zero);return;}
                try{Application.Run(new Launcher(preview,args.Contains("--tray")));}finally{mutex.ReleaseMutex();}
            }
        }
    }
}
