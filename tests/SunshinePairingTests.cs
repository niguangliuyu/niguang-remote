using System;
using System.Collections.Generic;
using Niguang;
class SunshinePairingTests {
 static int checks,posts;static void Check(bool value,string label){checks++;if(!value)throw new Exception(label);}
 static void Reject(Action action,string label){bool rejected=false;try{action();}catch{rejected=true;}Check(rejected,label);}
 static Dictionary<string,object> Parse(string json){return Json.Read<Dictionary<string,object>>(json);}
 static int Main(){
  foreach(bool foundation in new[]{false,true}){
   string id=foundation?"pending_phone-1":"0123456789abcdef0123456789abcdef";
   string payload=foundation?"{\"requests\":[{\"id\":\""+id+"\",\"device_name\":\"Phone\"}]}":"{\"pairings\":[{\"id\":\""+id+"\",\"name\":\"Phone\"}]}";
   bool stale=false;posts=0;
   var api=new SunshinePinController(foundation,(route,body)=>{
    if(body==null){Check(route==(foundation?"/api/pairing/pending":"/api/pin"),"edition-specific read-only route");return Parse(stale?(foundation?"{\"requests\":[]}":"{\"pairings\":[]}"):payload);}
    posts++;Check(route=="/api/pin","only explicit PIN endpoint mutated");var data=Parse(Json.Write(body));Check((string)data["pin"]=="0123","leading zero preserved");Check((string)data[foundation?"id":"pairing_id"]==id,"explicit request ID sent");Check(!data.ContainsKey(foundation?"pairing_id":"id"),"other edition ID not guessed");return Parse(foundation?"{\"status\":\"true\"}":"{\"status\":true}");
   });
   Check(api.Pending().Length==1&&posts==0,"listing never submits");api.Submit("0123",id,"Phone");Check(posts==1,"one explicit submit");
   foreach(string pin in new[]{"123","12345","１２３４","12a4","1234\n",""})Reject(()=>api.Submit(pin,id,"Phone"),"invalid PIN rejected before HTTP");Check(posts==1,"invalid PIN does not submit");
   Reject(()=>api.Submit("0123","","Phone"),"request selection required");Reject(()=>api.Submit("0123",id,new string('界',43)),"UTF-8 name bound");Reject(()=>api.Submit("0123",id,"bad\nname"),"control chars rejected");
   stale=true;Reject(()=>api.Submit("0123",id,"Phone"),"stale selection rejected");Check(posts==1,"stale request never posts");
  }
  foreach(string payload in new[]{"{}","{\"requests\":[{}]}","{\"requests\":[{\"id\":\"bad/id\"}]}","{\"requests\":[{\"id\":\"dup\"},{\"id\":\"dup\"}]}"})Reject(()=>new SunshinePinController(true,(r,b)=>Parse(payload)).Pending(),"malformed pending list rejected");
  posts=0;var denial=new SunshinePinController(true,(r,b)=>{if(b!=null){posts++;return Parse("{\"status\":false}");}return Parse("{\"requests\":[{\"id\":\"phone\"}]}");});Reject(()=>denial.Submit("0123","phone","Phone"),"false status cannot report success");Check(posts==1,"failure is never automatically retried");
  var settings=new Settings{OwnerSid="fixture"};using(var agent=new AgentHost(settings,true)){string before=agent.Execute(new Command{Action="status"}).State;Check(!agent.Execute(new Command{Action="host_pair_pin",HostPin="0123"}).Ok,"preview does not connect real host");Check(agent.Execute(new Command{Action="status"}).State==before,"PIN failure preserves lifecycle");}
  Console.WriteLine("PASS: "+checks+" selected-request, version-specific PIN, validation, no-retry and lifecycle checks; fake transport only");return 0;
 }
}
