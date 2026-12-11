package cn.niguang.launcher;
import android.content.Context;
import android.content.res.ColorStateList;
import android.graphics.Color;
import android.view.Gravity;
import android.widget.*;
import org.json.JSONObject;

final class SessionControlsView extends LinearLayout {
    private final String[] keys={"black","lock","mute_host","mute_after","paged_desktop"},fields={"BlackScreenOnRemote","LockOnEnd","MuteHostOnRemote","MuteAfterRemote","ForcePagedDesktop"};
    private final SessionToggle[] toggles=new SessionToggle[5];private final TextView[] hints=new TextView[5];private final LinearLayout[] hitRows=new LinearLayout[5];private final RemoteControlClient client;private final boolean compact;private boolean updating,online;private String state="unknown";
    SessionControlsView(Context context,RemoteControlClient client){this(context,client,false);}
    SessionControlsView(Context context,RemoteControlClient client,boolean compact){super(context);this.client=client;this.compact=compact;setOrientation(VERTICAL);setPadding(d(14),d(3),d(14),d(3));setBackground(MobileUi.surface(context,Color.WHITE,14,true));
        String[] labels={LocalText.t("远控时关闭实体屏"),LocalText.t("结束后锁屏"),LocalText.t("远控时电脑静音"),LocalText.t("结束远控后电脑自动静音"),LocalText.t("始终使用自绘桌面")};String[] notes=compact?new String[]{LocalText.t("即时切换，连接保持。"),LocalText.t("仅结束时锁屏。"),LocalText.t("远控端仍有声音。"),LocalText.t("仅结束时生效。"),LocalText.t("关闭时按容量自动选择。")}:new String[]{LocalText.t("远控中即时切换，连接保持。"),LocalText.t("结束远控后自动锁定本机，保护桌面与隐私。"),LocalText.t("电脑静音，远控设备继续播放。"),LocalText.t("仅在结束时静音本机，远控中可修改，不影响当前远控声音。"),LocalText.t("关闭时按网格容量自动选择；开启时始终使用可翻页桌面。")};
        for(int i=0;i<keys.length;i++){final int index=i;if(i>0){android.view.View line=new android.view.View(context);line.setBackgroundColor(MobileUi.LINE);addView(line,new LayoutParams(-1,d(1)));}
            LinearLayout row=new LinearLayout(context);row.setGravity(Gravity.CENTER_VERTICAL);row.setPadding(0,d(compact?(getResources().getConfiguration().fontScale>1.5f?2:3):(i==0||i==2?0:8)),0,d(compact?(getResources().getConfiguration().fontScale>1.5f?2:3):(i==0||i==2?0:8)));row.setMinimumHeight(d(compact?48:(i==0||i==2?50:i==1?64:76)));TextView icon=MobileUi.text(context,"",14,MobileUi.INK,false);icon.setCompoundDrawablesWithIntrinsicBounds(new MobileUi.Glyph(context,i==0||i==4?"desktop":i==1?"lock":"muted",MobileUi.INK),null,null,null);row.addView(icon,new LayoutParams(d(36),d(compact?38:28)));
            LinearLayout copy=new LinearLayout(context);copy.setOrientation(VERTICAL);TextView label=MobileUi.text(context,labels[i],compact?13:14,MobileUi.INK,true);copy.addView(label);hints[i]=MobileUi.text(context,notes[i],compact?10:11,MobileUi.MUTED,false);hints[i].setPadding(0,d(3),d(4),0);copy.addView(hints[i]);if(i==0||i==2||(compact&&getResources().getConfiguration().fontScale>1.5f))hints[i].setVisibility(GONE);row.addView(copy,new LayoutParams(0,-2,1));
            SessionToggle toggle=new SessionToggle(context);toggle.setContentDescription(labels[i]);toggles[i]=toggle;row.addView(toggle,new LayoutParams(d(48),d(44)));toggle.setOnCheckedChangeListener((v,value)->{if(!updating)client.switchValue(keys[index],value);});hitRows[i]=row;row.setOnClickListener(v->{if(toggle.isEnabled())toggle.toggle();});row.setFocusable(false);row.setImportantForAccessibility(android.view.View.IMPORTANT_FOR_ACCESSIBILITY_NO);addView(row,new LayoutParams(-1,-2));
        }activity(false,false);
    }
    private int d(int n){return MobileUi.dp(getContext(),n);}
    void render(JSONObject status,boolean online){this.online=online&&status!=null;state=status==null?"unknown":status.optString("State","unknown");if(status!=null){updating=true;try{for(int i=0;i<keys.length;i++){boolean value=status.optBoolean(fields[i],i<2);if(toggles[i].isChecked()!=value)toggles[i].setChecked(value);}}finally{updating=false;}hints[2].setVisibility(!status.optString("HostEdition").equals("original")?GONE:VISIBLE);MobileUi.value(hints[2],status.optString("HostEdition").equals("original")?LocalText.t("原版：下次启用生效。"):compact?LocalText.t("即时切换，远控端继续播放。"):LocalText.t("远控中即时切换，远控端继续播放。"));}activity(client.busy(),false);}
    void activity(boolean busy,boolean uncertain){boolean enabled=online&&!busy&&!uncertain&&!state.equals("error")&&!state.equals("unknown");for(int i=0;i<toggles.length;i++){MobileUi.enabled(toggles[i],enabled);if(hitRows[i]!=null)MobileUi.enabled(hitRows[i],enabled);}}
}
