package cn.niguang.launcher;
import android.app.Application;import org.json.JSONObject;import org.junit.Test;import org.junit.runner.RunWith;import org.robolectric.RobolectricTestRunner;import org.robolectric.annotation.Config;import static org.junit.Assert.*;
@RunWith(RobolectricTestRunner.class) @Config(sdk=34,application=Application.class)
public class MobileSessionStateTest {
 @Test public void completedStreamIsNotShownAsAnUnfinishedExit()throws Exception{
  JSONObject status=new JSONObject().put("State","idle").put("DesktopRecoveryPending",true).put("DesktopRecoveryWaitingForUnlock",true);
  assertEquals(LocalText.t("远控已结束"),MobileSessionState.label(status));
  status.put("DesktopRecoveryWaitingForUnlock",false);assertEquals(LocalText.t("远控已结束"),MobileSessionState.label(status));
  status.put("DesktopRecoveryPending",false);assertEquals(LocalText.t("待命中"),MobileSessionState.label(status));
  status.put("State","reconnect").put("ReconnectRemaining",59);assertTrue(MobileSessionState.label(status).contains("59"));
 }
}
