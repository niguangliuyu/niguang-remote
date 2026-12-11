package cn.niguang.launcher;
import android.app.Application;import android.view.View;import java.lang.reflect.Field;import org.json.JSONObject;import org.junit.Test;import org.junit.runner.RunWith;import org.robolectric.Robolectric;import org.robolectric.RobolectricTestRunner;import org.robolectric.annotation.Config;import org.robolectric.annotation.LooperMode;import static org.junit.Assert.*;
@RunWith(RobolectricTestRunner.class) @Config(sdk=34,application=Application.class) @LooperMode(LooperMode.Mode.PAUSED)
public class LockedReentryUiTest {
 public static class Preview extends MainActivity {protected boolean preview(){return true;}protected MobileApi.Transport transport(){return (path,body)->{throw new AssertionError("No request in view-state test");};}}
 private View button(MainActivity activity,String name)throws Exception{Field field=MainActivity.class.getDeclaredField(name);field.setAccessible(true);return (View)field.get(activity);}
 @Test public void safeDeferredRecoveryEnablesBothPhoneAndTabletActions()throws Exception{
  Preview activity=Robolectric.buildActivity(Preview.class).create().get();try{
   Field paired=MainActivity.class.getDeclaredField("paired");paired.setAccessible(true);paired.setBoolean(activity,true);
   JSONObject status=new JSONObject().put("State","idle").put("Profile","balanced").put("DesktopRecoveryPending",false).put("DesktopRecoveryDeferred",true).put("DesktopRecoveryWaitingForUnlock",true);
   activity.status(status,true);assertTrue(button(activity,"mobile").isEnabled());assertTrue(button(activity,"activate").isEnabled());assertEquals(LocalText.t("待命中"),MobileSessionState.label(status));
   status.put("DesktopRecoveryPending",true).put("DesktopRecoveryDeferred",false);activity.status(status,true);assertFalse(button(activity,"mobile").isEnabled());assertFalse(button(activity,"activate").isEnabled());
   status.put("DesktopRecoveryPending",false);activity.status(status,true);assertTrue(button(activity,"mobile").isEnabled());assertTrue(button(activity,"activate").isEnabled());
  }finally{activity.onDestroy();}
 }
}
