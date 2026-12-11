package cn.niguang.launcher;
/** Viewport-bounded drawer with a scrolling body in dp. Short screens use three columns. */
final class EdgeToolsGeometry {
    final int panelWidth,panelHeight,handleWidth=44,dockWidth,rowHeight,columns,padding,headerHeight,modeHeight,footerHeight,gap;
    final boolean compact,tiny;
    EdgeToolsGeometry(int height,float fontScale){this(844,height,fontScale);}
    EdgeToolsGeometry(int width,int height,float fontScale){
        tiny=height<300;compact=height<360||fontScale>1.3f;columns=compact?3:2;
        padding=tiny?8:10;gap=tiny?5:8;headerHeight=tiny?62:72;modeHeight=tiny?30:34;footerHeight=tiny?42:50;rowHeight=44;
        panelWidth=Math.max(1,Math.min(Math.max(1,width-32),fontScale>1.3f?360:320));
        panelHeight=Math.max(1,height-16);dockWidth=panelWidth+8;
    }
}
