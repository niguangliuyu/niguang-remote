using System;using System.IO;using System.Text;using System.Diagnostics;using System.Threading;using System.Runtime.InteropServices;
class TestProcessCleanupTests {
    [DllImport("kernel32.dll")]static extern uint GetErrorMode();
    [DllImport("user32.dll")]static extern IntPtr GetThreadDesktop(uint id);
    [DllImport("kernel32.dll")]static extern uint GetCurrentThreadId();
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern bool GetUserObjectInformationW(IntPtr handle,int index,StringBuilder name,int bytes,out int needed);
    static string Here{get{return Process.GetCurrentProcess().MainModule.FileName;}}
    static void Check(bool value,string message){if(!value)throw new Exception(message);}
    static void WaitFile(string path){var clock=Stopwatch.StartNew();while(!File.Exists(path)&&clock.ElapsedMilliseconds<4000)Thread.Sleep(20);Check(File.Exists(path),"fixture ready timeout");}
    static bool Gone(int pid){try{using(var p=Process.GetProcessById(pid))return p.HasExited;}catch(ArgumentException){return true;}}
    static void WaitGone(int pid){var clock=Stopwatch.StartNew();while(!Gone(pid)&&clock.ElapsedMilliseconds<3000)Thread.Sleep(20);Check(Gone(pid),"owned descendant survived cleanup");}
    static void MissingImportFixture(string path){
        // Minimal native PE fixture: the loader fails before its one-byte RET
        // entry point because the named test-only import DLL does not exist.
        var bytes=new byte[0x600];using(var memory=new MemoryStream(bytes))using(var w=new BinaryWriter(memory)){
            w.Write((ushort)0x5a4d);memory.Position=0x3c;w.Write(0x80);memory.Position=0x80;w.Write(0x4550);w.Write((ushort)0x8664);w.Write((ushort)2);w.Write(0);w.Write(0);w.Write(0);w.Write((ushort)240);w.Write((ushort)0x22);
            w.Write((ushort)0x20b);w.Write((byte)14);w.Write((byte)0);w.Write(0x200);w.Write(0x200);w.Write(0);w.Write(0x1000);w.Write(0x1000);w.Write(0x140000000UL);w.Write(0x1000);w.Write(0x200);w.Write((ushort)6);w.Write((ushort)0);w.Write((ushort)0);w.Write((ushort)0);w.Write((ushort)6);w.Write((ushort)0);w.Write(0);w.Write(0x3000);w.Write(0x200);w.Write(0);w.Write((ushort)3);w.Write((ushort)0x100);w.Write(0x100000UL);w.Write(0x1000UL);w.Write(0x100000UL);w.Write(0x1000UL);w.Write(0);w.Write(16);
            memory.Position=0x98+120;w.Write(0x2000);w.Write(40);memory.Position=0x188;w.Write(Encoding.ASCII.GetBytes(".text\0\0\0"));w.Write(1);w.Write(0x1000);w.Write(0x200);w.Write(0x200);w.Write(0);w.Write(0);w.Write(0);w.Write(0x60000020);w.Write(Encoding.ASCII.GetBytes(".idata\0\0"));w.Write(0x100);w.Write(0x2000);w.Write(0x200);w.Write(0x400);w.Write(0);w.Write(0);w.Write(0);w.Write(0xc0000040u);
            memory.Position=0x200;w.Write((byte)0xc3);memory.Position=0x400;w.Write(0x2028);w.Write(0);w.Write(0);w.Write(0x2060);w.Write(0x2040);memory.Position=0x428;w.Write(0x20a0UL);memory.Position=0x440;w.Write(0x20a0UL);memory.Position=0x460;w.Write(Encoding.ASCII.GetBytes("niguang-test-missing-library.dll\0"));memory.Position=0x4a0;w.Write((ushort)0);w.Write(Encoding.ASCII.GetBytes("MissingFixtureFunction\0"));
        }File.WriteAllBytes(path,bytes);
    }
    static int Main(string[] args){try{
        if(args.Length>0&&args[0]=="fixture"){
            var name=new StringBuilder(256);int needed;GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()),2,name,512,out needed);Check(name.ToString().StartsWith("niguang-test-"),"fixture escaped private desktop");Check((GetErrorMode()&0x8003)==0x8003,"loader error mode not inherited");if(args[2]!="leaf")File.WriteAllText(Path.Combine(args[1],"root.pid"),Process.GetCurrentProcess().Id.ToString());
            if(args[2]=="leaf"){File.WriteAllText(Path.Combine(args[1],"leaf.pid"),Process.GetCurrentProcess().Id.ToString());Thread.Sleep(60000);return 0;}
            var child=Process.Start(new ProcessStartInfo(Here,"fixture "+GuardedTestProcess.Quote(args[1])+" leaf"){UseShellExecute=false,CreateNoWindow=true});WaitFile(Path.Combine(args[1],"leaf.pid"));if(args[2]=="timeout")Thread.Sleep(60000);child.Dispose();return args[2]=="failure"?17:0;
        }
        if(args.Length>0&&args[0]=="supervisor"){using(var scope=new GuardedTestProcess()){scope.Start(Here,new[]{"fixture",args[1],"timeout"},args[1],Path.Combine(args[1],"supervisor.log"));WaitFile(Path.Combine(args[1],"leaf.pid"));File.WriteAllText(Path.Combine(args[1],"supervisor.ready"),"ready");uint exit;scope.Wait(60000,out exit);}return 0;}
        string root=Path.Combine(Path.GetTempPath(),"niguang-process-fixtures-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
        foreach(string mode in new[]{"success","failure","timeout"}){string dir=Path.Combine(root,mode);Directory.CreateDirectory(dir);var scope=new GuardedTestProcess();uint exit;bool done;try{scope.Start(Here,new[]{"fixture",dir,mode},dir,Path.Combine(dir,"output.log"));WaitFile(Path.Combine(dir,"leaf.pid"));done=scope.Wait(mode=="timeout"?150:5000,out exit);Check(mode=="timeout"?!done:done&&exit==(mode=="failure"?17u:0u),"unexpected fixture exit: "+mode);}finally{scope.Dispose();}Check(scope.CleanupVerified,"job cleanup not verified");WaitGone(Int32.Parse(File.ReadAllText(Path.Combine(dir,"leaf.pid"))));}
        // Reproduce the reported native missing-DLL loader failure safely.
        string missing=Path.Combine(root,"missing-import.exe");MissingImportFixture(missing);var failed=new GuardedTestProcess();try{failed.Start(missing,new string[0],root,Path.Combine(root,"missing.log"));uint exit;Check(failed.Wait(5000,out exit)&&exit==0xc0000135u,"missing DLL must return without a modal wait");}finally{failed.Dispose();}Check(failed.CleanupVerified,"missing DLL process leaked");
        string crash=Path.Combine(root,"killed-supervisor");Directory.CreateDirectory(crash);using(var parent=Process.Start(new ProcessStartInfo(Here,"supervisor "+GuardedTestProcess.Quote(crash)){UseShellExecute=false,CreateNoWindow=true})){WaitFile(Path.Combine(crash,"supervisor.ready"));int child=Int32.Parse(File.ReadAllText(Path.Combine(crash,"root.pid"))),leaf=Int32.Parse(File.ReadAllText(Path.Combine(crash,"leaf.pid")));parent.Kill();Check(parent.WaitForExit(3000),"supervisor did not stop");WaitGone(child);WaitGone(leaf);}
        Console.WriteLine("PASS: isolated success/failure/timeout, exact missing-DLL failure, killed supervisor; zero owned descendants remain");return 0;
    }catch(Exception error){Console.Error.WriteLine("FAIL: "+error.Message);return 1;}}
}
