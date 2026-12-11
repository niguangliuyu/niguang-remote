// Run under SYSTEM, in an isolated directory containing the matching agent DLL.
// Exercises the real service -> logged-in user launch path without changing displays.
using System;using System.Drawing;using System.IO;using System.Security.Principal;using System.Windows.Forms;using Niguang;
class UserEnvironmentTests {
    static string Report(string action){return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,action+"-result.json");}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);}
    class ChildResult{public int Code{get;set;}public string LocalAppData{get;set;}public bool SnapshotExists{get;set;}public string Hash{get;set;}}
    [STAThread]static int Main(string[] args){try{
        if(args.Length==1 && (args[0]=="icons-save" || args[0]=="icons-restore")){
            string local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if(args[0]=="icons-save" && File.Exists(Path.Combine(local,"niguang","desktop-icons.json")))throw new Exception("An existing icon recovery snapshot must not be consumed by this test");
            int code=AgentProgram.Main(args);
            var inspected=DesktopIcons.Inspect(Screen.PrimaryScreen.Bounds);
            var hash=(string)inspected.GetType().GetProperty("positionHash").GetValue(inspected,null);
            Json.Save(Report(args[0]),new ChildResult{Code=code,LocalAppData=local,SnapshotExists=File.Exists(Path.Combine(local,"niguang","desktop-icons.json")),Hash=hash});return code;
        }
        Check(WindowsIdentity.GetCurrent().IsSystem,"This integration test must run as SYSTEM");
        ConsoleHelper.IconsForUser("icons-save");
        var saved=Json.Read<ChildResult>(File.ReadAllText(Report("icons-save")));
        try{Check(saved.Code==0 && Path.IsPathRooted(saved.LocalAppData) && saved.SnapshotExists,"User snapshot must be written into an absolute user LocalAppData path");}
        finally{ConsoleHelper.IconsForUser("icons-restore");}
        var restored=Json.Read<ChildResult>(File.ReadAllText(Report("icons-restore")));
        Check(restored.Code==0 && restored.LocalAppData==saved.LocalAppData && !restored.SnapshotExists,"Restore must use the same user snapshot and remove it");
        Check(saved.Hash==restored.Hash,"Save/restore must preserve icon positions");
        Json.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"user-environment-test.json"),new{ok=true,absoluteUserDirectory=true,snapshotSaved=true,snapshotRestored=true,iconPositionsPreserved=true});return 0;
    }catch(Exception e){Json.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"user-environment-test.json"),new{ok=false,error=e.ToString()});return 1;}}
}
