using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;

namespace Niguang {
    public sealed class RemoteCommand {
        public string RequestId {get;set;} public string Action {get;set;} public string Profile {get;set;} public long Expires {get;set;}public int? MobileWidth {get;set;}public int? MobileHeight {get;set;}
        public string Switch{get;set;}public bool? Enabled{get;set;}public string MixerKey{get;set;}public int? Volume{get;set;}public bool? Muted{get;set;}public int? MixerOffset{get;set;}
    }
    public sealed class PollResponse {public RemoteCommand Command {get;set;}}
    public sealed class PairingResponse {public string Code {get;set;}public int ExpiresIn {get;set;}}
    public sealed class RelayClient : IDisposable {
        readonly RelaySettings config;readonly Func<Command,Status> execute;readonly Thread thread;
        readonly Dictionary<string,Status> completed;volatile bool closing;volatile bool online;HttpWebRequest activeRequest;
        public bool Online {get{return online;}}
        string Cache {get{return Path.Combine(Paths.Root,"relay-results.json");}}
        public RelayClient(RelaySettings config,Func<Command,Status> execute){
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            this.config=config;this.execute=execute;
            var uri=new Uri(config.Url);
            if(uri.Scheme!="https" || uri.AbsolutePath!="/" || uri.UserInfo!="" || !String.IsNullOrEmpty(uri.Query) || !String.IsNullOrEmpty(uri.Fragment))throw new InvalidDataException("控制服务器地址必须是 HTTPS 根地址");
            if(config.CertificateSha256==null || config.CertificateSha256.Length!=64 || String.IsNullOrEmpty(config.Token))throw new InvalidDataException("控制通道配对信息不完整");
            completed=File.Exists(Cache)?Json.Read<Dictionary<string,Status>>(File.ReadAllText(Cache)):new Dictionary<string,Status>();
            thread=new Thread(Loop){IsBackground=true};
        }
        public void Start(){thread.Start();}
        public string CreatePairing(){return Json.Read<PairingResponse>(Post("/agent/pair",new{})).Code;}
        string Post(string path,object body){
            var req=(HttpWebRequest)WebRequest.Create(config.Url.TrimEnd('/')+path);activeRequest=req;req.Method="POST";req.Proxy=null;req.AllowAutoRedirect=false;req.Timeout=35000;req.ReadWriteTimeout=35000;req.ContentType="application/json";req.Headers["Authorization"]="Bearer "+config.Token;
            req.ServerCertificateValidationCallback=(sender,certificate,chain,errors)=>{
                if(certificate==null)return false;
                using(var cert=new X509Certificate2(certificate)){
                    if(DateTime.Now<cert.NotBefore || DateTime.Now>cert.NotAfter)return false;
                    using(var sha=SHA256.Create()){var actual=BitConverter.ToString(sha.ComputeHash(cert.RawData)).Replace("-","").ToLowerInvariant();return actual==config.CertificateSha256.ToLowerInvariant();}
                }
            };
            byte[] data=Encoding.UTF8.GetBytes(Json.Write(body));req.ContentLength=data.Length;
            using(var output=req.GetRequestStream())output.Write(data,0,data.Length);
            using(var response=req.GetResponse())using(var stream=response.GetResponseStream())using(var bytes=new MemoryStream()){
                var buffer=new byte[4096];int read;while((read=stream.Read(buffer,0,buffer.Length))>0){bytes.Write(buffer,0,read);if(bytes.Length>65536)throw new InvalidDataException("控制响应过大");}
                return Encoding.UTF8.GetString(bytes.ToArray());
            }
        }
        void Loop(){
            int retry=1;string pendingId=null;Status pendingResult=null;
            while(!closing){try{
                if(pendingId!=null){Post("/agent/result",new{RequestId=pendingId,Result=pendingResult});pendingId=null;pendingResult=null;}
                var response=Json.Read<PollResponse>(Post("/agent/poll",new{Status=execute(new Command{Action="status"})}));online=true;retry=1;
                var c=response.Command;if(c==null)continue;
                Status result;
                if(String.IsNullOrEmpty(c.RequestId) || c.RequestId.Length>64)throw new InvalidDataException("请求标识无效");
                if(!completed.TryGetValue(c.RequestId,out result)){
                    if(c.Action!="activate" && c.Action!="activate_mobile" && c.Action!="activate_adaptive" && c.Action!="get_display_options" && c.Action!="deactivate" && c.Action!="set_profile" && c.Action!="set_session_switch" && c.Action!="desktop_control" && c.Action!="get_audio_mixer" && c.Action!="set_audio_mixer")result=new Status{Ok=false,Message="不支持的远程操作"};
                    else if(c.Expires<DateTimeOffset.UtcNow.ToUnixTimeSeconds())result=new Status{Ok=false,Message="命令已过期，未执行"};
                    else result=execute(new Command{Action=c.Action,Profile=c.Profile,MobileWidth=c.MobileWidth,MobileHeight=c.MobileHeight,Switch=c.Switch,Enabled=c.Enabled,MixerKey=c.MixerKey,Volume=c.Volume,Muted=c.Muted,MixerOffset=c.MixerOffset});
                    if(completed.Count>=128)completed.Clear();completed[c.RequestId]=result;Json.Save(Cache,completed);
                }
                pendingId=c.RequestId;pendingResult=result;
            }catch(Exception e){
                online=false;
                if(!closing){Paths.Log("relay unavailable: "+e.GetType().Name+" "+e.Message);for(int i=0;i<retry*10 && !closing;i++)Thread.Sleep(100);retry=Math.Min(20,retry*2);}
            }}
        }
        public void Dispose(){closing=true;try{if(activeRequest!=null)activeRequest.Abort();}catch{}thread.Join(2000);}
    }
}
