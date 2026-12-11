package cn.niguang.launcher;
/** Platform-independent touch state machine; no click is sent before scroll/drag is known. */
final class TouchGestureEngine {
    interface Output {void position(float x,float y);void left(boolean down);void rightClick();void scroll(float dx,float dy);}
    private final Output out;private final float slop;private boolean active,dragging,scrolling,blocked,rightArmed;private float downX,downY,lastX,lastY;private long downTime,lastTapTime=-1000;private float lastTapX,lastTapY;
    TouchGestureEngine(Output out,float slop){this.out=out;this.slop=slop;}
    void armRight(){cancel();rightArmed=!rightArmed;}
    boolean rightArmed(){return rightArmed;}
    void down(float x,float y,long time){cancel();active=true;downX=lastX=x;downY=lastY=y;downTime=time;}
    void hold(long time){if(active&&!blocked&&!scrolling&&!dragging&&!rightArmed && time-downTime>=450){out.position(downX,downY);out.left(true);dragging=true;}}
    void move(float x,float y,long time){if(!active||blocked)return;
        float distance=(float)Math.hypot(x-downX,y-downY);
        if(!dragging&&!scrolling&&distance>slop){scrolling=true;lastTapTime=-1000;}
        if(dragging)out.position(x,y);
        else if(scrolling){out.position(downX,downY);out.scroll(x-lastX,y-lastY);}
        lastX=x;lastY=y;
    }
    void up(float x,float y,long time){if(!active)return;
        if(dragging){out.position(x,y);out.left(false);}
        else if(!blocked&&!scrolling){
            boolean doubleTap=time-lastTapTime<=350 && Math.hypot(x-lastTapX,y-lastTapY)<=slop*3;
            out.position(doubleTap?lastTapX:x,doubleTap?lastTapY:y);
            if(rightArmed){out.rightClick();rightArmed=false;lastTapTime=-1000;}
            else{out.left(true);out.left(false);if(doubleTap)lastTapTime=-1000;else{lastTapTime=time;lastTapX=x;lastTapY=y;}}
        }
        active=dragging=scrolling=blocked=false;
    }
    void multiTouch(){if(dragging)out.left(false);dragging=false;blocked=true;lastTapTime=-1000;}
    void cancel(){if(dragging)out.left(false);active=dragging=scrolling=blocked=false;}
    void reset(){cancel();rightArmed=false;lastTapTime=-1000;}
}
