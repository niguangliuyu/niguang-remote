using System;using System.Collections.Generic;using System.Linq;
namespace Niguang {
 public sealed class DisplaySize {public int Width{get;set;}public int Height{get;set;}}
 public sealed class AdaptiveDisplayCapabilities {public int Version{get;set;}public int FramesPerSecond{get;set;}public DisplaySize[] Modes{get;set;}}
 public static class AdaptiveDisplayPolicy {
  public static bool Valid(int width,int height){return width>=960&&width<=2560&&height>=608&&height<=1920&&width>=height&&width%2==0&&height%2==0&&(long)width*height<=4194304&&width<=height*3;}
  public static DisplaySize[] Normalize(IEnumerable<DisplaySize> modes){return (modes??new DisplaySize[0]).Where(m=>m!=null&&Valid(m.Width,m.Height)).GroupBy(m=>m.Width+"x"+m.Height).Select(g=>g.First()).OrderBy(m=>m.Width).ThenBy(m=>m.Height).Take(128).ToArray();}
  public static bool Supports(AdaptiveDisplayCapabilities capabilities,int width,int height){return capabilities!=null&&capabilities.Version==1&&capabilities.Modes!=null&&Valid(width,height)&&capabilities.Modes.Any(m=>m.Width==width&&m.Height==height);}
 }
}
