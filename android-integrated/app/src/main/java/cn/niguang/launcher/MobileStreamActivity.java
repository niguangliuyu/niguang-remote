package cn.niguang.launcher;
import android.app.Dialog;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.os.SystemClock;
import android.view.View;
import android.view.MotionEvent;
import android.view.ViewConfiguration;
import android.widget.FrameLayout;
import android.widget.Toast;
import com.limelight.Game;
import com.limelight.nvstream.NvConnection;
import com.limelight.nvstream.input.MouseButtonPacket;
import com.limelight.nvstream.input.KeyboardPacket;
/** In-app stream with explicit emergency controls alongside upstream gestures. */
public final class MobileStreamActivity extends Game {
    @Override protected void attachBaseContext(android.content.Context base){super.attachBaseContext(LocalText.wrap(base));}

    private RemoteControlClient endClient;private boolean endingRemote,endConfirmed;private String endMessage;private MobileFeedback.LoadingDialog endProgress;
    private boolean touchMode=true,statsEnabled=false;private TouchGestureEngine gestures;private StreamToolsOverlay tools;private PcKeyboardOverlay pcKeyboard;
    private final Handler touchHandler=new Handler(Looper.getMainLooper());
    private final Runnable held=()->{if(gestures!=null)gestures.hold(SystemClock.uptimeMillis());};
    private int dp(int value){return Math.round(value*getResources().getDisplayMetrics().density);}
    @Override public void onCreate(Bundle saved){super.onCreate(saved);if(isFinishing())return;
        touchMode=getSharedPreferences("mobile-stream",MODE_PRIVATE).getBoolean("touch-mode",true);
        statsEnabled=getSharedPreferences("mobile-stream",MODE_PRIVATE).getBoolean("stats-enabled",false);
        niguangSetPerformanceStats(statsEnabled);
        gestures=new TouchGestureEngine(new TouchGestureEngine.Output(){
            public void position(float x,float y){NvConnection c=niguangConnection();View v=niguangStreamView();if(c!=null&&v!=null&&v.getWidth()>0&&v.getHeight()>0)c.sendMousePosition((short)Math.max(0,Math.min(v.getWidth(),x)),(short)Math.max(0,Math.min(v.getHeight(),y)),(short)v.getWidth(),(short)v.getHeight());}
            public void left(boolean down){NvConnection c=niguangConnection();if(c!=null){if(down)c.sendMouseButtonDown(MouseButtonPacket.BUTTON_LEFT);else c.sendMouseButtonUp(MouseButtonPacket.BUTTON_LEFT);}}
            public void rightClick(){NvConnection c=niguangConnection();if(c!=null){c.sendMouseButtonDown(MouseButtonPacket.BUTTON_RIGHT);c.sendMouseButtonUp(MouseButtonPacket.BUTTON_RIGHT);}}
            public void scroll(float dx,float dy){NvConnection c=niguangConnection();if(c!=null){c.sendMouseHighResScroll((short)Math.max(-480,Math.min(480,dy*120/dp(48))));c.sendMouseHighResHScroll((short)Math.max(-480,Math.min(480,-dx*120/dp(48))));}}
        },ViewConfiguration.get(this).getScaledTouchSlop());
        tools=new StreamToolsOverlay(this,new StreamToolsOverlay.Callbacks(){
            public void openingTools(){touchHandler.removeCallbacks(held);if(gestures!=null)gestures.cancel();niguangCancelTouchContexts();if(pcKeyboard!=null)pcKeyboard.hide();}
            public void keyboard(){keyboardAction();}
            public void rightClick(){rightClickAction();}
            public void taskbar(){showTaskbar();}public void desktop(){releaseTouch();if(tools!=null)tools.requestDesktop();}
            public void statistics(){releaseTouch();statsEnabled=!statsEnabled;getSharedPreferences("mobile-stream",MODE_PRIVATE).edit().putBoolean("stats-enabled",statsEnabled).apply();android.preference.PreferenceManager.getDefaultSharedPreferences(MobileStreamActivity.this).edit().putBoolean("checkbox_enable_perf_overlay",statsEnabled).apply();niguangSetPerformanceStats(statsEnabled);refreshModes();}
            public void mode(boolean value){selectMode(value);}
            public void exit(){confirmEnd();}
            public void dragStarted(){releaseTouch();}
        });
        pcKeyboard=new PcKeyboardOverlay(this,tools.keyboardPreferences(),(code,down,modifiers)->{NvConnection c=niguangConnection();if(c!=null)c.sendKeyboardInput(code,down?KeyboardPacket.KEY_DOWN:KeyboardPacket.KEY_UP,modifiers,(byte)0);},new PcKeyboardOverlay.Listener(){public void opening(){releaseTouch();android.view.inputmethod.InputMethodManager ime=(android.view.inputmethod.InputMethodManager)getSystemService(INPUT_METHOD_SERVICE);if(ime!=null)ime.hideSoftInputFromWindow(getWindow().getDecorView().getWindowToken(),0);}public void settings(){tools.openKeyboardPage();}});
        pcKeyboard.setOnApplyWindowInsetsListener((v,insets)->{int l=insets.getSystemWindowInsetLeft(),t=insets.getSystemWindowInsetTop(),r=insets.getSystemWindowInsetRight(),b=insets.getSystemWindowInsetBottom();if(android.os.Build.VERSION.SDK_INT>=30){android.graphics.Insets safe=insets.getInsets(android.view.WindowInsets.Type.systemBars()|android.view.WindowInsets.Type.displayCutout());l=safe.left;t=safe.top;r=safe.right;b=safe.bottom;}pcKeyboard.setPadding(l,t,r,b);return insets;});
        addContentView(pcKeyboard,new FrameLayout.LayoutParams(-1,-1));addContentView(tools,new FrameLayout.LayoutParams(-1,-1));
        tools.requestApplyInsets();refreshModes();
    }
    private void keyboardAction(){releaseTouch();if(tools.keyboardPreferences().computer())pcKeyboard.toggle();else{pcKeyboard.hide();toggleKeyboard();}}
    private void confirmEnd(){releaseTouch();if(pcKeyboard!=null)pcKeyboard.hide();if(endingRemote)return;MobileFeedback.confirm(this,LocalText.t("结束这轮远控？"),LocalText.t("将停止串流并恢复电脑显示。\n锁屏和静音按当前设置执行。"),LocalText.t("结束远控"),this::endRemote,LocalText.t("继续使用"),null);}
    private void endRemote(){
        if(endingRemote)return;endingRemote=true;endConfirmed=false;endMessage=LocalText.t("正在恢复电脑显示");endProgress=MobileFeedback.loading(this,LocalText.t("正在结束远控"),endMessage,false,null);
        endClient=new RemoteControlClient(MobileApi.transport(this),new RemoteControlClient.Listener(){
            public void status(org.json.JSONObject status,boolean online){if(endingRemote&&online&&status!=null&&status.optBoolean("Ok",true)&&"idle".equals(status.optString("State"))){endConfirmed=true;setResult(RESULT_OK);finish();}}
            public void mixer(org.json.JSONObject mixer){}
            public void activity(boolean busy,boolean uncertain){if(uncertain&&endProgress!=null){endProgress.setMessage(LocalText.t("结束请求已发送，正在确认结果。可返回首页检查状态；不会重复发送。"));endProgress.offerReturn(LocalText.t("返回首页"),()->finish());}if(!busy&&!uncertain&&endingRemote&&!endConfirmed){endingRemote=false;if(endProgress!=null)endProgress.dismiss();MobileFeedback.confirm(MobileStreamActivity.this,LocalText.t("结束尚未确认"),endMessage,LocalText.t("检查状态"),()->finish(),LocalText.t("继续使用"),null);}}
            public void notice(String text){if(text!=null&&!text.isEmpty()){endMessage=text;if(endProgress!=null&&endProgress.isShowing())endProgress.setMessage(text);}}
        });endClient.start();try{endClient.command(new org.json.JSONObject().put("Action","deactivate"));}catch(Exception error){endingRemote=false;if(endProgress!=null)endProgress.dismiss();}
    }
    @Override public void connectionStarted(){super.connectionStarted();runOnUiThread(()->{if(!isFinishing()){MobileFeedback.connected(this);if(tools!=null)tools.registerDesktopControls();}});}
    @Override public void connectionTerminated(int code){runOnUiThread(()->{if(pcKeyboard!=null)pcKeyboard.hide();});if(endingRemote)return;super.connectionTerminated(code);}
    private void rightClickAction(){touchHandler.removeCallbacks(held);if(touchMode){gestures.armRight();refreshModes();Toast.makeText(this,gestures.rightArmed()?LocalText.t("请点一下需要右击的位置"):LocalText.t("已取消右键"),Toast.LENGTH_SHORT).show();}else{NvConnection c=niguangConnection();if(c!=null){c.sendMouseButtonDown(MouseButtonPacket.BUTTON_RIGHT);c.sendMouseButtonUp(MouseButtonPacket.BUTTON_RIGHT);}}}
    private void showTaskbar(){releaseTouch();NvConnection c=niguangConnection();if(c!=null){short win=(short)0x805B,t=(short)0x8054;c.sendKeyboardInput(win,KeyboardPacket.KEY_DOWN,KeyboardPacket.MODIFIER_META,(byte)0);try{c.sendKeyboardInput(t,KeyboardPacket.KEY_DOWN,KeyboardPacket.MODIFIER_META,(byte)0);}finally{c.sendKeyboardInput(t,KeyboardPacket.KEY_UP,KeyboardPacket.MODIFIER_META,(byte)0);c.sendKeyboardInput(win,KeyboardPacket.KEY_UP,(byte)0,(byte)0);}}}
    private void selectMode(boolean touch){releaseTouch();touchMode=touch;getSharedPreferences("mobile-stream",MODE_PRIVATE).edit().putBoolean("touch-mode",touchMode).apply();refreshModes();Toast.makeText(this,touchMode?LocalText.t("触摸：滑动滚动，长按拖动，双击执行双击"):LocalText.t("鼠标：滑动移动光标，双指滚动；实体键鼠照常使用"),Toast.LENGTH_LONG).show();}
    private void refreshModes(){if(tools!=null)tools.render(touchMode,statsEnabled,gestures!=null&&gestures.rightArmed());}
    @Override public void onBackPressed(){if(tools!=null&&tools.back())return;if(pcKeyboard!=null&&pcKeyboard.showing()){pcKeyboard.hide();return;}confirmEnd();}
    // Capture-provider callbacks also use these hooks, not just Activity key events.
    private final LocalKeyboardRouting editorRouting=new LocalKeyboardRouting();
    private boolean editingShortcut(){return tools!=null&&tools.editingKeyboardShortcut();}
    @Override public boolean handleKeyDown(android.view.KeyEvent event){if(!editorRouting.down(event.getKeyCode(),editingShortcut())){if(event.getKeyCode()==android.view.KeyEvent.KEYCODE_BACK&&event.getRepeatCount()==0)onBackPressed();return true;}return super.handleKeyDown(event);}
    @Override public boolean handleKeyUp(android.view.KeyEvent event){return !editorRouting.up(event.getKeyCode(),editingShortcut())||super.handleKeyUp(event);}
    @Override public boolean handleKeyMultiple(android.view.KeyEvent event){return editingShortcut()||super.handleKeyMultiple(event);}
    private void releaseTouch(){touchHandler.removeCallbacks(held);if(gestures!=null)gestures.reset();niguangCancelTouchContexts();refreshModes();}
    @Override public boolean onTouch(View view,MotionEvent event){
        if(!touchMode||gestures==null||event.getToolType(0)!=MotionEvent.TOOL_TYPE_FINGER)return super.onTouch(view,event);
        View stream=niguangStreamView();if(stream==null)return true;
        int[] source=new int[2],target=new int[2];if(view!=null)view.getLocationOnScreen(source);stream.getLocationOnScreen(target);
        float x=event.getX()+source[0]-target[0],y=event.getY()+source[1]-target[1];
        switch(event.getActionMasked()){
            case MotionEvent.ACTION_DOWN:if(x<0||y<0||x>stream.getWidth()||y>stream.getHeight())return true;gestures.down(x,y,event.getEventTime());touchHandler.postDelayed(held,450);break;
            case MotionEvent.ACTION_MOVE:gestures.move(x,y,event.getEventTime());break;
            case MotionEvent.ACTION_UP:touchHandler.removeCallbacks(held);gestures.up(x,y,event.getEventTime());refreshModes();break;
            case MotionEvent.ACTION_POINTER_DOWN:touchHandler.removeCallbacks(held);gestures.multiTouch();break;
            case MotionEvent.ACTION_CANCEL:releaseTouch();break;
        }
        return true;
    }
    @Override protected void onResume(){super.onResume();if(tools!=null)tools.resume();}
    @Override protected void onPause(){releaseTouch();if(pcKeyboard!=null)pcKeyboard.hide();if(tools!=null)tools.pause();super.onPause();}
    @Override protected void onDestroy(){releaseTouch();if(pcKeyboard!=null)pcKeyboard.destroy();if(endClient!=null)endClient.close();if(endProgress!=null)endProgress.dismiss();if(tools!=null)tools.destroy();touchHandler.removeCallbacksAndMessages(null);super.onDestroy();}
}
