using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.ServiceProcess;
namespace Niguang {
    public sealed class ComponentRecord {public string Name,Glyph,Version,Status;public bool Healthy;}
    public static class ComponentInfo {
        public static ComponentRecord[] Snapshot(Status active=null){
            string program=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);bool sun=Service("SunshineService")==L10n.T("运行中"),tunnel=false;try{foreach(var s in ServiceController.GetServices()){using(s){if(s.ServiceName.StartsWith("WireGuardTunnel$",StringComparison.OrdinalIgnoreCase)&&s.Status==ServiceControllerStatus.Running)tunnel=true;}}}catch{}
            bool driver=File.Exists(@"C:\VirtualDisplayDriver\MttVDD.dll");string driverVersion=L10n.T("版本未知");try{var text=File.ReadAllText(@"C:\VirtualDisplayDriver\MttVDD.inf");var match=System.Text.RegularExpressions.Regex.Match(text,@"(?im)^DriverVer\s*=\s*[^,\r\n]+,\s*([^\r\n]+)");if(match.Success)driverVersion=match.Groups[1].Value.Trim();}catch{}
            return new[]{new ComponentRecord{Name=active==null?"Sunshine":L10n.T(HostEditions.Name(active.HostEdition??HostEditions.Original)),Glyph="sun",Version=active==null?Version(Path.Combine(program,"Sunshine","sunshine.exe")):active.HostVersion,Status=sun?L10n.T("运行中"):L10n.T("按需启动"),Healthy=sun},new ComponentRecord{Name="WireGuard",Glyph="shield",Version=Version(Path.Combine(program,"WireGuard","wireguard.exe")),Status=tunnel?L10n.T("隧道在线"):L10n.T("未运行"),Healthy=tunnel},new ComponentRecord{Name=L10n.T("虚拟显示器"),Glyph="monitor",Version=driverVersion,Status=driver?L10n.T("已安装"):L10n.T("未检测到"),Healthy=driver}};
        }
        static string Service(string name){try{using(var service=new ServiceController(name)){return service.Status==ServiceControllerStatus.Running?L10n.T("运行中"):service.Status==ServiceControllerStatus.Stopped?L10n.T("已停止（按需启动）"):service.Status.ToString();}}catch{return L10n.T("未检测到服务");}}
        static string Version(string path){try{return FileVersionInfo.GetVersionInfo(path).ProductVersion??L10n.T("版本未知");}catch{return L10n.T("未检测到文件");}}
        public static string Summary(bool preview,Status active=null){
            string program=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string tunnel=L10n.T("未检测到活动隧道");
            try{var services=ServiceController.GetServices();try{var running=services.Where(s=>s.ServiceName.StartsWith("WireGuardTunnel$",StringComparison.OrdinalIgnoreCase)).ToArray();if(running.Length>0)tunnel=String.Join("、",running.Select(s=>s.Status==ServiceControllerStatus.Running?L10n.T("运行中"):L10n.T("未运行")).Distinct());}finally{foreach(var s in services)s.Dispose();}}catch{tunnel=L10n.T("无法读取隧道服务");}
            bool driver=File.Exists(@"C:\VirtualDisplayDriver\MttVDD.dll");
            return (preview?L10n.T("预览：以下是本机只读检测\n\n"):"")+(active==null?"Sunshine":L10n.T(HostEditions.Name(active.HostEdition??HostEditions.Original)))+"\n"+(active==null?Version(Path.Combine(program,"Sunshine","sunshine.exe")):active.HostVersion)+" · "+Service("SunshineService")+"\n\nWireGuard\n"+Version(Path.Combine(program,"WireGuard","wireguard.exe"))+L10n.T(" · 隧道")+tunnel+L10n.T("\n\n虚拟显示驱动\n")+(driver?L10n.T("已找到 VDD 驱动文件"):L10n.T("未找到 C:\\VirtualDisplayDriver 驱动包"))+L10n.T("\n\n后台服务\n")+Service("NiguangAgent");
        }
    }
}
