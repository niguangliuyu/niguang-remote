// Pure data fixtures: no Shell view, display API, service or installed program calls.
using System;using System.Drawing;using System.Linq;using System.Collections.Generic;using Niguang;
class IconTargetScaleTests {
 static int checks;
 static void Check(bool ok,string text){checks++;if(!ok)throw new Exception(text);}
 static void Refuse<T>(Action action,string text)where T:Exception{try{action();}catch(T){checks++;return;}throw new Exception(text);}
 static DesktopIcons.Snapshot Copy(DesktopIcons.Snapshot value){return Json.Read<DesktopIcons.Snapshot>(Json.Write(value));}
 class Store:DesktopIcons.ISnapshotStore {
  public DesktopIcons.Snapshot Saved;public bool Completed;public bool Exists{get{return Saved!=null&&!Completed;}}
  public DesktopIcons.Snapshot Load(){return Copy(Saved);}public void SaveNew(DesktopIcons.Snapshot value){if(Exists)throw new Exception("overwrite");Saved=Copy(value);}public void Complete(){Completed=true;}
 }
 class Workspace:DesktopIcons.IWorkspace,DesktopIcons.IWorkspaceDpi,DesktopIcons.IWorkspaceViewDpi {
  public DesktopIcons.Snapshot Data=new DesktopIcons.Snapshot{Schema=2};public int Calls;public uint CurrentDpi=144;public Point Grid=new Point(115,147);public bool Arrange,ChangeDpiOnApply;public Action BeforeCapture;
  public Workspace(int count){for(int n=0;n<count;n++)Data.Items.Add(new DesktopIcons.Icon{Identity="fixture-"+n,Pidl="pidl-"+n,X=10+n*10,Y=20+n*7});}
  public uint Dpi{get{return CurrentDpi;}}public uint ViewDpi{get{return 144;}}public Point Origin{get{return Point.Empty;}}public Point Spacing{get{return Grid;}}public bool AutoArrange{get{return Arrange;}}
  public DesktopIcons.Snapshot Capture(){if(BeforeCapture!=null)BeforeCapture();var state=Copy(Data);state.DesktopDpi=CurrentDpi;return state;}
  public void Apply(IList<DesktopIcons.Placement> plan){Calls++;foreach(var item in plan){var current=Data.Items.Single(i=>i.Identity==item.Item.Identity);current.X=item.Position.X;current.Y=item.Position.Y;}if(ChangeDpiOnApply){ChangeDpiOnApply=false;CurrentDpi=144;Grid=new Point(115,147);}}
 }
 static string Positions(Workspace view){return String.Join(";",view.Data.Items.Select(i=>i.Identity+":"+i.X+","+i.Y));}
 static void Target(Workspace view){view.CurrentDpi=96;view.Grid=new Point(77,98);}
 static void Original(Workspace view){view.CurrentDpi=144;view.Grid=new Point(115,147);}
 static void Placement(){
  var work=new Rectangle(0,0,1280,608);var actualWork=new Rectangle(0,0,1280,606);var view=new Workspace(86);var store=new Store();string original=Positions(view);
  Refuse<DesktopIcons.CapacityException>(()=>DesktopIcons.Transaction.Plan(view,work),"old physical grid must fail the small workspace");
  var estimate=DesktopIcons.Transaction.Estimate(view,work,96);Check(estimate.MeasuredSpacing==new Point(115,147)&&estimate.EstimatedSpacing==new Point(77,98)&&estimate.Capacity==96,"150% to 100% prediction uses conservative rounding");Check(view.Calls==0&&Positions(view)==original,"prediction is read-only");
  DesktopIcons.Transaction.SaveForTarget(view,store,work,96);Check(store.Saved.DesktopDpi==144&&Positions(view)==original&&view.Calls==0,"save original positions and DPI before target changes");string saved=Json.Write(store.Saved);
  Refuse<InvalidOperationException>(()=>DesktopIcons.Transaction.SaveForTarget(view,store,work,96),"do not overwrite an existing snapshot");Check(Json.Write(store.Saved)==saved,"existing backup intact");
  Refuse<DesktopIcons.DpiNotReadyException>(()=>DesktopIcons.Transaction.PlaceAtDpi(view,store,actualWork,96),"DPI must be real before placement");Check(view.Calls==0,"wrong target DPI cannot move icons");
  Target(view);view.Grid=new Point(115,147);Refuse<DesktopIcons.CapacityException>(()=>DesktopIcons.Transaction.PlaceAtDpi(view,store,actualWork,96),"predicted fit cannot bypass actual grid capacity");Check(view.Calls==0&&store.Exists,"actual overflow retains backup without moving");
  Target(view);Refuse<DesktopIcons.CapacityException>(()=>DesktopIcons.Transaction.PlaceAtDpi(view,store,new Rectangle(0,0,1280,568),96),"actual smaller work area must be rechecked");Check(view.Calls==0&&store.Exists,"taskbar or work-area loss cannot trigger partial placement");
  Target(view);int count=DesktopIcons.Transaction.PlaceAtDpi(view,store,actualWork,96);Check(count==86&&view.Calls==1&&view.Data.Items.All(i=>actualWork.Contains(new Point(i.X,i.Y))),"actual primary DPI and grid place every icon even when spanning view DPI differs");
  Refuse<DesktopIcons.DpiNotReadyException>(()=>DesktopIcons.Transaction.Restore(view,store),"restore must wait for original DPI");Check(view.Calls==1&&store.Exists&&!store.Completed,"wrong restore DPI cannot consume backup or move icons");
  Original(view);DesktopIcons.Transaction.Restore(view,store);Check(Positions(view)==original&&store.Completed,"original positions restored after original DPI returns");

  view=new Workspace(86);store=new Store();DesktopIcons.Transaction.SaveForTarget(view,store,work,96);Target(view);view.ChangeDpiOnApply=true;
  Refuse<System.IO.IOException>(()=>DesktopIcons.Transaction.PlaceAtDpi(view,store,actualWork,96),"DPI changes during placement must fail");Check(view.Calls==1&&store.Exists,"do not attempt rollback placements at the wrong DPI; keep original backup");Original(view);DesktopIcons.Transaction.Restore(view,store);Check(store.Completed,"deferred original-layout recovery remains possible");

  view=new Workspace(86);store=new Store();DesktopIcons.Transaction.SaveForTarget(view,store,work,96);Target(view);for(int n=86;n<100;n++)view.Data.Items.Add(new DesktopIcons.Icon{Identity="new-"+n,Pidl="new-"+n});
  Refuse<DesktopIcons.CapacityException>(()=>DesktopIcons.Transaction.PlaceAtDpi(view,store,actualWork,96),"recheck item count after saving");Check(view.Calls==0&&store.Exists,"new overflow cannot cause partial moves");
  view=new Workspace(86){Arrange=true};store=new Store();Refuse<InvalidOperationException>(()=>DesktopIcons.Transaction.SaveForTarget(view,store,work,96),"auto arrange still refused");Check(!store.Exists&&view.Calls==0,"auto arrange refusal has no side effects");
  view=new Workspace(86){CurrentDpi=0};store=new Store();Refuse<ArgumentOutOfRangeException>(()=>DesktopIcons.Transaction.SaveForTarget(view,store,work,96),"unknown DPI must not be guessed");Check(!store.Exists&&view.Calls==0,"invalid source DPI creates no snapshot");
  view=new Workspace(86);store=new Store();DesktopIcons.Transaction.SaveForTarget(view,store,work,96);Target(view);int reads=0;view.BeforeCapture=()=>{if(++reads==2)view.CurrentDpi=120;};Refuse<DesktopIcons.DpiNotReadyException>(()=>DesktopIcons.Transaction.PlaceAtDpi(view,store,actualWork,96),"last-moment DPI race refused");Check(view.Calls==0&&store.Exists,"race before Apply cannot alter positions");
 }
 static void Stability(){
  long ms=0;var shared=new DesktopIcons.Geometry{Dpi=144,Spacing=new Point(115,147)};
  bool ready=DesktopIcons.TargetScale.WaitForStable(()=>{shared.Dpi=ms<300?144u:96u;shared.Spacing=ms<500?new Point(115,147):new Point(77,98);shared.Origin=ms<600?new Point(10,0):Point.Empty;return shared;},96,()=>ms,n=>ms+=n);
  Check(ready&&ms==850,"wait for target DPI, spacing and origin stability; mutable samples cannot hide changes");
  ms=0;ready=DesktopIcons.TargetScale.WaitForStable(()=>new DesktopIcons.Geometry{Dpi=144,Spacing=new Point(115,147)},96,()=>ms,n=>ms+=n);Check(!ready&&ms==2500,"wrong DPI times out predictably");
  ms=0;ready=DesktopIcons.TargetScale.WaitForStable(()=>new DesktopIcons.Geometry{Dpi=96,Spacing=new Point(0,0)},96,()=>ms,n=>ms+=n);Check(!ready&&ms==2500,"invalid grid cannot report ready");
  ms=0;ready=DesktopIcons.TargetScale.WaitForStable(()=>new DesktopIcons.Geometry{Dpi=96,Spacing=new Point(77,98)},96,()=>ms,n=>ms+=5000);Check(!ready,"overshooting deadline cannot report success");
 }
 static void PrimarySelection(){
  var state=new DisplaySnapshot{Count=2,ModeCount=2,Paths=new byte[144],Modes=new byte[128]};state.Paths[8]=1;state.Paths[72+8]=2;Array.Copy(BitConverter.GetBytes((uint)1),0,state.Paths,72+12,4);Array.Copy(BitConverter.GetBytes(-2560),0,state.Modes,28,4);
  int reads=0;uint dpi=WindowsDesktop.PrimaryDesktopDpi(state,p=>{reads++;return p[8]==2?(int?)100:150;});Check(dpi==96&&reads==1,"use primary source DPI, not a larger physical panel or spanning Shell window");
  Check(WindowsDesktop.PrimaryDesktopDpi(state,p=>null)==0,"unknown primary scale cannot default to 96");
  Array.Copy(BitConverter.GetBytes(1),0,state.Modes,64+28,4);Check(WindowsDesktop.PrimaryDesktopDpi(state,p=>100)==0,"missing origin primary cannot be guessed");
  Array.Copy(BitConverter.GetBytes(0),0,state.Modes,28,4);Array.Copy(BitConverter.GetBytes(0),0,state.Modes,64+28,4);Refuse<InvalidOperationException>(()=>WindowsDesktop.PrimaryDesktopDpi(state,p=>100),"overlapping independent primaries refused");
 }
 static void Matrix(){
  foreach(uint source in new uint[]{96,120,144,168,192,216,240,288})foreach(uint target in new uint[]{96,120}){
   var grid=new Point((int)Math.Ceiling(77*source/96.0),(int)Math.Ceiling(98*source/96.0));var predicted=DesktopIcons.TargetScale.EstimateSpacing(grid,source,target);
   Check((long)predicted.X*source>=(long)grid.X*target&&(long)predicted.Y*source>=(long)grid.Y*target,"rounding may not underestimate target spacing");
   if(source==target)Check(predicted==grid,"equal DPI retains exact grid");
  }
  foreach(var profile in Profile.All)Check(profile.DesktopScalePercent==125&&profile.DesktopDpi==120,"tablet scale source of truth");
  foreach(int h in new[]{544,608,720,848})Check(Profile.Get("mobile-1280x"+h).DesktopDpi==96,"all accepted phone profiles use 100%");
  foreach(int count in new[]{0,1,44,86,95,96,97,200})foreach(uint target in new uint[]{96,120}){
   var view=new Workspace(count);var work=new Rectangle(0,0,1280,606);var expected=DesktopIcons.Transaction.Estimate(view,work,target);var store=new Store();
   if(expected.Capacity<count){Refuse<DesktopIcons.CapacityException>(()=>DesktopIcons.Transaction.SaveForTarget(view,store,work,target),"estimated overflow refused");Check(!store.Exists&&view.Calls==0,"overflow is a no-op");}
   else{DesktopIcons.Transaction.SaveForTarget(view,store,work,target);view.CurrentDpi=target;view.Grid=expected.EstimatedSpacing;Check(DesktopIcons.Transaction.PlaceAtDpi(view,store,work,target)==count,"actual same-grid placement matches prediction");}
  }
 }
 static int Main(){try{Placement();Stability();PrimarySelection();Matrix();Console.WriteLine("PASS: "+checks+" target-DPI capacity, actual-grid, original snapshot/restore, race, bounded stability and rounding checks; pure fixtures only");return 0;}catch(Exception error){Console.Error.WriteLine(error);return 1;}}
}
