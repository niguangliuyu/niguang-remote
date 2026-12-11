package cn.niguang.launcher;
import android.content.Context;
import android.graphics.*;
import android.text.TextUtils;
import android.widget.Button;
/** A native button with deterministic icon/text alignment shared by drawer and capsule. */
final class StreamToolTile extends Button {
    private String subtitle="";private int radius=12;private String glyph;private final int color;private MobileUi.Glyph icon;private boolean vertical,centered,capsule;private Boolean selectedStyle,solidStyle;private int blankIconSize=26;
    StreamToolTile(Context c,String label,String glyph,int color){super(c);this.glyph=glyph;this.color=color;setText(label);setAllCaps(false);setTextSize(14);setTypeface(Typeface.create("sans-serif",Typeface.BOLD));setMinWidth(0);setMinHeight(0);setPadding(0,0,0,0);setStateListAnimator(null);setElevation(0);setContentDescription(label);selected(false);}
    private int d(int n){return MobileUi.dp(getContext(),n);}
    void subtitle(String text){subtitle=text;invalidate();}void corners(int value){radius=value;selectedStyle=null;solidStyle=null;selected(false);}
    void vertical(boolean value){vertical=value;invalidate();}void centered(){centered=true;}void iconSize(int value){blankIconSize=value;invalidate();}
    void capsule(){capsule=true;selectedStyle=null;selected(false);}
    void selected(boolean value){if(selectedStyle!=null&&selectedStyle==value)return;selectedStyle=value;if(capsule)setBackground(MobileUi.surface(getContext(),value?0xFFE6EFFF:Color.TRANSPARENT,20,false));else MobileUi.style(this,value?0xFFE8F0FF:Color.WHITE,value?MobileUi.BLUE:color,value,radius);icon=new MobileUi.Glyph(getContext(),glyph,value?MobileUi.BLUE:color);invalidate();}
    void solid(boolean value){if(solidStyle!=null&&solidStyle==value)return;solidStyle=value;selectedStyle=null;MobileUi.style(this,value?MobileUi.BLUE:0xFFEDF2FA,value?Color.WHITE:MobileUi.INK,value,radius);icon=new MobileUi.Glyph(getContext(),glyph,value?Color.WHITE:MobileUi.INK);invalidate();}
    void desktopIcon(boolean restore){String next=restore?"windows":"desktop";if(!next.equals(glyph)){glyph=next;selectedStyle=null;selected(false);}}
    @Override protected void onDraw(Canvas canvas){Paint p=getPaint();p.setColor(getCurrentTextColor());String text=getText().toString();int size=d(text.isEmpty()?blankIconSize:22);if(!text.isEmpty())text=TextUtils.ellipsize(text,getPaint(),Math.max(1,getWidth()-d(vertical?10:22)- (vertical?0:size)),TextUtils.TruncateAt.END).toString();float ix,iy,tx=0,ty=0;Paint.FontMetrics fm=p.getFontMetrics();
        if(text.isEmpty()){ix=(getWidth()-size)/2f;iy=(getHeight()-size)/2f;}
        else if(vertical){size=d(getResources().getConfiguration().fontScale>1.5f?14:19);ix=(getWidth()-size)/2f;iy=d(getResources().getConfiguration().fontScale>1.5f?4:6);tx=(getWidth()-p.measureText(text))/2f;ty=getHeight()-d(5)-fm.descent;}
        else{float width=size+d(10)+p.measureText(text);ix=centered?(getWidth()-width)/2f:d(12);iy=(getHeight()-size)/2f;tx=ix+size+d(10);ty=(getHeight()-fm.ascent-fm.descent)/2f-(subtitle.isEmpty()?0:d(5));}
        icon.setBounds(Math.round(ix),Math.round(iy),Math.round(ix)+size,Math.round(iy)+size);icon.draw(canvas);
        if(!text.isEmpty()){CharSequence shown=TextUtils.ellipsize(text,getPaint(),Math.max(1,getWidth()-tx-d(5)),TextUtils.TruncateAt.END);canvas.drawText(shown.toString(),tx,ty,p);if(!subtitle.isEmpty()&&!vertical){Paint sub=new Paint(p);sub.setTextSize(d(9)*getResources().getConfiguration().fontScale);sub.setColor(MobileUi.MUTED);String hint=TextUtils.ellipsize(subtitle,new android.text.TextPaint(sub),Math.max(1,getWidth()-tx-d(5)),TextUtils.TruncateAt.END).toString();canvas.drawText(hint,tx,ty+d(12),sub);}}
    }
}
