using System;
using System.IO;
using System.Net;
using System.Text;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;
namespace Niguang {
    public sealed class SunshinePinController {
        readonly bool foundation;readonly Func<string,object,Dictionary<string,object>> request;
        public SunshinePinController(bool foundation,Func<string,object,Dictionary<string,object>> request){this.foundation=foundation;this.request=request;}
        static string Value(Dictionary<string,object> data,string key){object value;return data.TryGetValue(key,out value)&&value!=null?Convert.ToString(value):"";}
        public HostPairingRequest[] Pending(){
            var result=request(foundation?"/api/pairing/pending":"/api/pin",null);object entries;
            if(!result.TryGetValue(foundation?"requests":"pairings",out entries)||!(entries is IList))throw new InvalidDataException("Sunshine 配对列表格式不受支持，请使用其管理页。");
            var list=new List<HostPairingRequest>();
            foreach(object entry in (IList)entries){var item=entry as Dictionary<string,object>;if(item==null)throw new InvalidDataException("Sunshine 配对列表无效。");
                string id=Value(item,"id"),name=Value(item,foundation?"device_name":"name");
                if(!Regex.IsMatch(id,foundation?@"\A[A-Za-z0-9_-]{1,64}\z":@"\A[0-9a-fA-F]{32}\z")||list.Any(p=>p.Id==id)||list.Count>=32||Encoding.UTF8.GetByteCount(name)>512)throw new InvalidDataException("Sunshine 配对请求标识无效。");
                list.Add(new HostPairingRequest{Id=id,Name=name});
            }return list.ToArray();
        }
        public void Submit(string pin,string id,string name){
            if(pin==null||!Regex.IsMatch(pin,@"\A[0-9]{4}\z"))throw new ArgumentException("请输入手机显示的四位数字 PIN。");
            if(String.IsNullOrWhiteSpace(id))throw new ArgumentException("请先选择待配对设备。");
            if(String.IsNullOrWhiteSpace(name)||Encoding.UTF8.GetByteCount(name)>128||name.Any(Char.IsControl))throw new ArgumentException("设备名称需为 1–128 字节，且不含控制字符。");
            if(!Pending().Any(p=>p.Id==id))throw new InvalidOperationException("该配对请求已失效，请让手机重新显示 PIN，再刷新列表。");
            var body=new Dictionary<string,object>{{"pin",pin},{"name",name}};body[foundation?"id":"pairing_id"]=id;
            var response=request("/api/pin",body);object status;
            if(!response.TryGetValue("status",out status)||!String.Equals(Convert.ToString(status),"true",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Sunshine 未接受该 PIN，请检查手机提示后重试。");
        }
    }
    public sealed class SunshinePairingTransport {
        readonly string certificateFile,authorization;readonly bool foundation;readonly CookieContainer cookies=new CookieContainer();
        const string Origin="https://127.0.0.1:47990";
        sealed class Credentials{public string username{get;set;}public string password{get;set;}}
        public SunshinePairingTransport(Settings settings,string username,string password){
            foundation=HostEditions.Current(settings)==HostEditions.Foundation;
            certificateFile=Path.Combine(HostEditions.DirectoryFor(settings,HostEditions.Current(settings)),"config","credentials","cacert.pem");
            if(String.IsNullOrEmpty(username)&&String.IsNullOrEmpty(password)){
                if(!File.Exists(FoundationHostAudioRuntime.CredentialsPath))throw new InvalidOperationException("请在下方填写 Sunshine 管理账号和密码，仅用于本次配对。");
                byte[] clear=ProtectedData.Unprotect(File.ReadAllBytes(FoundationHostAudioRuntime.CredentialsPath),Encoding.UTF8.GetBytes("niguang-runtime-v1"),DataProtectionScope.LocalMachine);
                try{var credentials=Json.Read<Credentials>(Encoding.UTF8.GetString(clear));username=credentials.username;password=credentials.password;}finally{Array.Clear(clear,0,clear.Length);}
            }
            if(String.IsNullOrEmpty(username)||String.IsNullOrEmpty(password)||username.Length>128||password.Length>512||username.Contains(":")||username.Any(Char.IsControl)||password.Any(c=>c=='\r'||c=='\n'))throw new ArgumentException("请完整填写 Sunshine 管理账号和密码。");
            authorization="Basic "+Convert.ToBase64String(Encoding.UTF8.GetBytes(username+":"+password));
        }
        public Dictionary<string,object> Request(string route,object body){
            if(route!="/api/pin"&&route!="/api/pairing/pending")throw new ArgumentException("不允许的配对接口。");
            string csrf=null;
            if(body!=null&&!foundation){var token=Send("/api/csrf-token",null,null);object value;if(!token.TryGetValue("csrf_token",out value)||String.IsNullOrEmpty(csrf=Convert.ToString(value)))throw new InvalidDataException("无法获取 Sunshine 配对验证令牌。");}
            return Send(route,body,csrf);
        }
        Dictionary<string,object> Send(string route,object body,string csrf){
            byte[] expected;
            try{string pem=File.ReadAllText(certificateFile);var match=Regex.Match(pem,"-----BEGIN CERTIFICATE-----(.*?)-----END CERTIFICATE-----",RegexOptions.Singleline);using(var cert=new X509Certificate2(match.Success?Convert.FromBase64String(match.Groups[1].Value):File.ReadAllBytes(certificateFile)))using(var sha=SHA256.Create())expected=sha.ComputeHash(cert.RawData);}
            catch{throw new InvalidOperationException("无法核对本机 Sunshine 证书，请检查当前宿主配置。");}
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            var req=(HttpWebRequest)WebRequest.Create(Origin+route);req.Proxy=null;req.AllowAutoRedirect=false;req.Timeout=5000;req.ReadWriteTimeout=5000;req.CookieContainer=cookies;req.Headers["Authorization"]=authorization;if(csrf!=null)req.Headers["X-CSRF-Token"]=csrf;
            req.ServerCertificateValidationCallback=(sender,certificate,chain,errors)=>{if(certificate==null)return false;using(var cert=new X509Certificate2(certificate))using(var sha=SHA256.Create()){var actual=sha.ComputeHash(cert.RawData);if(actual.Length!=expected.Length||DateTime.Now<cert.NotBefore||DateTime.Now>cert.NotAfter)return false;int diff=0;for(int i=0;i<actual.Length;i++)diff|=actual[i]^expected[i];return diff==0;}};
            try{
                if(body!=null){req.Method="POST";req.ContentType="application/json";var bytes=Encoding.UTF8.GetBytes(Json.Write(body));req.ContentLength=bytes.Length;using(var stream=req.GetRequestStream())stream.Write(bytes,0,bytes.Length);}
                using(var response=(HttpWebResponse)req.GetResponse())using(var reader=new StreamReader(response.GetResponseStream(),Encoding.UTF8)){var chars=new char[32769];int used=0,n;while((n=reader.Read(chars,used,chars.Length-used))>0){used+=n;if(used>32768)throw new InvalidDataException("Sunshine 配对响应过大。");}return Json.Read<Dictionary<string,object>>(new string(chars,0,used));}
            }catch(WebException error){var response=error.Response as HttpWebResponse;int code=response==null?0:(int)response.StatusCode;if(response!=null)response.Dispose();
                if(code==401||code==403)throw new InvalidOperationException("Sunshine 管理账号验证失败，请填写当前宿主的账号和密码。");
                if(code==404||code==405)throw new InvalidOperationException("当前 Sunshine 版本不支持此配对接口，请使用其管理页。");
                throw new InvalidOperationException(body==null?"无法读取本机 Sunshine 配对请求，请确认宿主已启用。":"PIN 提交结果未确认，请先查看手机状态，不要连续重复提交。");
            }finally{req.Abort();}
        }
    }
}
