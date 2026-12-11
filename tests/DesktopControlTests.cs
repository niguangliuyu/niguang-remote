using System;using System.Collections.Generic;using System.Linq;using Niguang;
class DesktopControlTests {
 static int checks;static void Check(bool value,string why){checks++;if(!value)throw new Exception(why);}
 sealed class Windows:IDesktopWindows {
  public List<DesktopAppWindow> all=new List<DesktopAppWindow>();public List<string> minimized=new List<string>(),restored=new List<string>(),ordered=new List<string>();public bool ignore;
  public IList<DesktopAppWindow> Read(){return all.Select(w=>new DesktopAppWindow{Key=w.Key,Handle=w.Handle,Minimized=w.Minimized,Maximized=w.Maximized,Placement=w.Placement}).ToList();}
  public void Minimize(DesktopAppWindow w){minimized.Add(w.Key);if(!ignore)all.Single(x=>x.Key==w.Key).Minimized=true;}
  public void Restore(DesktopAppWindow w,DesktopAppWindow original){restored.Add(w.Key);var current=all.Single(x=>x.Key==w.Key);current.Minimized=false;if(original!=null){current.Placement=original.Placement;current.Maximized=original.Maximized;}}
  public void Order(IList<DesktopAppWindow> windows){ordered=windows.Select(w=>w.Key).ToList();}
 }
 static DesktopAppWindow W(string key,bool mini=false,bool max=false){return new DesktopAppWindow{Key=key,Minimized=mini,Maximized=max,Placement="placement-"+key};}
 static int Main(){try{
  var fake=new Windows();var c=new DesktopWindowController(fake);Check(c.State().Mode=="none"&&!c.State().Available,"empty desktop disabled");c.Apply("desktop");c.Apply("windows");Check(fake.minimized.Count+fake.restored.Count==0,"empty taps never mutate");
  fake.all.AddRange(new[]{W("top",false,true),W("back"),W("already-mini",true)});Check(c.State().Mode=="desktop"&&c.State().Visible==2,"actual visible windows choose desktop");c.Apply("desktop");Check(fake.minimized.SequenceEqual(new[]{"top","back"}),"hide all visible only");Check(c.State().Mode=="windows"&&c.State().Minimized==3,"state reports actual completed minimization");c.Apply("desktop");Check(fake.minimized.Count==2,"stale hide cannot invert");
  c.Apply("windows");Check(fake.restored.SequenceEqual(new[]{"back","top"}),"restore original group bottom first");Check(fake.ordered.SequenceEqual(new[]{"top","back"}),"original stacking retained");Check(fake.all[0].Maximized&&fake.all[0].Placement.ToString()=="placement-top","maximized and placement retained");Check(fake.all[2].Minimized,"previously minimized app stays minimized");Check(c.State().Mode=="desktop","state returns after native observation");c.Apply("windows");Check(fake.restored.Count==2,"stale restore does not move a visible stack");
  foreach(var w in fake.all)w.Minimized=true;Check(c.State().Mode=="windows","manual show desktop detected");c.Apply("windows");Check(fake.all.All(w=>!w.Minimized),"manual minimization supports restore without our snapshot");
  c.Apply("desktop");fake.all.RemoveAll(w=>w.Key=="top");fake.all.Add(W("new-window"));Check(c.State().Mode=="desktop","manual opening overrides restore state");int count=fake.restored.Count;c.Apply("windows");Check(fake.restored.Count==count,"new visible app prevents stale restore");c.Apply("desktop");c.Apply("windows");Check(!fake.restored.Skip(count).Contains("top"),"closed windows cannot be resurrected");Check(fake.ordered[0]=="new-window","new stack takes priority when hidden again");
  fake.all.Clear();fake.all.Add(W("unresponsive"));fake.ignore=true;c.Apply("desktop");Check(c.State().Mode=="desktop","unsuccessful operation never optimistically changes state");fake.all.Clear();Check(!c.State().Available,"closed last window immediately disables");
  Console.WriteLine("PASS: "+checks+" window-state, reversible stack, maximized, manual changes, stale tap and empty-state checks; fake windows only");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
}
