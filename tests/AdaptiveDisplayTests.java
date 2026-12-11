package cn.niguang.launcher;
import java.util.*;
public final class AdaptiveDisplayTests {
 static int checks;static void check(boolean v,String why){checks++;if(!v)throw new AssertionError(why);}static void reject(Runnable r,String why){try{r.run();}catch(IllegalArgumentException ok){checks++;return;}throw new AssertionError(why);}
 static List<MobileDisplay.Mode> modes(){List<MobileDisplay.Mode> list=new ArrayList<>();for(int h=608;h<=848;h+=16)list.add(new MobileDisplay.Mode(1280,h));list.add(new MobileDisplay.Mode(1652,1148));list.add(new MobileDisplay.Mode(1888,1312));list.add(new MobileDisplay.Mode(2360,1640));list.add(new MobileDisplay.Mode(2560,1600));return list;}
 public static void main(String[] args){MobileDisplay.Decoder modern=(w,h)->3;
  MobileDisplay phone=MobileDisplay.select(2760,1256,modes(),modern);check(phone.width==1280&&phone.height==608,"wide phone respects actual host catalog and minimum app height");
  MobileDisplay tablet=MobileDisplay.select(2560,1600,modes(),modern);check(tablet.width==2560&&tablet.height==1600&&tablet.adaptive,"16:10 tablet uses supported native ratio");
  MobileDisplay avc=MobileDisplay.select(2560,1600,modes(),(w,h)->w<=1280?1:0);check(avc.width==1280&&avc.height==800&&avc.codec.equals("neverh265"),"low capability chooses smaller hardware-supported frame");
  MobileDisplay ipad=MobileDisplay.select(2360,1640,modes(),modern);check(ipad.width==2360&&ipad.height==1640,"4:3-like tablet does not inherit wide phone profile");
  reject(()->MobileDisplay.select(2000,1200,modes(),(w,h)->0),"unknown codec cannot falsely claim adaptive support");reject(()->MobileDisplay.select(0,0,modes(),modern),"zero viewport rejected");reject(()->MobileDisplay.fixed(2560,1600,true,(w,h)->0),"frozen incompatible plan requires manual end");
  MobileDisplay compat=MobileDisplay.compatibility(2760,1256,(w,h)->0);check(!compat.adaptive&&compat.width==1280&&compat.height==608&&compat.codec.equals("neverh265"),"explicit compatibility path available when declarations are missing");
  for(int w:new int[]{1280,1920,2208,2400,2560,2760,3840})for(int h:new int[]{720,1080,1256,1440,1600,1840,2160})if(w>=h){List<MobileDisplay.Mode> list=modes();MobileDisplay a=MobileDisplay.select(w,h,list,modern);Collections.reverse(list);MobileDisplay b=MobileDisplay.select(h,w,list,modern);check(a.width==b.width&&a.height==b.height,"orientation and catalog order independent");check(MobileDisplay.valid(a.width,a.height)&&a.bitrate()>=2000&&a.bitrate()<=12000,"bounded dimensions and bitrate");}
  check(tablet.unusedArea(2560,1600)==0&&phone.unusedArea(2760,1256)>.02,"ratio limitation remains measurable rather than stretched");System.out.println("PASS: "+checks+" adaptive selection, decoder fallback, order/orientation, bounds and compatibility checks");
 }
}
