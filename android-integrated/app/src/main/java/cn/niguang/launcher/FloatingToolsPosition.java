package cn.niguang.launcher;
/** Normalized safe-area placement, independent of device pixels and Android views. */
final class FloatingToolsPosition {
    static float fraction(float v){return Float.isNaN(v)||Float.isInfinite(v)?0:Math.max(0,Math.min(1,v));}
    static float coordinate(float fraction,float start,float end){return start+fraction(fraction)*Math.max(0,end-start);}
    static float normalized(float position,float start,float end){return end<=start?0:fraction((position-start)/(end-start));}
    static float clamp(float position,float start,float end){return Math.max(start,Math.min(Math.max(start,end),position));}
}
