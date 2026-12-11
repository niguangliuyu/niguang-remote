package cn.niguang.launcher;

import android.app.Activity;
import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.*;
import android.graphics.drawable.*;
import android.view.*;
import android.widget.*;

/** Shared native styling; no screenshot assets or framework dependency in controls. */
final class MobileUi {
    static final int INK=0xFF17202B,MUTED=0xFF687587,BLUE=0xFF0D57FF,BASE=0xFFF5F7FA,LINE=0xFFE1E6ED,RED=0xFFB94B51;
    static int dp(Context c,int value){LocalText.init(c);return Math.round(value*c.getResources().getDisplayMetrics().density);}
    static GradientDrawable surface(Context c,int fill,int radius,boolean border){GradientDrawable d=new GradientDrawable();d.setColor(fill);d.setCornerRadius(dp(c,radius));if(border)d.setStroke(Math.max(1,Math.round(c.getResources().getDisplayMetrics().density*.65f)),LINE);return d;}
    static TextView text(Context c,String value,int size,int color,boolean bold){TextView t=new TextView(c);t.setText(value);t.setTextSize(size);t.setTextColor(color);t.setIncludeFontPadding(false);t.setFontFeatureSettings("kern");t.setLineSpacing(dp(c,2),1);if(bold)t.setTypeface(Typeface.create("sans-serif-medium",Typeface.NORMAL));return t;}
    static ImageView glyph(Context c,String name,int color){ImageView image=new ImageView(c);image.setImageDrawable(new Glyph(c,name,color));image.setScaleType(ImageView.ScaleType.FIT_CENTER);return image;}
    static void slider(SeekBar b){Context c=b.getContext();GradientDrawable track=surface(c,0xFFD3DCE9,3,false),fill=surface(c,BLUE,3,false);ClipDrawable clip=new ClipDrawable(fill,Gravity.LEFT,ClipDrawable.HORIZONTAL);LayerDrawable layers=new LayerDrawable(new Drawable[]{track,clip});layers.setId(0,android.R.id.background);layers.setId(1,android.R.id.progress);b.setProgressDrawable(layers);b.setProgressTintList(null);b.setProgressBackgroundTintList(null);b.setSplitTrack(false);b.setMinHeight(dp(c,6));b.setMaxHeight(dp(c,6));GradientDrawable thumb=surface(c,Color.WHITE,12,false);thumb.setStroke(Math.max(1,dp(c,1)),BLUE);thumb.setSize(dp(c,22),dp(c,22));b.setThumb(thumb);b.setThumbTintList(null);b.setThumbOffset(dp(c,11));b.setPadding(dp(c,12),0,dp(c,12),0);}
    static void value(TextView view,String value){if(!android.text.TextUtils.equals(view.getText(),value))view.setText(value);}
    static void enabled(View view,boolean enabled){if(view.isEnabled()!=enabled)view.setEnabled(enabled);}
    static Button button(Context c,String label,boolean primary){Button b=new IconButton(c);b.setStateListAnimator(null);b.setElevation(0);b.setText(label);b.setTextSize(15);b.setAllCaps(false);b.setTypeface(Typeface.create("sans-serif-medium",Typeface.NORMAL));b.setMinWidth(0);b.setMinHeight(dp(c,48));b.setPadding(dp(c,16),0,dp(c,16),0);style(b,primary?BLUE:Color.WHITE,primary?Color.WHITE:INK,false);return b;}
    static final class IconButton extends Button {
        IconButton(Context c){super(c);}
        @Override protected void onLayout(boolean changed,int l,int t,int r,int b){super.onLayout(changed,l,t,r,b);Drawable icon=getCompoundDrawablesRelative()[0];if(icon!=null){int gap=length()>0?getCompoundDrawablePadding():0;int width=(int)Math.ceil(getPaint().measureText(getText().toString()))+icon.getIntrinsicWidth()+gap;int side=Math.max(dp(getContext(),8),(getWidth()-width)/2);if(getPaddingLeft()!=side||getPaddingRight()!=side)setPadding(side,0,side,0);}}
    }
    static void navigation(Button b,boolean selected){style(b,selected?0xFFEAF1FF:Color.WHITE,selected?BLUE:MUTED,selected);b.setBackground(new RippleDrawable(ColorStateList.valueOf(0x202968EE),surface(b.getContext(),selected?0xFFEAF1FF:Color.WHITE,12,false),null));}
    static void style(Button b,int fill,int foreground,boolean selected){style(b,fill,foreground,selected,12);}
    static void style(Button b,int fill,int foreground,boolean selected,int radius){Context c=b.getContext();b.setTextColor(new ColorStateList(new int[][]{new int[]{-android.R.attr.state_enabled},new int[]{}},new int[]{0xFF9AA4B2,foreground}));StateListDrawable states=new StateListDrawable();states.addState(new int[]{-android.R.attr.state_enabled},surface(c,0xFFE9EDF2,radius,false));states.addState(new int[]{},surface(c,fill,radius,fill==Color.WHITE));b.setBackground(new RippleDrawable(ColorStateList.valueOf(0x202968EE),states,null));b.setSelected(selected);}
    static void icon(Button b,String name,int color){b.setCompoundDrawablesRelativeWithIntrinsicBounds(new Glyph(b.getContext(),name,color),null,null,null);b.setCompoundDrawablePadding(b.length()>0?dp(b.getContext(),10):0);}
    static void chrome(Activity a){LocalText.init(a);a.getWindow().setStatusBarColor(BASE);a.getWindow().setNavigationBarColor(BASE);a.getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR|View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR);}
    static final class Glyph extends Drawable {
        final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);final String kind;final int size;
        Glyph(Context c,String kind,int color){this.kind=kind;size=dp(c,20);p.setColor(color);p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(1.65f);p.setStrokeCap(Paint.Cap.ROUND);p.setStrokeJoin(Paint.Join.ROUND);}
        void line(Canvas c,float x,float y,float xx,float yy){c.drawLine(x,y,xx,yy,p);}
        public void draw(Canvas canvas){canvas.save();Rect b=getBounds();canvas.translate(b.left,b.top);canvas.scale(b.width()/24f,b.height()/24f);
            if(kind.equals("language")){canvas.drawCircle(12,12,9,p);canvas.drawOval(8,3,16,21,p);line(canvas,3,12,21,12);line(canvas,5,7,19,7);line(canvas,5,17,19,17);}
            else if(kind.equals("settings")){canvas.drawCircle(12,12,6,p);canvas.drawCircle(12,12,2.2f,p);for(int i=0;i<8;i++){canvas.save();canvas.rotate(i*45,12,12);line(canvas,12,3,12,6);canvas.restore();}}
            else if(kind.equals("edit")){line(canvas,5,17,16,6);line(canvas,16,6,20,10);line(canvas,20,10,9,21);line(canvas,9,21,4,22);line(canvas,4,22,5,17);line(canvas,14,8,18,12);}
            else if(kind.equals("home")){Path path=new Path();path.moveTo(3,10);path.lineTo(12,2);path.lineTo(21,10);path.lineTo(21,21);path.lineTo(14,21);path.lineTo(14,14);path.lineTo(10,14);path.lineTo(10,21);path.lineTo(3,21);path.close();canvas.drawPath(path,p);}
            else if(kind.equals("close")){line(canvas,5,5,19,19);line(canvas,19,5,5,19);}
            else if(kind.equals("bar")){canvas.drawRoundRect(3,5,21,19,2,2,p);Paint fill=new Paint(p);fill.setStyle(Paint.Style.FILL);for(int i=0;i<3;i++)canvas.drawRect(6+i*4.5f,14,8+i*4.5f,16,fill);}
            else if(kind.equals("chart")){line(canvas,3,17,9,9);line(canvas,9,9,15,13);line(canvas,15,13,22,4);Paint fill=new Paint(p);fill.setStyle(Paint.Style.FILL);canvas.drawCircle(3,17,1.8f,fill);canvas.drawCircle(9,9,1.8f,fill);canvas.drawCircle(15,13,1.8f,fill);canvas.drawCircle(22,4,1.8f,fill);}
            else if(kind.equals("leave")){line(canvas,10,3,3,3);line(canvas,3,3,3,21);line(canvas,3,21,10,21);line(canvas,8,12,22,12);line(canvas,17,7,22,12);line(canvas,22,12,17,17);}
            else if(kind.equals("hand")){Path hand=new Path();hand.moveTo(8,13);hand.lineTo(8,4);hand.cubicTo(8,1,12,1,12,4);hand.lineTo(12,11);hand.cubicTo(14,9,16,10,16,12);hand.cubicTo(19,10,21,13,20,16);hand.lineTo(18,22);hand.lineTo(10,22);hand.lineTo(4,15);hand.cubicTo(2,12,5,11,8,15);canvas.drawPath(hand,p);}
            else if(kind.equals("cursor")){Path path=new Path();path.moveTo(5,2);path.lineTo(20,12);path.lineTo(13,13);path.lineTo(17,21);path.lineTo(13,23);path.lineTo(9,15);path.lineTo(4,20);path.close();canvas.drawPath(path,p);}
            else if(kind.equals("more")){Paint fill=new Paint(p);fill.setStyle(Paint.Style.FILL);for(int i=0;i<3;i++)canvas.drawCircle(12,5+7*i,1.4f,fill);}
            else if(kind.equals("down")||kind.equals("up")){line(canvas,6,kind.equals("down")?9:15,12,kind.equals("down")?15:9);line(canvas,12,kind.equals("down")?15:9,18,kind.equals("down")?9:15);}
            else if(kind.equals("phone")){canvas.drawRoundRect(6,2,18,22,2,2,p);line(canvas,11,19,13,19);}
            else if(kind.equals("keyboard")){canvas.drawRoundRect(2,5,22,19,2,2,p);for(int row=0;row<2;row++)for(int col=0;col<5;col++)line(canvas,5+col*3.4f,9+row*4,5.4f+col*3.4f,9+row*4);line(canvas,8,16,16,16);}
            else if(kind.equals("windows")){canvas.drawRoundRect(2,3,18,16,2,2,p);canvas.drawRoundRect(7,8,22,21,2,2,p);line(canvas,7,12,22,12);}
            else if(kind.equals("taskbar")||kind.equals("desktop")){canvas.drawRoundRect(3,4,21,18,2,2,p);line(canvas,3,14,21,14);if(kind.equals("desktop")){line(canvas,12,18,12,21);line(canvas,8,21,16,21);}else{line(canvas,6,16,9,16);line(canvas,12,16,14,16);}}
            else if(kind.equals("stats")){line(canvas,3,3,3,21);line(canvas,3,21,22,21);line(canvas,7,17,7,12);line(canvas,12,17,12,6);line(canvas,17,17,17,9);}
            else if(kind.equals("exit")||kind.equals("power")){canvas.drawArc(4,4,20,21,-55,290,false,p);line(canvas,12,2,12,12);}
            else if(kind.equals("alert")){canvas.drawCircle(12,12,9,p);line(canvas,12,7,12,13);line(canvas,12,17,12,17.2f);}
            else if(kind.equals("left")||kind.equals("right")){boolean left=kind.equals("left");line(canvas,left?14:10,7,left?9:15,12);line(canvas,left?9:15,12,left?14:10,17);}
            else if(kind.equals("refresh")){canvas.drawArc(4,4,20,20,30,300,false,p);line(canvas,19,3,20,8);line(canvas,20,8,15,7);}
            else if(kind.equals("pair")){canvas.drawRoundRect(3,8,14,16,4,4,p);canvas.drawRoundRect(10,8,21,16,4,4,p);}
            else if(kind.equals("audio")||kind.equals("muted")){line(canvas,3,9,7,9);line(canvas,7,9,12,5);line(canvas,12,5,12,19);line(canvas,12,19,7,15);line(canvas,7,15,3,15);line(canvas,3,15,3,9);if(kind.equals("muted")){line(canvas,17,9,22,15);line(canvas,22,9,17,15);}else canvas.drawArc(12,6,22,18,-65,130,false,p);}
            else if(kind.equals("lock")){canvas.drawRoundRect(5,10,19,22,2,2,p);canvas.drawArc(8,2,16,15,180,180,false,p);line(canvas,12,14,12,18);}
            else {canvas.drawRoundRect(6,2,18,22,6,6,p);line(canvas,12,3,12,11);line(canvas,6,11,18,11);if(kind.equals("touch"))canvas.drawCircle(12,7,2,p);if(kind.equals("rightclick")){Paint fill=new Paint(p);fill.setStyle(Paint.Style.FILL);canvas.drawCircle(15,7,2,fill);}}
            canvas.restore();}
        public int getIntrinsicWidth(){return size;}public int getIntrinsicHeight(){return size;}
        public void setAlpha(int alpha){p.setAlpha(alpha);invalidateSelf();}public void setColorFilter(ColorFilter f){p.setColorFilter(f);}public int getOpacity(){return PixelFormat.TRANSLUCENT;}
    }
}
