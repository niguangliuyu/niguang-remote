using System;using System.Diagnostics;using System.Threading;using Niguang;
class DesktopRecoveryRunnerTests {
 static void Check(bool value,string why){if(!value)throw new Exception(why);}
 static int Main(){try{var runner=new DesktopRecoveryRunner();int calls=0;using(var entered=new ManualResetEvent(false))using(var release=new ManualResetEvent(false))using(var serialized=new ManualResetEvent(false)){
  var clock=Stopwatch.StartNew();runner.TryStart(()=>true,()=>{Interlocked.Increment(ref calls);entered.Set();release.WaitOne();});Check(clock.ElapsedMilliseconds<150,"scheduling cannot block status polling");Check(entered.WaitOne(1000),"worker starts");runner.TryStart(()=>true,()=>Interlocked.Increment(ref calls));Check(calls==1,"one active restore at a time");var next=new Thread(()=>runner.Serialize(()=>serialized.Set()));next.Start();Check(!serialized.WaitOne(100),"a new display action cannot overtake restoration");release.Set();Check(next.Join(1000)&&serialized.WaitOne(0),"serial action resumes after restore");for(int i=0;i<100&&runner.Running;i++)Thread.Sleep(10);Check(!runner.Running&&calls==1,"restore is not repeated");}
  var done=new ManualResetEvent(false);runner.TryStart(()=>false,()=>{throw new Exception("must not run");});for(int i=0;i<100&&runner.Running;i++)Thread.Sleep(10);runner.Serialize(()=>done.Set());Check(done.WaitOne(0),"eligibility checked under serial gate");
  Console.WriteLine("PASS: nonblocking status scheduling, bounded single worker, serial topology actions and stale-work rejection; delegates only");return 0;
 }catch(Exception error){Console.WriteLine(error);return 1;}}
}
