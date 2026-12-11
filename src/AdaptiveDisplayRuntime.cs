using System;using System.IO;using System.IO.Pipes;using System.Security.AccessControl;using System.Security.Principal;using System.Text;using System.Threading.Tasks;
namespace Niguang {
 public static class AdaptiveDisplayRuntime {
  public static AdaptiveDisplayCapabilities Read(string owner){string id=Guid.NewGuid().ToString("N");var acl=new PipeSecurity();acl.SetAccessRuleProtection(true,false);foreach(string sid in new[]{owner,"S-1-5-18"})acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(sid),PipeAccessRights.ReadWrite,AccessControlType.Allow));using(var pipe=new NamedPipeServerStream("niguang-display-options-"+id,PipeDirection.In,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,acl)){
   var transfer=Task.Run(()=>{pipe.WaitForConnection();using(var reader=new StreamReader(pipe,Encoding.UTF8,false,1024,true))return Json.Read<AdaptiveDisplayCapabilities>(ControlPipeIo.ReadLine(reader,pipe,10000,65536));});
   try{ConsoleHelper.DisplayOptionsForUser(id,owner);var result=transfer.GetAwaiter().GetResult();if(result==null||result.Version!=1)throw new InvalidDataException("显示能力回复无效");result.Modes=AdaptiveDisplayPolicy.Normalize(result.Modes);return result;}catch{pipe.Dispose();try{transfer.GetAwaiter().GetResult();}catch{}throw;}
  }}
  public static void Helper(string id){Guid parsed;if(!Guid.TryParseExact(id,"N",out parsed))throw new ArgumentException("显示能力标识无效");using(var pipe=new NamedPipeClientStream(".","niguang-display-options-"+id,PipeDirection.Out,PipeOptions.Asynchronous)){pipe.Connect(3000);using(var writer=new StreamWriter(pipe,new UTF8Encoding(false),1024,true)){writer.AutoFlush=true;writer.WriteLine(Json.Write(WindowsDesktop.ReadAdaptiveModes()));}}}
 }
}
