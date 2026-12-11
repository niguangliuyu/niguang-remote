package cn.niguang.launcher;
/** Pure, version-tolerant preferences and bounded single-axis layout. */
final class QuickToolsOptions {
    static final int KEYBOARD=0,RIGHT=1,TASKBAR=2,DESKTOP=3,STATS=4,EXIT=5,ALL=63,DEFAULT=11;
    final int mask;final boolean horizontal;
    QuickToolsOptions(int mask,boolean horizontal){this.mask=(mask&ALL)==0?DEFAULT:mask&ALL;this.horizontal=horizontal;}
    boolean has(int action){return (mask&(1<<action))!=0;}int count(){return Integer.bitCount(mask);}
    QuickToolsOptions toggle(int action){if(action<0||action>5)return this;int next=mask^(1<<action);return next==0?this:new QuickToolsOptions(next,horizontal);}
    static String glyph(int action){return new String[]{"keyboard","rightclick","bar","desktop","stats","leave"}[action];}
    static String label(int action){return new String[]{"键盘","鼠标右键","任务栏","返回桌面","实时统计","退出串流"}[action];}
    static final class Size {final int width,height,cell;Size(QuickToolsOptions options,int w,int h){int primary=Math.max(1,(options.horizontal?w:h)-16),cross=Math.max(1,(options.horizontal?h:w)-16);cell=Math.max(1,Math.min(48,Math.min(cross-8,(primary-24)/options.count())));int length=cell*options.count()+24,thickness=cell+8;width=options.horizontal?length:thickness;height=options.horizontal?thickness:length;}}
}
