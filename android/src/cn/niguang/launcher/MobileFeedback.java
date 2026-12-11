package cn.niguang.launcher;

import android.animation.ValueAnimator;
import android.app.Activity;
import android.app.Dialog;
import android.content.Context;
import android.graphics.*;
import android.graphics.drawable.ColorDrawable;
import android.view.*;
import android.view.animation.LinearInterpolator;
import android.widget.*;

/** Native implementation of design/mobile-feedback-imagegen-v1.png. */
public final class MobileFeedback {
    private static int dp(Context c,int n){return MobileUi.dp(c,n);}
    private static LinearLayout column(Context c){LinearLayout v=new LinearLayout(c);v.setOrientation(1);v.setGravity(Gravity.CENTER_HORIZONTAL);return v;}
    private static void add(LinearLayout parent,View child,int height,int top){LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,height<0?height:dp(parent.getContext(),height));lp.topMargin=dp(parent.getContext(),top);parent.addView(child,lp);}
    private static TextView label(Context c,String text,int size,int color,boolean bold){TextView v=MobileUi.text(c,LocalText.t(text),size,color,bold);v.setGravity(Gravity.CENTER);return v;}
    private static void window(Dialog dialog,Activity activity){Window w=dialog.getWindow();if(w==null)return;w.setBackgroundDrawable(new ColorDrawable(Color.TRANSPARENT));w.addFlags(WindowManager.LayoutParams.FLAG_DIM_BEHIND);WindowManager.LayoutParams lp=w.getAttributes();lp.dimAmount=.40f;lp.width=Math.min(dp(activity,326),activity.getResources().getDisplayMetrics().widthPixels-dp(activity,32));lp.height=-2;lp.gravity=Gravity.CENTER;w.setAttributes(lp);}
    private static ScrollView scroll(Context c,LinearLayout card){ScrollView scroll=new ScrollView(c){@Override protected void onMeasure(int width,int height){int maximum=Math.max(dp(c,160),c.getResources().getDisplayMetrics().heightPixels-dp(c,64));super.onMeasure(width,MeasureSpec.makeMeasureSpec(Math.min(maximum,MeasureSpec.getSize(height)==0?maximum:MeasureSpec.getSize(height)),MeasureSpec.AT_MOST));}};scroll.setFillViewport(false);scroll.setClipToPadding(false);scroll.setVerticalScrollBarEnabled(true);scroll.addView(card);return scroll;}
    private static LinearLayout card(Context c){LinearLayout v=new LinearLayout(c){@Override protected void onMeasure(int width,int height){int maximum=Math.max(dp(c,160),c.getResources().getDisplayMetrics().heightPixels-dp(c,64));super.onMeasure(width,MeasureSpec.makeMeasureSpec(Math.min(maximum,MeasureSpec.getSize(height)==0?maximum:MeasureSpec.getSize(height)),MeasureSpec.AT_MOST));}};v.setOrientation(1);v.setGravity(Gravity.CENTER_HORIZONTAL);v.setPadding(dp(c,24),dp(c,28),dp(c,24),dp(c,24));v.setBackground(MobileUi.surface(c,Color.WHITE,24,true));return v;}

    public static Dialog confirm(Activity activity,String title,String message,String positive,Runnable accept,String negative,Runnable cancel){
        return choice(activity,"power",title,message,positive,accept,negative,cancel);
    }
    public static Dialog message(Activity activity,String title,String message,String positive,Runnable accept,String negative,Runnable cancel){
        return choice(activity,"alert",title,message,positive,accept,negative,cancel);
    }
    private static Dialog choice(Activity activity,String kind,String title,String message,String positive,Runnable accept,String negative,Runnable cancel){
        Dialog dialog=new Dialog(activity);dialog.requestWindowFeature(Window.FEATURE_NO_TITLE);LinearLayout card=card(activity),body=column(activity);ScrollView bodyScroll=new ScrollView(activity);bodyScroll.setVerticalScrollBarEnabled(true);bodyScroll.addView(body);card.addView(bodyScroll,new LinearLayout.LayoutParams(-1,-2,1));
        FrameLayout badge=new FrameLayout(activity);badge.setBackground(MobileUi.surface(activity,0xFFE3ECFF,42,false));ImageView icon=MobileUi.glyph(activity,kind,MobileUi.INK);FrameLayout.LayoutParams iconLp=new FrameLayout.LayoutParams(dp(activity,36),dp(activity,36),Gravity.CENTER);badge.addView(icon,iconLp);body.addView(badge,new LinearLayout.LayoutParams(dp(activity,84),dp(activity,84)));
        add(body,label(activity,title,22,MobileUi.INK,true),-2,22);add(body,label(activity,message,15,MobileUi.MUTED,false),-2,14);
        LinearLayout actions=new LinearLayout(activity);boolean stack=activity.getResources().getConfiguration().fontScale>1.3f;actions.setOrientation(stack?1:0);
        Button back=MobileUi.button(activity,LocalText.t(negative),false),end=MobileUi.button(activity,LocalText.t(positive),true);
        LinearLayout.LayoutParams a=new LinearLayout.LayoutParams(stack?-1:0,dp(activity,48),stack?0:1),b=new LinearLayout.LayoutParams(stack?-1:0,dp(activity,48),stack?0:1);if(stack)b.topMargin=dp(activity,10);else{a.rightMargin=dp(activity,5);b.leftMargin=dp(activity,5);}actions.addView(back,a);actions.addView(end,b);add(card,actions,-2,26);
        back.setOnClickListener(v->{dialog.dismiss();if(cancel!=null)cancel.run();});end.setOnClickListener(v->{dialog.dismiss();if(accept!=null)accept.run();});dialog.setOnCancelListener(d->{if(cancel!=null)cancel.run();});LocalText.bind(card);dialog.setContentView(card);dialog.setCanceledOnTouchOutside(false);dialog.show();window(dialog,activity);return dialog;
    }

    /** One layout for production connection and offline previews. */
    public static final class ConnectionPage extends ScrollView {
        public final ProgressCard feedback;public final Button retry,back;private final LinearLayout outer,actions;private final TextView brand;private int layoutMode=-1;
        public ConnectionPage(Activity a){super(a);setFillViewport(true);setBackgroundColor(MobileUi.BASE);LocalText.bind(this);outer=column(a);outer.setGravity(Gravity.TOP);addView(outer);
            brand=MobileUi.text(a,LocalText.t("niguang的远控"),22,MobileUi.INK,true);outer.addView(brand,new LinearLayout.LayoutParams(-1,-2));feedback=new ProgressCard(a,false);outer.addView(feedback,new LinearLayout.LayoutParams(-1,-2));
            actions=new LinearLayout(a);retry=MobileUi.button(a,LocalText.t("重试连接"),true);retry.setVisibility(GONE);back=MobileUi.button(a,LocalText.t("返回"),false);actions.addView(retry);actions.addView(back);feedback.addView(actions,new LinearLayout.LayoutParams(-1,-2));
            setOnApplyWindowInsetsListener((v,insets)->{int l=insets.getSystemWindowInsetLeft(),r=insets.getSystemWindowInsetRight(),t=insets.getSystemWindowInsetTop(),b=insets.getSystemWindowInsetBottom();if(android.os.Build.VERSION.SDK_INT>=28&&insets.getDisplayCutout()!=null){l=Math.max(l,insets.getDisplayCutout().getSafeInsetLeft());r=Math.max(r,insets.getDisplayCutout().getSafeInsetRight());t=Math.max(t,insets.getDisplayCutout().getSafeInsetTop());b=Math.max(b,insets.getDisplayCutout().getSafeInsetBottom());}setPadding(l,t,r,b);return insets;});requestApplyInsets();
        }
        @Override protected void onMeasure(int width,int height){int w=MeasureSpec.getSize(width)-getPaddingLeft()-getPaddingRight(),h=MeasureSpec.getSize(height)-getPaddingTop()-getPaddingBottom();boolean wide=w>h&&h<dp(getContext(),520),tiny=h<dp(getContext(),320);boolean large=getResources().getConfiguration().fontScale>1.3f;int mode=(wide?1:0)+(tiny?2:0)+(large?4:0);int side=Math.max(dp(getContext(),wide?20:16),(w-dp(getContext(),wide?820:560))/2);outer.setPadding(side,dp(getContext(),wide?12:24),side,dp(getContext(),wide?12:24));
            if(mode!=layoutMode){layoutMode=mode;brand.setVisibility(wide&&(tiny||large)?GONE:VISIBLE);brand.setTextSize(wide?18:22);brand.setPadding(0,0,0,dp(getContext(),wide?12:24));feedback.layoutFor(wide,tiny||large);boolean stack=large&&!wide;actions.setOrientation(stack?LinearLayout.VERTICAL:LinearLayout.HORIZONTAL);LinearLayout.LayoutParams first=new LinearLayout.LayoutParams(stack?-1:0,dp(getContext(),48),stack?0:1),last=new LinearLayout.LayoutParams(stack?-1:0,dp(getContext(),48),stack?0:1);if(stack)last.topMargin=dp(getContext(),10);else first.rightMargin=dp(getContext(),6);retry.setLayoutParams(first);back.setLayoutParams(last);LinearLayout.LayoutParams lp=(LinearLayout.LayoutParams)actions.getLayoutParams();lp.topMargin=dp(getContext(),wide?12:28);actions.setLayoutParams(lp);}
            super.onMeasure(width,height);
        }
    }

    public static final class ProgressCard extends LinearLayout {
        private final TextView title,detail,note;private final Orbit orbit;private final Stepper steps;private final LinearLayout hero,copy;private final boolean compact;private boolean complete;private int mode=-1;
        public ProgressCard(Context c,boolean compact){super(c);this.compact=compact;setOrientation(VERTICAL);setGravity(Gravity.CENTER_HORIZONTAL);setBackground(MobileUi.surface(c,Color.WHITE,compact?24:16,true));hero=new LinearLayout(c);hero.setGravity(Gravity.CENTER);addView(hero,new LinearLayout.LayoutParams(-1,-2));orbit=new Orbit(c);orbit.setTag("feedback-orbit");hero.addView(orbit);copy=column(c);hero.addView(copy);title=label(c,LocalText.t("正在连接电脑"),compact?22:24,MobileUi.INK,true);add(copy,title,-2,0);detail=label(c,LocalText.t("正在建立安全连接"),15,MobileUi.MUTED,false);detail.setAccessibilityLiveRegion(View.ACCESSIBILITY_LIVE_REGION_POLITE);add(copy,detail,-2,14);steps=new Stepper(c);add(this,steps,-2,24);note=label(c,LocalText.t("请保持应用在前台"),13,MobileUi.MUTED,false);add(this,note,-2,20);layoutFor(false,false);}
        void layoutFor(boolean wide,boolean tight){int next=(wide?1:0)+(tight?2:0);if(next==mode)return;mode=next;Context c=getContext();int pad=dp(c,wide?(tight?12:16):24);setPadding(pad,dp(c,wide?12:(compact?24:28)),pad,dp(c,wide?12:24));hero.setOrientation(wide?HORIZONTAL:VERTICAL);int icon=wide?(tight?64:88):(compact?112:196);orbit.setVisibility(wide&&getResources().getConfiguration().fontScale>1.3f?GONE:VISIBLE);orbit.setLayoutParams(new LinearLayout.LayoutParams(dp(c,icon),dp(c,icon)));LinearLayout.LayoutParams text=new LinearLayout.LayoutParams(wide?0:-1,-2,wide?1:0);if(wide)text.leftMargin=orbit.getVisibility()==VISIBLE?dp(c,16):0;else text.topMargin=dp(c,compact?8:18);copy.setLayoutParams(text);title.setTextSize(wide?20:(compact?22:24));detail.setTextSize(wide?13:15);LinearLayout.LayoutParams dl=(LinearLayout.LayoutParams)detail.getLayoutParams();dl.topMargin=dp(c,wide?6:14);detail.setLayoutParams(dl);LinearLayout.LayoutParams sl=(LinearLayout.LayoutParams)steps.getLayoutParams();sl.topMargin=dp(c,wide?10:(compact?24:32));steps.setLayoutParams(sl);LinearLayout.LayoutParams nl=(LinearLayout.LayoutParams)note.getLayoutParams();nl.topMargin=dp(c,wide?6:(compact?20:36));note.setLayoutParams(nl);}
        public void update(int stage,String text){complete=false;orbit.state(0);steps.setVisibility(VISIBLE);note.setVisibility(VISIBLE);steps.stage(stage);MobileUi.value(title,LocalText.t("正在连接电脑"));MobileUi.value(detail,LocalText.t(text));MobileUi.value(note,LocalText.t("请保持应用在前台"));}
        public void heading(String text){MobileUi.value(title,LocalText.t(text));}
        public void failed(String message){complete=false;orbit.state(2);note.setVisibility(VISIBLE);MobileUi.value(title,LocalText.t("暂时未能连接"));MobileUi.value(detail,LocalText.t(message));MobileUi.value(note,LocalText.t("可重试，或返回检查电脑状态"));}
        public void idle(String heading,String message){complete=false;orbit.state(3);steps.setVisibility(GONE);note.setVisibility(GONE);MobileUi.value(title,LocalText.t(heading));MobileUi.value(detail,LocalText.t(message));MobileUi.value(note,"");}
        public void task(String heading,String message){complete=false;orbit.state(0);steps.setVisibility(GONE);note.setVisibility(VISIBLE);MobileUi.value(title,LocalText.t(heading));MobileUi.value(detail,LocalText.t(message));MobileUi.value(note,LocalText.t("请保持应用在前台"));}
        public void success(){complete=true;orbit.state(1);steps.setVisibility(VISIBLE);note.setVisibility(VISIBLE);steps.stage(3);MobileUi.value(title,LocalText.t("远控已连接"));MobileUi.value(detail,LocalText.t("桌面已准备就绪"));MobileUi.value(note,LocalText.t("正在进入桌面"));}
        public boolean complete(){return complete;}
    }
    public static final class LoadingDialog extends Dialog {
        private final ProgressCard card;private final String heading;private Button returnButton;
        public LoadingDialog(Activity activity,String title,String message,boolean cancelable,Runnable cancel){super(activity);setOwnerActivity(activity);heading=title;requestWindowFeature(Window.FEATURE_NO_TITLE);card=new ProgressCard(activity,true);LocalText.bind(card);setMessage(message);setContentView(scroll(activity,card));setCancelable(cancelable);setCanceledOnTouchOutside(false);if(cancel!=null)setOnCancelListener(d->cancel.run());}
        @Override public void show(){super.show();window(this,(Activity)getOwner());}
        private Context getOwner(){return getContext() instanceof Activity?getContext():getOwnerActivity();}
        public void setMessage(String message){if(LocalText.t(heading).equals(LocalText.t("正在连接电脑"))){card.update(2,message);card.heading(heading);}else card.task(heading,message);}
        public void offerReturn(String text,Runnable action){if(returnButton==null){returnButton=MobileUi.button(getContext(),text,false);LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,dp(getContext(),48));lp.topMargin=dp(getContext(),20);card.addView(returnButton,lp);}returnButton.setOnClickListener(v->{dismiss();action.run();});}
    }
    public static LoadingDialog loading(Activity activity,String title,String message,boolean cancelable,Runnable cancel){LoadingDialog d=new LoadingDialog(activity,title,message,cancelable,cancel);d.setOwnerActivity(activity);d.show();return d;}
    public static void connected(Activity activity){
        FrameLayout overlay=new FrameLayout(activity);overlay.setClickable(false);overlay.setFocusable(false);ProgressCard card=new ProgressCard(activity,true);card.success();FrameLayout.LayoutParams lp=new FrameLayout.LayoutParams(Math.min(dp(activity,326),activity.getResources().getDisplayMetrics().widthPixels-dp(activity,32)),-2,Gravity.CENTER);overlay.addView(card,lp);activity.addContentView(overlay,new ViewGroup.LayoutParams(-1,-1));overlay.postDelayed(()->overlay.animate().alpha(0).setDuration(180).withEndAction(()->{ViewParent p=overlay.getParent();if(p instanceof ViewGroup)((ViewGroup)p).removeView(overlay);}).start(),650);
    }
    private static final class Orbit extends View {
        private final Paint paint=new Paint(Paint.ANTI_ALIAS_FLAG);private ValueAnimator animator;private float phase;private int state;private final Runnable startMotion=this::motion;
        Orbit(Context c){super(c);setImportantForAccessibility(IMPORTANT_FOR_ACCESSIBILITY_NO);}
        void state(int value){if(state!=value){state=value;motion();}invalidate();}
        private void stop(){if(animator!=null){animator.cancel();animator=null;}}
        private void motion(){stop();if(state!=0||!isAttachedToWindow()||!isShown()||getWindowVisibility()!=VISIBLE||!ValueAnimator.areAnimatorsEnabled())return;animator=ValueAnimator.ofFloat(phase,phase+360);animator.setDuration(1800);animator.setRepeatCount(ValueAnimator.INFINITE);animator.setInterpolator(new LinearInterpolator());animator.addUpdateListener(a->{phase=(float)a.getAnimatedValue()%360;invalidate();});animator.start();}
        private void scheduleMotion(){removeCallbacks(startMotion);post(startMotion);}
        @Override protected void onAttachedToWindow(){super.onAttachedToWindow();scheduleMotion();}
        @Override protected void onDetachedFromWindow(){removeCallbacks(startMotion);stop();super.onDetachedFromWindow();}
        @Override protected void onWindowVisibilityChanged(int visibility){super.onWindowVisibilityChanged(visibility);if(visibility==VISIBLE)scheduleMotion();else{removeCallbacks(startMotion);stop();}}
        @Override public void onVisibilityAggregated(boolean visible){super.onVisibilityAggregated(visible);if(visible)scheduleMotion();else{removeCallbacks(startMotion);stop();}}
        @Override protected void onDraw(Canvas canvas){super.onDraw(canvas);canvas.save();float scale=Math.min(getWidth(),getHeight())/196f;canvas.translate(getWidth()/2f,getHeight()/2f);canvas.scale(scale,scale);paint.setStyle(Paint.Style.FILL);paint.setColor(state==1?0xFFDCF5E3:0xFFE3ECFF);canvas.drawCircle(0,0,72,paint);paint.setStyle(Paint.Style.STROKE);paint.setStrokeWidth(2);paint.setStrokeCap(Paint.Cap.ROUND);paint.setStrokeJoin(Paint.Join.ROUND);
            if(state==1){paint.setColor(0xFF24874A);paint.setStrokeWidth(4);Path check=new Path();check.moveTo(-22,0);check.lineTo(-6,16);check.lineTo(26,-18);canvas.drawPath(check,paint);}else if(state==2){paint.setColor(MobileUi.RED);paint.setStrokeWidth(4);canvas.drawLine(0,-23,0,9,paint);canvas.drawPoint(0,25,paint);}else{
                paint.setColor(MobileUi.INK);paint.setStrokeWidth(3);canvas.drawRoundRect(-47,-17,-7,12,4,4,paint);canvas.drawLine(-47,5,-7,5,paint);canvas.drawLine(-27,12,-27,22,paint);canvas.drawLine(-39,23,-15,23,paint);canvas.drawRoundRect(32,-15,49,14,3,3,paint);canvas.drawPoint(40,9,paint);
                paint.setStyle(Paint.Style.FILL);for(int i=0;i<3;i++){paint.setAlpha(state==0?(int)(100+155*(.5+.5*Math.sin(Math.toRadians(phase-i*50)))):130);canvas.drawCircle(4+i*9,0,2,paint);}paint.setAlpha(255);
                if(state==0){paint.setStyle(Paint.Style.STROKE);paint.setStrokeWidth(1.4f);paint.setColor(0xFFD6E2FF);canvas.drawCircle(0,0,92,paint);paint.setColor(MobileUi.BLUE);canvas.drawArc(-92,-92,92,92,phase,125,false,paint);canvas.drawArc(-92,-92,92,92,phase+180,90,false,paint);paint.setStyle(Paint.Style.FILL);for(int i=0;i<2;i++){double angle=Math.toRadians(phase+i*180);canvas.drawCircle((float)Math.cos(angle)*92,(float)Math.sin(angle)*92,4.5f,paint);}}
            }canvas.restore();}
    }
    private static final class Stepper extends LinearLayout {
        private int active;private final TextView[] labels=new TextView[3];private final View track;
        Stepper(Context c){super(c);setOrientation(1);track=new View(c){private final Paint p=new Paint(Paint.ANTI_ALIAS_FLAG);@Override protected void onDraw(Canvas canvas){float y=getHeight()/2f,part=getWidth()/3f;p.setStrokeWidth(dp(c,1));p.setColor(0xFFCFD7E3);canvas.drawLine(part*.5f,y,part*2.5f,y,p);p.setColor(MobileUi.BLUE);canvas.drawLine(part*.5f,y,part*(Math.min(active,2)+.5f),y,p);for(int i=0;i<3;i++){float x=part*(i+.5f);p.setColor(i<=active?MobileUi.BLUE:0xFFCFD7E3);p.setStyle(Paint.Style.FILL);canvas.drawCircle(x,y,dp(c,8),p);p.setColor(Color.WHITE);canvas.drawCircle(x,y,dp(c,i<active?0:5),p);if(i<active){p.setStyle(Paint.Style.STROKE);p.setStrokeWidth(dp(c,1));p.setStrokeCap(Paint.Cap.ROUND);canvas.drawLine(x-dp(c,3),y,x-dp(c,1),y+dp(c,2),p);canvas.drawLine(x-dp(c,1),y+dp(c,2),x+dp(c,4),y-dp(c,3),p);p.setStyle(Paint.Style.FILL);}}}};addView(track,new LinearLayout.LayoutParams(-1,dp(c,24)));LinearLayout row=new LinearLayout(c);String[] names={LocalText.t("安全连接"),LocalText.t("准备桌面"),LocalText.t("开始远控")};for(int i=0;i<3;i++){labels[i]=label(c,names[i],13,MobileUi.MUTED,false);row.addView(labels[i],new LinearLayout.LayoutParams(0,-2,1));}addView(row);stage(0);}
        void stage(int value){active=Math.max(0,Math.min(3,value));for(int i=0;i<3;i++)labels[i].setTextColor(i<=active?MobileUi.INK:MobileUi.MUTED);track.invalidate();setContentDescription(LocalText.t("安全连接、准备桌面、开始远控；")+(active==3?LocalText.t("全部完成"):LocalText.t("当前第 ")+(active+1)+LocalText.t(" 步")));}
    }
}
