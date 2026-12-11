package cn.niguang.launcher;
import org.json.JSONObject;
/** Streaming lifecycle and deferred desktop housekeeping are separate states. */
final class MobileSessionState {
 static String label(JSONObject s){
  String state=s.optString("State","unknown");
  if(state.equals("idle"))return s.optBoolean("DesktopRecoveryPending")?LocalText.t("远控已结束"):LocalText.t("待命中");
  if(state.equals("ready"))return LocalText.t("远控已启用");
  if(state.equals("connected"))return LocalText.t("远控中");
  if(state.equals("reconnect"))return LocalText.t("可重连 · ")+s.optInt("ReconnectRemaining")+LocalText.t(" 秒");
  return LocalText.t("需要检查");
 }
}
