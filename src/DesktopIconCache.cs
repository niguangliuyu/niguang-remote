using System;using System.Collections.Generic;using System.Drawing;using System.Linq;using System.Runtime.InteropServices;using System.Threading;
namespace Niguang {
    // One bounded cache shared by both views. UI owns bitmap clones, so eviction
    // can never dispose an image currently being painted. Native Shell handlers
    // run on a background STA and cannot hold capture readiness hostage.
    internal sealed class DesktopIconCache : IDisposable {
        [DllImport("ole32.dll")]static extern int OleInitialize(IntPtr value);
        [DllImport("ole32.dll")]static extern void OleUninitialize();
        readonly Func<DesktopIcons.CatalogItem,Bitmap> load;readonly object gate=new object();
        readonly Dictionary<string,Bitmap> images=new Dictionary<string,Bitmap>(StringComparer.OrdinalIgnoreCase);
        readonly Queue<string> order=new Queue<string>();readonly Queue<DesktopIcons.CatalogItem> queue=new Queue<DesktopIcons.CatalogItem>();
        readonly AutoResetEvent wake=new AutoResetEvent(false);Thread worker;bool disposed;string inFlight;int generation,inFlightVersion,loads;
        public event Action<string> Ready;public int Loads{get{return Interlocked.CompareExchange(ref loads,0,0);}}public int Stored{get{lock(gate)return images.Count;}}
        public DesktopIconCache(Func<DesktopIcons.CatalogItem,Bitmap> load){this.load=load;}
        public Bitmap Clone(string key){lock(gate){Bitmap value;return !disposed&&images.TryGetValue(key,out value)&&value!=null?(Bitmap)value.Clone():null;}}
        public void Request(IEnumerable<DesktopIcons.CatalogItem> entries){lock(gate){if(disposed)return;queue.Clear();var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);foreach(var entry in entries.Take(192))if(!images.ContainsKey(entry.Identity)&&!(inFlightVersion==generation&&String.Equals(inFlight,entry.Identity,StringComparison.OrdinalIgnoreCase))&&seen.Add(entry.Identity))queue.Enqueue(entry);if(queue.Count==0)return;if(worker==null){worker=new Thread(Work){IsBackground=true,Name="niguang-desktop-icons"};worker.SetApartmentState(ApartmentState.STA);worker.Start();}wake.Set();}}
        public void Clear(){lock(gate){generation++;foreach(var value in images.Values)if(value!=null)value.Dispose();images.Clear();order.Clear();queue.Clear();}}
        void Work(){bool initialized=OleInitialize(IntPtr.Zero)>=0;try{while(true){DesktopIcons.CatalogItem entry;int version;lock(gate){if(disposed)return;entry=queue.Count==0?null:queue.Dequeue();version=generation;inFlightVersion=version;inFlight=entry==null?null:entry.Identity;}if(entry==null){wake.WaitOne();continue;}Bitmap bitmap=null;try{Interlocked.Increment(ref loads);bitmap=load(entry);}catch{}
                    Action<string> handler=null;lock(gate){inFlight=null;if(!disposed&&generation==version){if(images.ContainsKey(entry.Identity)){if(bitmap!=null)bitmap.Dispose();}else{images.Add(entry.Identity,bitmap);order.Enqueue(entry.Identity);while(order.Count>144){string old=order.Dequeue();Bitmap value;if(images.TryGetValue(old,out value)){if(value!=null)value.Dispose();images.Remove(old);}}}handler=Ready;}else if(bitmap!=null)bitmap.Dispose();}if(handler!=null)try{handler(entry.Identity);}catch{}
                }}finally{if(initialized)OleUninitialize();wake.Dispose();}}
        public void Dispose(){Thread running;lock(gate){if(disposed)return;disposed=true;generation++;queue.Clear();foreach(var value in images.Values)if(value!=null)value.Dispose();images.Clear();order.Clear();running=worker;if(running!=null)wake.Set();}if(running==null)wake.Dispose();else if(running!=Thread.CurrentThread)running.Join(100);}
    }
}
