using System;using System.IO;using System.Security.Principal;using Niguang;
class UserMixerIntegrationTests {
 static int Main(string[] args){if(args.Length==2 && args[0]=="mixer-helper")return AgentProgram.Main(args);
  string output=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"user-mixer-integration.json");
  try{if(!WindowsIdentity.GetCurrent().IsSystem)throw new Exception("Run this read-only integration probe as SYSTEM");var snapshot=new UserSessionMixer(args[0]).Read();if(snapshot.Master==null || snapshot.Master.Target==null || String.IsNullOrEmpty(snapshot.EndpointId))throw new Exception("Missing logged-user mixer snapshot");Json.Save(output,new{ok=true,loggedUser= args[0],deviceName=snapshot.DeviceName,masterVolume=snapshot.Master.Volume,masterMuted=snapshot.Master.Muted,appCount=snapshot.Apps.Length,readOnly=true,displayChanged=false});return 0;}
  catch(Exception e){Json.Save(output,new{ok=false,error=e.ToString()});return 1;}
 }
}
