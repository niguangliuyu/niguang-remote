package cn.niguang.launcher;
/** A session plan. Pure selection; never rotates/resizes the real computer. */
final class MobileDisplay {
    interface Decoder {int formats(int width,int height);} // AVC=1, HEVC=2
    static final class Mode {final int width,height;Mode(int w,int h){width=w;height=h;}}
    final int width,height;final int scale=100,fps=30;final boolean adaptive;final String codec;
    private MobileDisplay(int width,int height){this(width,height,false,"forceh265");}
    private MobileDisplay(int width,int height,boolean adaptive,String codec){this.width=width;this.height=height;this.adaptive=adaptive;this.codec=codec;}
    static boolean valid(int w,int h){return w>=960&&w<=2560&&h>=608&&h<=1920&&w>=h&&w%2==0&&h%2==0&&(long)w*h<=4194304&&w<=h*3;}
    static MobileDisplay select(int screenWidth,int screenHeight,java.util.List<Mode> modes,Decoder decoder){
        int w=Math.max(screenWidth,screenHeight),h=Math.min(screenWidth,screenHeight);if(h<=0||w>16384)throw new IllegalArgumentException("无法读取手机屏幕尺寸");
        double ratio=(double)w/h,best=Double.MAX_VALUE;java.util.List<Mode> choices=new java.util.ArrayList<>();
        for(Mode m:modes)if(valid(m.width,m.height)&&(decoder.formats(m.width,m.height)&1)!=0)best=Math.min(best,Math.abs(Math.log(((double)m.width/m.height)/ratio)));
        for(Mode m:modes)if(valid(m.width,m.height)&&(decoder.formats(m.width,m.height)&1)!=0&&Math.abs(Math.log(((double)m.width/m.height)/ratio))<=best+.004)choices.add(m);
        if(choices.isEmpty())throw new IllegalArgumentException("当前设备不支持所选画面，请使用兼容模式。");
        long budget=Math.max(1280L*608,Math.min(4194304L,(long)w*h));Mode selected=null;double score=Double.MAX_VALUE;
        for(Mode m:choices){double value=Math.abs(Math.log((double)m.width*m.height/budget));if(value<score||(value==score&&selected!=null&&m.width<selected.width)){score=value;selected=m;}}
        return fixed(selected.width,selected.height,true,decoder);
    }
    static MobileDisplay fixed(int w,int h,boolean adaptive,Decoder decoder){if(!(adaptive?valid(w,h):w==1280&&h>=544&&h<=848&&h%16==0))throw new IllegalArgumentException("不支持的会话尺寸");int formats=decoder.formats(w,h);if((formats&1)==0)throw new IllegalArgumentException("本轮画面已固定，请先手动结束远控再重新适配。");return new MobileDisplay(w,h,adaptive,(formats&2)!=0?"forceh265":"neverh265");}
    static MobileDisplay compatibility(int screenWidth,int screenHeight,Decoder decoder){MobileDisplay old=landscape(screenWidth,screenHeight);return compatibilityFixed(old.width,old.height,decoder);}
    static MobileDisplay compatibilityFixed(int w,int h,Decoder decoder){if(w!=1280||h<544||h>848||h%16!=0)throw new IllegalArgumentException("不支持的会话尺寸");return new MobileDisplay(w,h,false,(decoder.formats(w,h)&2)!=0?"forceh265":"neverh265");}
    int bitrate(){return Math.max(2000,Math.min(12000,(int)Math.round((long)width*height*2000.0/(1280*608))));}
    double unusedArea(int viewportWidth,int viewportHeight){double a=(double)Math.max(viewportWidth,viewportHeight)/Math.min(viewportWidth,viewportHeight),b=(double)width/height;return 1-Math.min(a,b)/Math.max(a,b);}
    static MobileDisplay landscape(int screenWidth,int screenHeight){
        int wide=Math.max(screenWidth,screenHeight),shorter=Math.min(screenWidth,screenHeight);
        if(shorter<=0)throw new IllegalArgumentException("无法读取手机屏幕尺寸");
        double ratio=Math.max(1.5,Math.min(2.4,(double)wide/shorter));
        int width=1280,height=(int)Math.round(width/ratio/16.0)*16;
        // Leave at least 600 logical pixels plus the auto-hide edge for apps
        // that enforce a 600 px minimum height, even on especially wide phones.
        return new MobileDisplay(width,Math.max(608,Math.min(848,height)));
    }
    String resolution(){return width+"x"+height;}
}
