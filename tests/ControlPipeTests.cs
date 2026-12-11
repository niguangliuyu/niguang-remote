using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Niguang;
class ControlPipeTests {
 static void Check(bool value,string message){if(!value)throw new Exception(message);}
 static string Name(){return "niguang-test-"+Guid.NewGuid().ToString("N");}
 static void ReadDeadlineAndBound(){
  string name=Name();using(var server=new NamedPipeServerStream(name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096))
  using(var client=new NamedPipeClientStream(".",name,PipeDirection.InOut,PipeOptions.Asynchronous)){
   var connected=server.WaitForConnectionAsync();client.Connect(1000);connected.Wait();
   using(var reader=new StreamReader(server,Encoding.UTF8,false,1024,true)){
    var bytes=Encoding.UTF8.GetBytes("{\"Action\":");client.Write(bytes,0,bytes.Length);
    var watch=Stopwatch.StartNew();bool timedOut=false;try{ControlPipeIo.ReadLine(reader,server,150,256);}catch(System.TimeoutException){timedOut=true;}
    Check(timedOut && watch.ElapsedMilliseconds<3000,"partial command read must be bounded and cancel pending I/O");
   }
  }
  name=Name();using(var server=new NamedPipeServerStream(name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096))
  using(var client=new NamedPipeClientStream(".",name,PipeDirection.InOut,PipeOptions.Asynchronous)){
   var connected=server.WaitForConnectionAsync();client.Connect(1000);connected.Wait();var bytes=Encoding.UTF8.GetBytes("123456789\n");client.Write(bytes,0,bytes.Length);
   using(var reader=new StreamReader(server,Encoding.UTF8,false,1024,true)){bool rejected=false;try{ControlPipeIo.ReadLine(reader,server,1000,8);}catch(InvalidDataException){rejected=true;}Check(rejected,"oversize line must be rejected before execution");}
  }
 }
 static void SlowReplyAndUnknownOutcome(){
  foreach(bool loseReply in new[]{false,true}){
   string name=Name();int executions=0;
   using(var server=new NamedPipeServerStream(name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096)){
    var handler=Task.Run(()=>{server.WaitForConnection();try{using(var reader=new StreamReader(server,Encoding.UTF8,false,1024,true))using(var writer=new StreamWriter(server,new UTF8Encoding(false),1024,true)){
     ControlPipeIo.ReadLine(reader,server,2000,4096);Interlocked.Increment(ref executions);Thread.Sleep(450);
     try{writer.AutoFlush=true;ControlPipeIo.WriteLine(writer,server,Json.Write(new Status{Ok=true,State="ready"}),1000);}catch(IOException){}catch(ObjectDisposedException){}
    }}catch(IOException){if(!loseReply)throw;}});
    bool unknown=false;try{var status=PipeClient.SendTo(name,new Command{Action="set_host_edition",HostEdition="foundation"},loseReply?100:2000);Check(!loseReply && status.Ok,"valid slow reply must succeed");}catch(ControlOutcomeUnknownException){unknown=true;}
    Check(unknown==loseReply,"lost acknowledgement must be reported as unknown, not as rollback or confirmed failure");
    handler.GetAwaiter().GetResult();Check(executions==1,"client must not retry a mutation after a lost reply");
   }
  }
  Check(PipeClient.ResponseTimeoutMilliseconds(new Command{Action="set_host_edition"})>=180000,"host switch and recovery need a generous response budget");
  Check(PipeClient.ResponseTimeoutMilliseconds(new Command{Action="status"})<=15000,"read-only status has a shorter response budget");
 }
 static void BlockedWriterIsCancelled(){
  string name=Name();using(var server=new NamedPipeServerStream(name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096))
  using(var client=new NamedPipeClientStream(".",name,PipeDirection.InOut,PipeOptions.Asynchronous)){
   var connected=server.WaitForConnectionAsync();client.Connect(1000);connected.Wait();
   var writer=new StreamWriter(server,new UTF8Encoding(false),1024,true);var watch=Stopwatch.StartNew();bool timedOut=false;
   try{ControlPipeIo.WriteLine(writer,server,new string('x',1024*1024),150);}catch(System.TimeoutException){timedOut=true;}
   finally{try{writer.Dispose();}catch(IOException){}catch(ObjectDisposedException){}}
   Check(timedOut && watch.ElapsedMilliseconds<3000,"a connected client that never reads must not retain a writer forever");
  }
 }
 static void OldCallerAndHalfConnectionRecovery(){
  using(var host=new AgentHost(new Settings{OwnerSid=WindowsIdentity.GetCurrent().User.Value},true)){
   host.Start();string name=host.PipeName;
   Check(PipeClient.Send(new Command{Action="activate"},true).State=="ready","prepare active session for incomplete command test");
   using(var incomplete=new NamedPipeClientStream(".",name,PipeDirection.InOut)){
    incomplete.Connect(1500);byte[] bytes=Encoding.UTF8.GetBytes("{\"Action\":\"deactivate\"}");incomplete.Write(bytes,0,bytes.Length);
    Thread.Sleep(ControlPipeIo.RequestTimeoutMilliseconds+800);
    Check(PipeClient.Send(new Command{Action="status"},true).State=="ready","unterminated mutation must not execute; server must recover and retain active session");
   }
   PipeClient.Send(new Command{Action="deactivate"},true);
   using(var legacy=new NamedPipeClientStream(".",name,PipeDirection.InOut)){
    legacy.Connect(1500);using(var writer=new StreamWriter(legacy,new UTF8Encoding(false),1024,true))using(var reader=new StreamReader(legacy,Encoding.UTF8,false,1024,true)){
     writer.AutoFlush=true;writer.WriteLine("{\"Action\":\"activate\"}");var result=Json.Read<Status>(reader.ReadLine());Check(result.Ok && result.State=="ready","existing synchronous clients remain compatible");
    }
   }
   Check(PipeClient.Send(new Command{Action="deactivate"},true).Ok,"healthy requests still work after cleanup");
  }
 }
 static int Main(){try{ReadDeadlineAndBound();BlockedWriterIsCancelled();SlowReplyAndUnknownOutcome();OldCallerAndHalfConnectionRecovery();Console.WriteLine("PASS: bounded/cancelled reads and blocked writes, line size limit, slow replies, unknown outcome without retry, incomplete mutation not executed, server recovery, legacy protocol");return 0;}catch(Exception error){Console.Error.WriteLine(error);return 1;}}
}
