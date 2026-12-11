using System;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Collections.Generic;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace Niguang {
    public sealed class RemoteMixer {
        readonly IAudioMixer backend;
        public RemoteMixer(IAudioMixer backend){this.backend=backend;}
        static string Key(MixerItem item){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(item.Key))).Replace("-","").ToLowerInvariant();}
        static RemoteMixerItem Export(MixerItem item){return new RemoteMixerItem{Key=Key(item),Name=(item.Name??"应用").Substring(0,Math.Min(80,(item.Name??"应用").Length)),Volume=item.Volume,Muted=item.Muted};}
        static void ValidateOffset(int offset){if(offset<0 || offset>4096 || offset%24!=0)throw new ArgumentException("音量列表页码无效");}
        static RemoteMixerSnapshot Export(MixerSnapshot data,int offset){return new RemoteMixerSnapshot{DeviceName=data.DeviceName,Master=Export(data.Master),Apps=(data.Apps??new MixerItem[0]).Skip(offset).Take(24).Select(Export).ToArray(),Offset=offset,TotalApps=data.Apps==null?0:data.Apps.Length};}
        public RemoteMixerSnapshot Read(int offset=0){
            ValidateOffset(offset);return Export(backend.Read(),offset);
        }
        public RemoteMixerSnapshot Write(string key,int? volume,bool? muted,int offset=0){
            ValidateOffset(offset);
            if(key==null || key.Length!=64 || !key.All(c=>"0123456789abcdef".Contains(c)) || (!volume.HasValue && !muted.HasValue) || (volume.HasValue && (volume<0 || volume>100)))throw new ArgumentException("音量操作参数无效");
            var data=backend.Read();var items=new List<MixerItem>{data.Master};items.AddRange(data.Apps??new MixerItem[0]);var item=items.FirstOrDefault(x=>Key(x)==key);
            if(item==null)throw new InvalidOperationException("播放设备或应用已变化，请刷新音量列表后重试");
            var user=backend as UserSessionMixer;
            if(user!=null)return Export(user.WriteAndRead(item.Target,volume,muted),offset);
            backend.Write(item.Target,volume,muted);return Export(backend.Read(),offset);
        }
    }
    public sealed class MixerExchange {public MixerTarget Target{get;set;}public int? Volume{get;set;}public bool? Muted{get;set;}public MixerSnapshot Snapshot{get;set;}public string Error{get;set;}}
    public sealed class UserSessionMixer : IAudioMixer {
        readonly string owner;
        public UserSessionMixer(string owner){this.owner=owner;}
        public MixerSnapshot Read(){return Exchange(new MixerExchange()).Snapshot;}
        public void Write(MixerTarget target,int? volume,bool? muted){Exchange(new MixerExchange{Target=target,Volume=volume,Muted=muted});}
        public MixerSnapshot WriteAndRead(MixerTarget target,int? volume,bool? muted){return Exchange(new MixerExchange{Target=target,Volume=volume,Muted=muted}).Snapshot;}
        MixerExchange Exchange(MixerExchange request){
            string id=Guid.NewGuid().ToString("N"),name="niguang-mixer-"+id;var acl=new PipeSecurity();acl.SetAccessRuleProtection(true,false);
            foreach(string sid in new[]{owner,"S-1-5-18","S-1-5-32-544"})acl.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(sid),PipeAccessRights.ReadWrite,AccessControlType.Allow));
            using(var pipe=new NamedPipeServerStream(name,PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.Asynchronous,4096,4096,acl)){
                var transfer=Task.Run(()=>{pipe.WaitForConnection();using(var reader=new StreamReader(pipe,Encoding.UTF8,false,1024,true))using(var writer=new StreamWriter(pipe,new UTF8Encoding(false),1024,true)){writer.AutoFlush=true;writer.WriteLine(Json.Write(request));return Json.Read<MixerExchange>(ControlPipeIo.ReadLine(reader,pipe,10000,1024*1024));}});
                try{ConsoleHelper.MixerForUser(id,owner);var result=transfer.GetAwaiter().GetResult();if(result.Error!=null)throw new InvalidOperationException(result.Error);if(result.Snapshot==null)throw new InvalidDataException("音量助手没有返回列表");return result;}
                catch{pipe.Dispose();try{transfer.GetAwaiter().GetResult();}catch{}throw;}
            }
        }
        public static void Helper(string id){
            if(id==null || id.Length!=32 || !id.All(c=>"0123456789abcdef".Contains(c)))throw new ArgumentException("音量助手标识无效");
            using(var pipe=new NamedPipeClientStream(".","niguang-mixer-"+id,PipeDirection.InOut,PipeOptions.Asynchronous)){
                pipe.Connect(3000);using(var reader=new StreamReader(pipe,Encoding.UTF8,false,1024,true))using(var writer=new StreamWriter(pipe,new UTF8Encoding(false),1024,true)){
                    writer.AutoFlush=true;MixerExchange result;try{var request=Json.Read<MixerExchange>(ControlPipeIo.ReadLine(reader,pipe,5000,65536));var mixer=new WindowsAudioMixer();if(request.Target!=null)mixer.Write(request.Target,request.Volume,request.Muted);result=new MixerExchange{Snapshot=mixer.Read()};}catch(Exception e){result=new MixerExchange{Error=e.Message};}writer.WriteLine(Json.Write(result));
                }
            }
        }
    }
    public sealed class PreviewSessionMixer : IAudioMixer {
        readonly MixerSnapshot data=new MixerSnapshot{DeviceName="预览播放设备",Master=new MixerItem{Key="master",Name="当前设备音量",Volume=70,Target=new MixerTarget{Device=true,EndpointId="preview"}},Apps=new[]{new MixerItem{Key="music",Name="音乐",Volume=50,Target=new MixerTarget{EndpointId="preview",Sessions=new[]{"music"}}}}};
        public MixerSnapshot Read(){return data;}public void Write(MixerTarget target,int? volume,bool? muted){var item=target.Device?data.Master:data.Apps[0];if(volume.HasValue)item.Volume=volume.Value;if(muted.HasValue)item.Muted=muted.Value;}
    }
}
