using System;using System.Collections.Generic;using Niguang;
class WallpaperStartupTests {
 static int Main(){try{var calls=new List<string>();WallpaperStartup.Prepare(()=>calls.Add("display"),()=>calls.Add("cover-ready"),()=>calls.Add("audio"));if(String.Join(",",calls)!="display,cover-ready,audio")throw new Exception("Cover must be ready before audio/capture preparation");
  for(int fail=0;fail<3;fail++){calls.Clear();int stage=0;Action<string> step=name=>{calls.Add(name);if(stage++==fail)throw new InvalidOperationException("injected");};bool refused=false;try{WallpaperStartup.Prepare(()=>step("display"),()=>step("cover-ready"),()=>step("audio"));}catch(InvalidOperationException){refused=true;}if(!refused||calls.Count!=fail+1)throw new Exception("Failure must stop downstream work");}
  calls.Clear();WallpaperStartup.PrepareAtTargetScale(()=>calls.Add("display"),()=>calls.Add("target-scale"),()=>calls.Add("cover-and-icons"),()=>calls.Add("audio"));if(String.Join(",",calls)!="display,target-scale,cover-and-icons,audio")throw new Exception("Target scale must precede actual icon placement");
  for(int fail=0;fail<4;fail++){calls.Clear();int stage=0;Action<string> step=name=>{calls.Add(name);if(stage++==fail)throw new InvalidOperationException("injected");};bool refused=false;try{WallpaperStartup.PrepareAtTargetScale(()=>step("display"),()=>step("target-scale"),()=>step("cover-and-icons"),()=>step("audio"));}catch(InvalidOperationException){refused=true;}if(!refused||calls.Count!=fail+1)throw new Exception("Scaled startup failure must stop downstream work");}
  long ms=0;bool ready=WallpaperStartup.WaitForReady(()=>ms>=50,()=>true,()=>ms,p=>ms+=p,10000);if(!ready||ms!=50)throw new Exception("Living child readiness must complete promptly");
  ms=0;ready=WallpaperStartup.WaitForReady(()=>false,()=>ms<100,()=>ms,p=>ms+=p,10000);if(ready||ms>125)throw new Exception("Exited child must not consume the 10-second deadline");
  ms=0;ready=WallpaperStartup.WaitForReady(()=>false,()=>true,()=>ms,p=>ms+=p,120);if(ready||ms!=120)throw new Exception("Hung child must stop at deadline");
  int reads=0;ready=WallpaperStartup.WaitForReady(()=>true,()=>++reads==1,()=>0,p=>{},10000);if(ready)throw new Exception("Child exiting during readiness check cannot report success");
  int measured=0,nativeOnly=0;
  if(WallpaperStartup.ChoosePaged(false,true,()=>{measured++;return true;},()=>nativeOnly++))throw new Exception("Measured fit must use native desktop");
  if(!WallpaperStartup.ChoosePaged(false,true,()=>{measured++;return false;},()=>nativeOnly++))throw new Exception("Measured overflow must use pages");
  if(!WallpaperStartup.ChoosePaged(true,false,()=>{throw new Exception("forced should not measure");},()=>nativeOnly++))throw new Exception("Legacy forced paging");
  if(WallpaperStartup.ChoosePaged(false,false,()=>{throw new Exception("legacy should not measure");},()=>nativeOnly++))throw new Exception("Legacy native path");
  if(measured!=2||nativeOnly!=1)throw new Exception("Desktop decision has duplicate work");bool propagated=false;try{WallpaperStartup.ChoosePaged(false,true,()=>{throw new InvalidOperationException("DPI or Shell error");},()=>{});}catch(InvalidOperationException){propagated=true;}if(!propagated)throw new Exception("Only capacity shortage allows fallback");
  if(WallpaperStartup.IconModeArgument(false,true)!=" --auto-icons")throw new Exception("Auto launcher contract");
  Console.WriteLine("PASS: startup stage failures, auto native/overflow choice, error propagation and readiness races; delegates only, no real display or service");return 0;
 }catch(Exception e){Console.Error.WriteLine(e.Message);return 1;}}
}
