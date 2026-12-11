package cn.niguang.launcher;
import java.util.*;
public final class MobileTouchTests {
    static class Sink implements TouchGestureEngine.Output {List<String> events=new ArrayList<>();public void position(float x,float y){events.add("pos:"+(int)x+":"+(int)y);}public void left(boolean down){events.add(down?"down":"up");}public void rightClick(){events.add("right");}public void scroll(float dx,float dy){events.add("scroll");}}
    static void check(boolean v,String message){if(!v)throw new AssertionError(message);}
    public static void main(String[] args){
        MobileDisplay a=MobileDisplay.landscape(1256,2760),b=MobileDisplay.landscape(2760,1256);check(a.width==1280&&a.height==608&&a.height==b.height&&a.scale==100,"Landscape profile retains room for 600 px minimum app height");
        check(MobileDisplay.landscape(2400,1080).height==608,"Other wide phone retains minimum usable height");
        check(MobileDisplay.landscape(2400,1600).height==848,"Less-wide screens keep their taller profile");
        for(int height:new int[]{280,320,360,480})for(float font:new float[]{1f,1.3f,2f})for(int width:new int[]{640,844}){EdgeToolsGeometry layout=new EdgeToolsGeometry(width,height,font);check(layout.panelHeight<=height-16,"All tools fit without scrolling or clipping at supported sizes");check(layout.rowHeight>=44&&layout.handleWidth>=44,"Tools and handle retain touch targets");check(layout.panelWidth+60<=width-16,"Panel and edge handle fit within viewport");check(layout.columns==2||layout.columns==3,"All six tools remain in a complete grid");}
        for(int mask=1;mask<=63;mask++)for(boolean horizontal:new boolean[]{false,true})for(int height:new int[]{160,240,280,360,800})for(int width:new int[]{320,640,844,1200}){QuickToolsOptions o=new QuickToolsOptions(mask,horizontal);QuickToolsOptions.Size size=new QuickToolsOptions.Size(o,width,height);check(size.width<=width-16&&size.height<=height-16&&size.cell>0,"Every selected subset fits either orientation");check(o.count()==Integer.bitCount(mask),"Selection retained");for(int action=0;action<6;action++){QuickToolsOptions changed=o.toggle(action);check(changed.mask!=0,"Last action is preserved");}}
        check(new QuickToolsOptions(0,false).mask==QuickToolsOptions.DEFAULT,"Legacy settings migrate to keyboard, right click and desktop");
        Sink s=new Sink();TouchGestureEngine g=new TouchGestureEngine(s,8);
        g.down(100,100,0);g.move(100,150,100);g.up(100,180,200);check(s.events.contains("scroll")&&!s.events.contains("down"),"Scroll must never emit a left click");
        s.events.clear();g.down(100,100,1000);g.hold(1450);g.move(160,100,1500);g.up(170,100,1600);check(s.events.equals(Arrays.asList("pos:100:100","down","pos:160:100","pos:170:100","up")),"Hold before drag, keep anchor, release once");
        s.events.clear();g.down(100,100,2000);g.up(100,100,2050);g.down(102,102,2100);g.up(102,102,2150);check(Collections.frequency(s.events,"down")==2&&Collections.frequency(s.events,"up")==2,"Double tap produces two complete clicks");check(s.events.get(3).equals("pos:100:100"),"Double tap target stays anchored");
        s.events.clear();g.armRight();g.down(150,90,3000);g.up(150,90,3050);check(s.events.equals(Arrays.asList("pos:150:90","right"))&&!g.rightArmed(),"Explicit right-click target without stray left click");
        s.events.clear();g.down(80,80,4000);g.hold(4450);g.cancel();check(Collections.frequency(s.events,"up")==1,"Mode switch/cancel releases held button");
        s.events.clear();g.down(80,80,5000);g.hold(5450);g.multiTouch();g.up(80,80,5500);check(Collections.frequency(s.events,"up")==1&&Collections.frequency(s.events,"down")==1,"Multi-touch cancels drag without extra click");
        System.out.println("PASS: phone landscape dimensions, single-finger scrolling, long-press drag, double-tap, right-target click, cancellation and multi-touch release");
    }
}
