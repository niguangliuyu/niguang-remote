package cn.niguang.launcher;

import android.app.Activity;
import android.os.Bundle;
import android.webkit.WebView;
import java.io.ByteArrayOutputStream;
import java.io.InputStream;

/** Offline, versioned legal notices distributed with the APK. No server required. */
public final class OpenSourceActivity extends Activity {
    @Override public void onCreate(Bundle state) {
        super.onCreate(state);
        setTitle("开源许可 / Open-source licenses");
        WebView view=new WebView(this);
        view.getSettings().setJavaScriptEnabled(false);
        view.getSettings().setAllowFileAccess(false);
        view.getSettings().setAllowContentAccess(false);
        view.getSettings().setBlockNetworkLoads(true);
        setContentView(view);
        try(InputStream in=getAssets().open("licenses/index.html")) {
            ByteArrayOutputStream bytes=new ByteArrayOutputStream();
            byte[] buffer=new byte[8192];int n;
            while((n=in.read(buffer))!=-1)bytes.write(buffer,0,n);
            view.loadDataWithBaseURL("https://licenses.invalid/",bytes.toString("UTF-8"),"text/html","UTF-8",null);
        } catch(Exception e) {
            view.loadData("License assets missing. This build must not be distributed.","text/plain","UTF-8");
        }
    }
}
