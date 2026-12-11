using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace Niguang {
    public static class HostAudioConfiguration {
        public static string ForSession(string text,bool foundation,bool muted,string virtualId){
            if(!foundation && !muted)return text;
            foreach(string key in new[]{"audio_sink","virtual_sink"}){
                text=System.Text.RegularExpressions.Regex.Replace(text,@"(?m)^\s*"+key+@"\s*=.*(?:\r?\n|$)","");
                text+=Environment.NewLine+key+" = "+(foundation && key=="audio_sink"?"":virtualId)+Environment.NewLine;
            }
            return text;
        }
    }
    public interface IHostAudioRuntime {int SetPlayback(bool enabled);}
    public sealed class LiveAudioController {
        readonly IHostAudioRuntime runtime;readonly Action<bool> localMute;
        public LiveAudioController(IHostAudioRuntime runtime,Action<bool> localMute){this.runtime=runtime;this.localMute=localMute;}
        public bool Apply(bool muted,bool previous){
            try{
                if(muted)localMute(true);
                int active=runtime.SetPlayback(!muted);
                if(active==0){localMute(previous);return false;}
                if(!muted)localMute(false);return true;
            }catch{
                bool restored=true;try{runtime.SetPlayback(!previous);}catch{restored=false;}
                try{localMute(previous);}catch{restored=false;}
                throw new InvalidOperationException(restored?"电脑声音切换未完成，已回退声音设置，画面连接保留；请重试音频开关":"电脑声音切换和回退未完全确认，画面连接保留；请检查声音后重试开关");
            }
        }
    }
    public sealed class FoundationHostAudioRuntime : IHostAudioRuntime {
        readonly Func<string,object,Dictionary<string,object>> transport;
        public static string CredentialsPath{get{return Path.Combine(Paths.Root,"sunshine-runtime.bin");}}
        public FoundationHostAudioRuntime(){transport=Request;}
        public FoundationHostAudioRuntime(Func<string,object,Dictionary<string,object>> transport){this.transport=transport;}
        IEnumerable ReadSessions(){
            var result=transport("/api/runtime/sessions",null);object value;
            if(!result.TryGetValue("success",out value) || !Object.Equals(value,true))throw new InvalidOperationException("无法读取当前音频会话");
            if(!result.TryGetValue("sessions",out value) || !(value is IList))throw new InvalidDataException("音频会话响应无效");
            return (IEnumerable)value;
        }
        public int Inspect(){int count=0;foreach(object item in ReadSessions()){var session=item as Dictionary<string,object>;if(session!=null && Convert.ToString(session["state"])=="RUNNING")count++;}return count;}
        public int SetPlayback(bool enabled){
            object value;
            int count=0;var clients=new HashSet<string>(StringComparer.Ordinal);
            foreach(object item in ReadSessions()){var session=item as Dictionary<string,object>;if(session==null || Convert.ToString(session["state"])!="RUNNING")continue;count++;
                if(Convert.ToBoolean(session["host_audio"])!=enabled){string name=Convert.ToString(session["client_name"]);if(String.IsNullOrEmpty(name))throw new InvalidDataException("音频会话没有客户端标识");clients.Add(name);}}
            foreach(string name in clients){var response=transport("/api/runtime/audio",new {clientname=name,enabled=enabled});if(!response.TryGetValue("success",out value) || !Object.Equals(value,true))throw new InvalidOperationException("当前音频会话正在变化，请稍后重试");}
            return count;
        }
        sealed class Credentials{public string username{get;set;}public string password{get;set;}}
        static Dictionary<string,object> Request(string route,object body){
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            byte[] clear=ProtectedData.Unprotect(File.ReadAllBytes(CredentialsPath),Encoding.UTF8.GetBytes("niguang-runtime-v1"),DataProtectionScope.LocalMachine);Credentials credentials;
            try{credentials=Json.Read<Credentials>(Encoding.UTF8.GetString(clear));}finally{Array.Clear(clear,0,clear.Length);}
            if(String.IsNullOrEmpty(credentials.username) || String.IsNullOrEmpty(credentials.password))throw new InvalidDataException("音频控制尚未配置");
            string authorization="Basic "+Convert.ToBase64String(Encoding.UTF8.GetBytes(credentials.username+":"+credentials.password));
            // Foundation authenticates explicit Basic requests directly. Its
            // session-cookie CSRF flow does not use the legacy csrf-token API.
            return Send(route,body,authorization,null);
        }
        static Dictionary<string,object> Send(string route,object body,string authorization,string csrf){
            var request=(HttpWebRequest)WebRequest.Create("https://localhost:47990"+route);request.Proxy=null;request.AllowAutoRedirect=false;request.Timeout=8000;request.ReadWriteTimeout=8000;
            request.ServerCertificateValidationCallback=(s,certificate,chain,errors)=>true;request.Headers["Authorization"]=authorization;request.Headers["Origin"]="https://localhost:47990";
            if(body!=null){request.Method="POST";request.ContentType="application/json";var bytes=Encoding.UTF8.GetBytes(Json.Write(body));request.ContentLength=bytes.Length;using(var output=request.GetRequestStream())output.Write(bytes,0,bytes.Length);}
            using(var response=(HttpWebResponse)request.GetResponse())using(var reader=new StreamReader(response.GetResponseStream()))return Json.Read<Dictionary<string,object>>(reader.ReadToEnd());
        }
    }
}
