package cn.niguang.launcher;
import org.json.JSONObject;
/** Native observation, never a local click counter. */
final class DesktopButtonState {
    final String mode;final boolean enabled;final long revision;
    DesktopButtonState(String mode,boolean enabled,long revision){this.mode=mode;this.enabled=enabled;this.revision=revision;}
    static DesktopButtonState unknown(){return new DesktopButtonState("desktop",false,0);}
    DesktopButtonState disabled(){return new DesktopButtonState(mode,false,revision);}
    static DesktopButtonState read(JSONObject state,boolean online){JSONObject value=state==null?null:state.optJSONObject("DesktopControl");String mode=value==null?"none":value.optString("Mode","none");boolean ready=state!=null&&(state.optString("State").equals("connected")||state.optString("State").equals("ready"));return new DesktopButtonState(mode.equals("windows")?"windows":"desktop",online&&ready&&value!=null&&value.optBoolean("Available")&&(mode.equals("desktop")||mode.equals("windows")),value==null?0:value.optLong("Revision"));}
    String label(){return mode.equals("windows")?"返回窗口":"返回桌面";}
}
