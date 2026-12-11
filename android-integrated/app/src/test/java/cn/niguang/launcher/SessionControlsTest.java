package cn.niguang.launcher;

import android.app.Application;
import android.content.res.Configuration;
import android.view.View;
import android.widget.LinearLayout;
import android.widget.CompoundButton;
import org.json.JSONObject;
import org.junit.Test;
import org.junit.runner.RunWith;
import org.robolectric.RuntimeEnvironment;
import org.robolectric.RobolectricTestRunner;
import org.robolectric.annotation.Config;
import static org.junit.Assert.*;

/** Local JVM views only: no VPN, sockets, device or stream. */
@RunWith(RobolectricTestRunner.class)
@Config(sdk=34,application=Application.class,qualifiers="w393dp-h851dp-xhdpi")
public class SessionControlsTest {
    @Test public void fifthSwitchTracksServerAndFitsNarrowAndLargeText() throws Exception {
        Application app=RuntimeEnvironment.getApplication();
        Configuration original=new Configuration(app.getResources().getConfiguration());
        RemoteControlClient client=new RemoteControlClient((path,body)->{throw new AssertionError("No request during render");},new RemoteControlClient.Listener(){
            public void status(JSONObject value,boolean online){} public void mixer(JSONObject value){}
            public void activity(boolean busy,boolean uncertain){} public void notice(String text){}
        });
        try {
            for(float font:new float[]{1f,1.5f,2f}) for(boolean compact:new boolean[]{false,true}) {
                Configuration config=new Configuration(original);config.fontScale=font;app.getResources().updateConfiguration(config,app.getResources().getDisplayMetrics());
                SessionControlsView view=new SessionControlsView(app,client,compact);
                assertEquals(9,view.getChildCount());
                JSONObject status=new JSONObject().put("State","connected").put("HostEdition","foundation").put("ForcePagedDesktop",true);
                view.render(status,true);
                LinearLayout row=(LinearLayout)view.getChildAt(8);CompoundButton toggle=(CompoundButton)row.getChildAt(2);
                assertTrue(toggle.isChecked());assertTrue(toggle.isEnabled());
                status.put("ForcePagedDesktop",false);view.render(status,true);assertFalse(toggle.isChecked());
                int width=MobileUi.dp(app,280);view.measure(View.MeasureSpec.makeMeasureSpec(width,View.MeasureSpec.EXACTLY),View.MeasureSpec.makeMeasureSpec(20000,View.MeasureSpec.AT_MOST));view.layout(0,0,width,view.getMeasuredHeight());
                assertTrue(row.getBottom()<=view.getHeight());assertTrue(row.getHeight()>=MobileUi.dp(app,44));
                view.render(status,false);assertFalse(toggle.isEnabled());
            }
        } finally {client.close();app.getResources().updateConfiguration(original,app.getResources().getDisplayMetrics());}
    }
}
