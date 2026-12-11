using System;using System.IO;using System.Diagnostics;using Niguang;
class GuardedToolRunner {
    public sealed class Request {public string Executable{get;set;}public string[] Arguments{get;set;}public string LabDirectory{get;set;}public int TimeoutMilliseconds{get;set;}public bool StartAfterProbe{get;set;}}
    static int Main(string[] args){try{
        if(args.Length!=1)throw new ArgumentException("Pass one private request JSON file");var r=Json.Read<Request>(File.ReadAllText(args[0]));string name=Path.GetFileName(r.Executable);
        if(name!="emulator.exe"&&name!="qemu-system-x86_64-headless.exe")throw new ArgumentException("Only the explicitly selected Android preview tool is allowed");
        if(!Path.IsPathRooted(r.Executable)||!Path.IsPathRooted(r.LabDirectory)||Directory.Exists(r.LabDirectory))throw new ArgumentException("Executable must be absolute and lab directory must be fresh");
        if(r.TimeoutMilliseconds<250||r.TimeoutMilliseconds>180000)throw new ArgumentException("Preview deadline must be 250–180000 ms");
        Directory.CreateDirectory(r.LabDirectory);var probes=new System.Collections.Generic.List<string>{r.Executable};if(name=="emulator.exe"){string backend=Path.Combine(Path.GetDirectoryName(r.Executable),"qemu","windows-x86_64","qemu-system-x86_64-headless.exe");if(!File.Exists(backend))throw new FileNotFoundException("Emulator backend missing; no preview was started");probes.Add(backend);}
        for(int n=0;n<probes.Count;n++){uint probe;bool done;var scope=new GuardedTestProcess();try{scope.Start(probes[n],new[]{"-version"},Path.GetDirectoryName(probes[n]),Path.Combine(r.LabDirectory,"probe-"+n+".log"));done=scope.Wait(5000,out probe);}finally{scope.Dispose();}
            if(!scope.CleanupVerified)throw new IOException("Probe process cleanup not confirmed");
            if(!done||probe!=0){Json.Save(Path.Combine(r.LabDirectory,"result.json"),new{ok=false,phase="probe",probeIndex=n,exit=probe,timedOut=!done,cleanupVerified=true});return 2;}}
        if(!r.StartAfterProbe){Json.Save(Path.Combine(r.LabDirectory,"result.json"),new{ok=true,phase="probe-only",cleanupVerified=true});return 0;}
        if(r.Arguments==null||Array.IndexOf(r.Arguments,"-no-window")<0||Array.IndexOf(r.Arguments,"-no-audio")<0)throw new ArgumentException("Preview must explicitly disable windows and audio");
        var run=new GuardedTestProcess();uint exit;bool completed;try{run.Start(r.Executable,r.Arguments,Path.GetDirectoryName(r.Executable),Path.Combine(r.LabDirectory,"preview.log"));Console.WriteLine("Preview running in a private desktop and owned process job, with a fixed deadline.");completed=run.Wait(r.TimeoutMilliseconds,out exit);}finally{run.Dispose();}
        Json.Save(Path.Combine(r.LabDirectory,"result.json"),new{ok=completed&&exit==0,phase="preview",exit=exit,timedOut=!completed,cleanupVerified=run.CleanupVerified});return completed&&exit==0&&run.CleanupVerified?0:2;
    }catch(Exception error){Console.Error.WriteLine(error.Message);return 1;}}
}
