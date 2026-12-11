package cn.niguang.launcher;
import android.content.Context;
import android.graphics.Canvas;
import android.graphics.Color;
import android.graphics.Paint;
import android.widget.CompoundButton;

/** One consistent blue switch, with a native checkable state and 48dp hit area. */
final class SessionToggle extends CompoundButton {
    private final Paint paint=new Paint(Paint.ANTI_ALIAS_FLAG);
    SessionToggle(Context context){super(context);setButtonDrawable(null);setText("");setClickable(true);setFocusable(true);setMinimumHeight(MobileUi.dp(context,48));setPadding(0,0,0,0);}
    @Override public void setChecked(boolean checked){boolean changed=isChecked()!=checked;super.setChecked(checked);if(changed)invalidate();}
    @Override protected void drawableStateChanged(){super.drawableStateChanged();invalidate();}
    @Override public CharSequence getAccessibilityClassName(){return "android.widget.Switch";}
    @Override protected void onDraw(Canvas canvas){float density=getResources().getDisplayMetrics().density;float width=44*density,height=24*density,x=(getWidth()-width)/2f,y=(getHeight()-height)/2f;paint.setColor(isEnabled()?(isChecked()?MobileUi.BLUE:0xFFC6CED9):0xFFE0E5ED);canvas.drawRoundRect(x,y,x+width,y+height,height/2,height/2,paint);paint.setColor(Color.WHITE);canvas.drawCircle(x+(isChecked()?width-height/2:height/2),y+height/2,10*density,paint);}
}
