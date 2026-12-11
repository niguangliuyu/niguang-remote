using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
namespace Niguang {
    // Used by the real backend and by isolated fixtures. A cover failure must
    // prevent audio/capture preparation from continuing into a half-ready session.
    public static class WallpaperStartup {
        public static bool ChoosePaged(bool forced,bool automatic,Func<bool> tryNative,Action nativeOnly){if(forced&&automatic)throw new ArgumentException("桌面模式参数冲突");if(forced)return true;if(automatic)return !tryNative();nativeOnly();return false;}
        public static string IconModeArgument(bool forced,bool automatic){if(forced&&automatic)throw new ArgumentException("桌面模式参数冲突");return forced?" --paged-icons":automatic?" --auto-icons":"";}
        public static void Prepare(Action display,Action cover,Action audio){display();cover();audio();}
        public static void PrepareAtTargetScale(Action display,Action scale,Action cover,Action audio){display();scale();cover();audio();}
        // A failed child must not consume the entire startup deadline while its
        // cover is already gone. Readiness is valid only while the child lives.
        public static bool WaitForReady(Func<bool> signaled,Func<bool> running,Func<long> elapsed,Action<int> pause,int timeoutMilliseconds){
            if(timeoutMilliseconds<=0)throw new ArgumentOutOfRangeException("timeoutMilliseconds");
            while(running()){
                if(signaled())return running();
                long remaining=timeoutMilliseconds-elapsed();if(remaining<=0)return false;
                pause((int)Math.Min(25L,remaining));
            }
            return false;
        }
    }
    public static class WallpaperAssets {
        public static byte[] Normalize(byte[] bytes){if(bytes==null || bytes.Length==0 || bytes.Length>64*1024*1024)throw new ArgumentException("请选择不超过 64 MB 的图片");using(var stream=new MemoryStream(bytes))using(var image=Image.FromStream(stream,true,true)){
            if(image.Width<16 || image.Height<16 || (long)image.Width*image.Height>120000000)throw new ArgumentException("图片尺寸无效或超过 1.2 亿像素");float ratio=Math.Min(1f,3840f/Math.Max(image.Width,image.Height));using(var bitmap=new Bitmap(Math.Max(1,(int)(image.Width*ratio)),Math.Max(1,(int)(image.Height*ratio)))){using(var graphics=Graphics.FromImage(bitmap)){graphics.Clear(Color.Black);graphics.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;graphics.DrawImage(image,0,0,bitmap.Width,bitmap.Height);}using(var output=new MemoryStream()){var codec=Array.Find(ImageCodecInfo.GetImageEncoders(),c=>c.FormatID==ImageFormat.Jpeg.Guid);using(var parameters=new EncoderParameters(1)){parameters.Param[0]=new EncoderParameter(System.Drawing.Imaging.Encoder.Quality,90L);bitmap.Save(output,codec,parameters);}var result=output.ToArray();if(result.Length>16*1024*1024)throw new ArgumentException("转换后的图片过大，请选择更小的图片");return result;}}}}
        public static void Save(byte[] bytes,string sid){File.WriteAllBytes(Paths.WallpaperImage,bytes);var acl=new FileSecurity();acl.SetAccessRuleProtection(true,false);foreach(var account in new[]{new SecurityIdentifier(WellKnownSidType.LocalSystemSid,null),new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid,null)})acl.AddAccessRule(new FileSystemAccessRule(account,FileSystemRights.FullControl,AccessControlType.Allow));acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(sid),FileSystemRights.Read,AccessControlType.Allow));File.SetAccessControl(Paths.WallpaperImage,acl);}
    }
    public sealed class WallpaperProcess : IDisposable {
        IntPtr job,process;EventWaitHandle desktopRequest,clientControls,forcePages,policyRequest,policyReady,policyError;public bool Running{get{uint code;return process!=IntPtr.Zero && GetExitCodeProcess(process,out code)&&code==259;}}
        public void SetDesktopMode(bool force){if(!Running||forcePages==null)throw new InvalidOperationException("桌面组件未就绪");policyReady.Reset();policyError.Reset();if(force)forcePages.Set();else forcePages.Reset();policyRequest.Set();if(!policyReady.WaitOne(5000)||!Running||policyError.WaitOne(0))throw new InvalidOperationException("桌面模式未能确认，原设置保留");}
        public void DesktopControl(bool show,bool enabled=true){if(!Running||desktopRequest==null||clientControls==null)throw new InvalidOperationException("桌面组件正在变化，请稍后重试");if(show)desktopRequest.Set();else if(enabled)clientControls.Set();else clientControls.Reset();}
        [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct Startup{public int cb;public string reserved,desktop,title;public uint x,y,xSize,ySize,xChars,yChars,fill,flags;public short show,cbReserved;public IntPtr reserved2,input,output,error;}
        [StructLayout(LayoutKind.Sequential)]struct Info{public IntPtr process,thread;public uint pid,tid;}
        [StructLayout(LayoutKind.Sequential)]struct BasicLimit{public long processTime,jobTime;public uint flags;public UIntPtr minWorking,maxWorking;public uint activeProcess;public UIntPtr affinity;public uint priority,scheduling;}
        [StructLayout(LayoutKind.Sequential)]struct Io{public ulong readOps,writeOps,otherOps,readBytes,writeBytes,otherBytes;}
        [StructLayout(LayoutKind.Sequential)]struct Limit{public BasicLimit basic;public Io io;public UIntPtr processMemory,jobMemory,peakProcess,peakJob;}
        [DllImport("kernel32.dll",SetLastError=true)]static extern IntPtr CreateJobObject(IntPtr attributes,string name);
        [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetInformationJobObject(IntPtr job,int type,ref Limit value,int length);
        [DllImport("kernel32.dll",SetLastError=true)]static extern bool AssignProcessToJobObject(IntPtr job,IntPtr process);
        [DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll")]static extern uint ResumeThread(IntPtr thread);
        [DllImport("kernel32.dll")]static extern bool TerminateProcess(IntPtr process,uint code);
        [DllImport("kernel32.dll")]static extern bool GetExitCodeProcess(IntPtr process,out uint code);
        [DllImport("kernel32.dll")]static extern uint WaitForSingleObject(IntPtr handle,uint ms);
        [DllImport("wtsapi32.dll",SetLastError=true)]static extern bool WTSQueryUserToken(uint session,out IntPtr token);
        [DllImport("userenv.dll",SetLastError=true)]static extern bool CreateEnvironmentBlock(out IntPtr environment,IntPtr token,bool inherit);
        [DllImport("userenv.dll")]static extern bool DestroyEnvironmentBlock(IntPtr environment);
        [DllImport("advapi32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateProcessAsUserW(IntPtr token,string app,System.Text.StringBuilder command,IntPtr pa,IntPtr ta,bool inherit,uint flags,IntPtr env,string cwd,ref Startup startup,out Info info);
        public void StartDesktopWorker(string owner,string channel){
            Dispose();if(!System.Text.RegularExpressions.Regex.IsMatch(channel,@"^Global\\niguang-desktop-[a-f0-9]{32}$"))throw new ArgumentException("窗口状态通道无效");
            string exe=Path.Combine(Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName),"Niguang.Agent.exe");IntPtr token=IntPtr.Zero,environment=IntPtr.Zero;Info info=new Info();
            try{job=CreateJobObject(IntPtr.Zero,null);if(job==IntPtr.Zero)throw new Win32Exception();var limit=new Limit{basic=new BasicLimit{flags=0x2000}};if(!SetInformationJobObject(job,9,ref limit,Marshal.SizeOf(limit)))throw new Win32Exception();if(!WTSQueryUserToken(WindowsDesktop.WTSGetActiveConsoleSessionId(),out token))throw new Win32Exception();using(var identity=new WindowsIdentity(token))if(identity.User.Value!=owner)throw new InvalidOperationException("当前桌面用户不匹配");if(!CreateEnvironmentBlock(out environment,token,false))throw new Win32Exception();var startup=new Startup{desktop="winsta0\\default"};startup.cb=Marshal.SizeOf(startup);
                if(!CreateProcessAsUserW(token,exe,new System.Text.StringBuilder("\""+exe+"\" desktop-runtime \""+channel+"\""),IntPtr.Zero,IntPtr.Zero,false,0x08000404,environment,Path.GetDirectoryName(exe),ref startup,out info))throw new Win32Exception();process=info.process;if(!AssignProcessToJobObject(job,process))throw new Win32Exception();if(ResumeThread(info.thread)==0xffffffff)throw new Win32Exception();
            }catch{if(process!=IntPtr.Zero)TerminateProcess(process,1);Dispose();throw;}finally{if(info.thread!=IntPtr.Zero)CloseHandle(info.thread);if(environment!=IntPtr.Zero)DestroyEnvironmentBlock(environment);if(token!=IntPtr.Zero)CloseHandle(token);}
        }
        public void Start(string ownerSid,bool preview=false,uint targetDpi=120,bool pagedIcons=false,bool autoIcons=false,bool iconsOnly=false){
            string iconArgument=WallpaperStartup.IconModeArgument(pagedIcons,autoIcons);
            if(targetDpi<96||targetDpi>480||targetDpi%24!=0)throw new ArgumentOutOfRangeException("targetDpi");
            if(Running)return;Dispose();string exe=Path.Combine(Path.GetDirectoryName(Process.GetCurrentProcess().MainModule.FileName),"Niguang.Wallpaper.exe");if(!File.Exists(exe))throw new FileNotFoundException("缺少实体屏壁纸组件",exe);
            string name="Global\\niguang-wallpaper-"+Guid.NewGuid().ToString("N");var security=new EventWaitHandleSecurity();security.AddAccessRule(new EventWaitHandleAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid,null),EventWaitHandleRights.FullControl,AccessControlType.Allow));security.AddAccessRule(new EventWaitHandleAccessRule(new SecurityIdentifier(ownerSid),EventWaitHandleRights.Modify|EventWaitHandleRights.Synchronize,AccessControlType.Allow));bool created;
            using(var ready=new EventWaitHandle(false,EventResetMode.ManualReset,name,out created,security)){
                desktopRequest=new EventWaitHandle(false,EventResetMode.AutoReset,name+"-desktop",out created,security);clientControls=new EventWaitHandle(false,EventResetMode.ManualReset,name+"-client",out created,security);
                forcePages=new EventWaitHandle(pagedIcons,EventResetMode.ManualReset,name+"-force",out created,security);policyRequest=new EventWaitHandle(false,EventResetMode.AutoReset,name+"-policy",out created,security);policyReady=new EventWaitHandle(false,EventResetMode.ManualReset,name+"-policy-ready",out created,security);policyError=new EventWaitHandle(false,EventResetMode.ManualReset,name+"-policy-error",out created,security);
                IntPtr token=IntPtr.Zero,environment=IntPtr.Zero;Info info=new Info();try{
                    job=CreateJobObject(IntPtr.Zero,null);if(job==IntPtr.Zero)throw new Win32Exception();var limit=new Limit{basic=new BasicLimit{flags=0x2000}};if(!SetInformationJobObject(job,9,ref limit,Marshal.SizeOf(limit)))throw new Win32Exception();
                    if(!WTSQueryUserToken(WindowsDesktop.WTSGetActiveConsoleSessionId(),out token))throw new Win32Exception();var startup=new Startup{desktop="winsta0\\default"};startup.cb=Marshal.SizeOf(startup);
                    if(!CreateEnvironmentBlock(out environment,token,false))throw new Win32Exception();
                    if(!CreateProcessAsUserW(token,exe,new System.Text.StringBuilder("\""+exe+"\" \""+Paths.WallpaperImage+"\" \""+name+"\""+(preview?" --uncovered":"")+(iconsOnly?" --icons-only":"")+" --target-dpi="+targetDpi+iconArgument),IntPtr.Zero,IntPtr.Zero,false,0x08000404,environment,Path.GetDirectoryName(exe),ref startup,out info))throw new Win32Exception();process=info.process;
                    if(!AssignProcessToJobObject(job,process))throw new Win32Exception();if(ResumeThread(info.thread)==0xffffffff)throw new Win32Exception();var clock=Stopwatch.StartNew();if(!WallpaperStartup.WaitForReady(()=>ready.WaitOne(0),()=>Running,()=>clock.ElapsedMilliseconds,Thread.Sleep,10000)){uint code;GetExitCodeProcess(process,out code);if(code==21)throw new InvalidOperationException("目标缩放已应用，但实际桌面工作区仍放不下全部图标；已取消本次壁纸远控，原排列备份已保留。");if(code==22)throw new InvalidOperationException("目标桌面缩放或图标网格未能稳定，已取消本次壁纸远控，原排列备份已保留。");throw new InvalidOperationException("实体屏壁纸未能就绪（组件状态 "+code+"），已取消本次远控");}
                }catch{if(process!=IntPtr.Zero)TerminateProcess(process,1);Dispose();throw;}finally{if(info.thread!=IntPtr.Zero)CloseHandle(info.thread);if(environment!=IntPtr.Zero)DestroyEnvironmentBlock(environment);if(token!=IntPtr.Zero)CloseHandle(token);}
            }
        }
        public void Dispose(){if(job!=IntPtr.Zero){CloseHandle(job);job=IntPtr.Zero;}if(process!=IntPtr.Zero){WaitForSingleObject(process,5000);CloseHandle(process);process=IntPtr.Zero;}if(desktopRequest!=null){desktopRequest.Dispose();desktopRequest=null;}if(clientControls!=null){clientControls.Dispose();clientControls=null;}foreach(var handle in new[]{forcePages,policyRequest,policyReady,policyError})if(handle!=null)handle.Dispose();forcePages=policyRequest=policyReady=policyError=null;}
    }
}


