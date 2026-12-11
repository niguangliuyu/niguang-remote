// Test tooling only. No service changes, input-desktop switch, or Shell access.
using System;using System.Text;using System.IO;using System.Diagnostics;using System.ComponentModel;using System.Runtime.InteropServices;using System.Threading;
public sealed class GuardedTestProcess : IDisposable {
    [StructLayout(LayoutKind.Sequential)]struct Security{public int size;public IntPtr descriptor;public bool inherit;}
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Startup{public int cb;public string reserved,desktop,title;public uint x,y,xSize,ySize,xChars,yChars,fill,flags;public short show,reservedBytes;public IntPtr reservedPointer,input,output,error;}
    [StructLayout(LayoutKind.Sequential)]struct Info{public IntPtr process,thread;public uint pid,tid;}
    [StructLayout(LayoutKind.Sequential)]struct BasicLimit{public long processTime,jobTime;public uint flags;public UIntPtr minWorking,maxWorking;public uint activeProcess;public UIntPtr affinity;public uint priority,scheduling;}
    [StructLayout(LayoutKind.Sequential)]struct Io{public ulong readOps,writeOps,otherOps,readBytes,writeBytes,otherBytes;}
    [StructLayout(LayoutKind.Sequential)]struct Limits{public BasicLimit basic;public Io io;public UIntPtr processMemory,jobMemory,peakProcess,peakJob;}
    [DllImport("kernel32.dll",SetLastError=true)]static extern IntPtr CreateJobObject(IntPtr security,string name);
    [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetInformationJobObject(IntPtr job,int kind,ref Limits limits,int bytes);
    [DllImport("kernel32.dll",SetLastError=true)]static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
    [DllImport("kernel32.dll",SetLastError=true)]static extern bool QueryInformationJobObject(IntPtr job,int kind,byte[] bytes,int length,out int returned);
    [DllImport("kernel32.dll")]static extern bool TerminateJobObject(IntPtr job,uint code);
    [DllImport("kernel32.dll")]static extern bool TerminateProcess(IntPtr process,uint code);
    [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll")]static extern uint WaitForSingleObject(IntPtr process,uint milliseconds);
    [DllImport("kernel32.dll")]static extern bool GetExitCodeProcess(IntPtr process,out uint code);
    [DllImport("kernel32.dll")]static extern uint ResumeThread(IntPtr thread);
    [DllImport("kernel32.dll")]static extern uint SetErrorMode(uint mode);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateFileW(string path,uint access,uint share,ref Security security,uint creation,uint attributes,IntPtr template);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateProcessW(string app,StringBuilder command,IntPtr processSecurity,IntPtr threadSecurity,bool inherit,uint flags,IntPtr env,string cwd,ref Startup startup,out Info info);
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateDesktopW(string name,IntPtr device,IntPtr mode,uint flags,uint access,IntPtr security);
    [DllImport("user32.dll")]static extern bool CloseDesktop(IntPtr desktop);
    IntPtr job,desktop,process;public uint ProcessId{get;private set;}public string DesktopName{get;private set;}public bool CleanupVerified{get;private set;}
    public static string Quote(string value){if(value==null)throw new ArgumentNullException();var result=new StringBuilder("\"");int slashes=0;foreach(char c in value){if(c=='\\'){slashes++;continue;}if(c=='"'){result.Append('\\',slashes*2+1);result.Append(c);}else{result.Append('\\',slashes);result.Append(c);}slashes=0;}result.Append('\\',slashes*2);return result.Append('"').ToString();}
    public void Start(string exe,string[] arguments,string directory,string log){
        if(job!=IntPtr.Zero)throw new InvalidOperationException("One process tree per scope");exe=Path.GetFullPath(exe);if(!File.Exists(exe))throw new FileNotFoundException("Test executable missing",exe);
        DesktopName="niguang-test-"+Guid.NewGuid().ToString("N");desktop=CreateDesktopW(DesktopName,IntPtr.Zero,IntPtr.Zero,0,0x1ff,IntPtr.Zero);if(desktop==IntPtr.Zero)throw new Win32Exception();
        job=CreateJobObject(IntPtr.Zero,null);if(job==IntPtr.Zero)throw new Win32Exception();var limits=new Limits{basic=new BasicLimit{flags=0x2000}};if(!SetInformationJobObject(job,9,ref limits,Marshal.SizeOf(limits)))throw new Win32Exception();
        var security=new Security{size=Marshal.SizeOf(typeof(Security)),inherit=true};IntPtr output=IntPtr.Zero,input=IntPtr.Zero;Info info=new Info();uint old=SetErrorMode(0x8003);
        try{output=CreateFileW(log,0x40000000,1,ref security,1,0x80,IntPtr.Zero);if(output==new IntPtr(-1))throw new Win32Exception();input=CreateFileW("NUL",0x80000000,1|2,ref security,3,0x80,IntPtr.Zero);if(input==new IntPtr(-1))throw new Win32Exception();
            var startup=new Startup{cb=Marshal.SizeOf(typeof(Startup)),desktop="winsta0\\"+DesktopName,flags=0x100,input=input,output=output,error=output};var command=new StringBuilder(Quote(exe));foreach(var arg in arguments)command.Append(' ').Append(Quote(arg));
            if(!CreateProcessW(exe,command,IntPtr.Zero,IntPtr.Zero,true,0x08000004,IntPtr.Zero,directory,ref startup,out info))throw new Win32Exception();process=info.process;ProcessId=info.pid;
            // Assign while suspended, so no child can escape before ownership.
            if(!AssignProcessToJobObject(job,process))throw new Win32Exception();if(ResumeThread(info.thread)==uint.MaxValue)throw new Win32Exception();
        }catch{if(process!=IntPtr.Zero){TerminateProcess(process,124);WaitForSingleObject(process,3000);}throw;}finally{SetErrorMode(old);if(info.thread!=IntPtr.Zero)CloseHandle(info.thread);if(output!=IntPtr.Zero&&output!=new IntPtr(-1))CloseHandle(output);if(input!=IntPtr.Zero&&input!=new IntPtr(-1))CloseHandle(input);}
    }
    public bool Wait(int milliseconds,out uint exit){if(process==IntPtr.Zero)throw new InvalidOperationException();bool completed=WaitForSingleObject(process,(uint)milliseconds)==0;GetExitCodeProcess(process,out exit);return completed;}
    uint Active(){int returned;var info=new byte[48];if(!QueryInformationJobObject(job,1,info,info.Length,out returned))throw new Win32Exception();return BitConverter.ToUInt32(info,40);}
    public void Dispose(){try{if(job!=IntPtr.Zero){TerminateJobObject(job,124);var time=Stopwatch.StartNew();while(Active()!=0&&time.ElapsedMilliseconds<3000)Thread.Sleep(20);CleanupVerified=Active()==0;}}finally{if(process!=IntPtr.Zero){CloseHandle(process);process=IntPtr.Zero;}if(job!=IntPtr.Zero){CloseHandle(job);job=IntPtr.Zero;}if(desktop!=IntPtr.Zero){CloseDesktop(desktop);desktop=IntPtr.Zero;}}}
}
