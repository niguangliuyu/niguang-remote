package cn.niguang.launcher;
import android.app.Activity;
import android.content.Intent;
import android.content.SharedPreferences;
import android.graphics.Color;
import android.net.VpnService;
import android.os.Bundle;
import android.preference.PreferenceManager;
import android.util.Base64;
import android.view.WindowManager;
import android.view.DisplayCutout;
import android.view.WindowInsets;
import android.graphics.Rect;
import android.graphics.Point;
import android.os.Build;
import android.widget.*;
import com.limelight.Game;
import com.limelight.binding.PlatformBinding;
import com.limelight.nvstream.http.*;
import java.io.ByteArrayInputStream;
import java.security.cert.CertificateFactory;
import java.security.cert.X509Certificate;
import java.util.UUID;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;
import org.json.JSONObject;
public final class MobileConnectActivity extends Activity {
    @Override protected void attachBaseContext(android.content.Context base){super.attachBaseContext(LocalText.wrap(base));}

    private MobileFeedback.ProgressCard feedback;private Button retry,back;private final ExecutorService worker=Executors.newSingleThreadExecutor();private volatile boolean launching=false,cancelled=false,startedStream=false;
    private final java.util.concurrent.atomic.AtomicLong tunnelLease=new java.util.concurrent.atomic.AtomicLong();private volatile boolean retryOwnStream;
    private final android.os.Handler lifecycle=new android.os.Handler(android.os.Looper.getMainLooper());
    private final Runnable idleTunnelExpiry=()->{if(!startedStream&&!launching)worker.execute(this::disconnectTunnel);};
    private void keepTunnelForRetry(){lifecycle.removeCallbacks(idleTunnelExpiry);lifecycle.postDelayed(idleTunnelExpiry,65000);}
    private void disconnectTunnel(){long lease=tunnelLease.getAndSet(0);if(lease>0)MobileTunnel.disconnect(lease);}
    private MobileDisplay display;private int viewportWidth,viewportHeight;
    @Override public void onCreate(Bundle saved){super.onCreate(saved);getWindow().addFlags(WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON);
        MobileUi.chrome(this);MobileFeedback.ConnectionPage page=new MobileFeedback.ConnectionPage(this);feedback=page.feedback;retry=page.retry;back=page.back;setContentView(page);
        retry.setOnClickListener(v->prepare());back.setOnClickListener(v->finish());page.post(this::prepare);
    }
    private void readDisplay(){Point size=new Point();getWindowManager().getDefaultDisplay().getRealSize(size);int width=size.x,height=size.y;
        if(Build.VERSION.SDK_INT>=30){android.view.WindowMetrics metrics=getWindowManager().getCurrentWindowMetrics();Rect bounds=metrics.getBounds();android.graphics.Insets cutout=metrics.getWindowInsets().getInsetsIgnoringVisibility(WindowInsets.Type.displayCutout());width=bounds.width()-cutout.left-cutout.right;height=bounds.height()-cutout.top-cutout.bottom;}
        else{if(isInMultiWindowMode()&&getWindow().getDecorView().getWidth()>0){width=getWindow().getDecorView().getWidth();height=getWindow().getDecorView().getHeight();}if(Build.VERSION.SDK_INT>=28){WindowInsets insets=getWindow().getDecorView().getRootWindowInsets();DisplayCutout cutout=insets==null?null:insets.getDisplayCutout();if(cutout!=null){width-=cutout.getSafeInsetLeft()+cutout.getSafeInsetRight();height-=cutout.getSafeInsetTop()+cutout.getSafeInsetBottom();}}}
        viewportWidth=Math.max(width,height);viewportHeight=Math.min(width,height);display=MobileDisplay.landscape(width,height);
    }
    private MobileDisplay plan(JSONObject snapshot,MobileDisplay.Decoder decoder)throws Exception{
        String state=snapshot.optString("State"),profile=snapshot.optString("SessionProfile");
        if(state.equals("ready")||state.equals("reconnect")){
            int w=snapshot.optInt("StreamWidth"),h=snapshot.optInt("StreamHeight");
            if(profile.startsWith("adaptive-"))return MobileDisplay.fixed(w,h,true,decoder);
            if(profile.startsWith("mobile-"))return MobileDisplay.compatibilityFixed(w,h,decoder);
            throw new Exception(LocalText.t("本轮画面已固定，请先手动结束远控再重新适配。"));
        }
        if(!state.equals("idle"))throw new Exception(LocalText.t("请先结束远控并回到待命。"));
        if(getSharedPreferences("mobile-stream",MODE_PRIVATE).getString("resolution-policy","auto").equals("compat"))return MobileDisplay.compatibility(viewportWidth,viewportHeight,decoder);
        progress(1,LocalText.t("正在协商画面尺寸"));JSONObject options=MobileRelay.displayOptions(this);org.json.JSONArray values=options.optJSONArray("Modes");java.util.List<MobileDisplay.Mode> modes=new java.util.ArrayList<>();if(values!=null)for(int i=0;i<Math.min(128,values.length());i++){JSONObject value=values.optJSONObject(i);if(value!=null)modes.add(new MobileDisplay.Mode(value.optInt("Width"),value.optInt("Height")));}
        return MobileDisplay.select(viewportWidth,viewportHeight,modes,decoder);
    }
    private void progress(String text){progress(2,text);}
    private void progress(int stage,String text){runOnUiThread(()->{if(!isFinishing())feedback.update(stage,text);});}
    private void prepare(){if(launching)return;lifecycle.removeCallbacks(idleTunnelExpiry);readDisplay();cancelled=false;retry.setVisibility(android.view.View.GONE);feedback.update(0,LocalText.t("正在建立安全连接"));Intent permission=VpnService.prepare(this);if(permission!=null){feedback.update(0,LocalText.t("请允许建立仅通往自己电脑的 VPN。若其他 VPN 正在运行，Android 会切换到本应用的隧道。"));startActivityForResult(permission,41);}else connect();}
    private void connect(){launching=true;retry.setEnabled(false);worker.execute(()->{try{
        JSONObject s=readStatus();if(retryOwnStream&&s.optString("State").equals("connected"))progress(0,LocalText.t("正在等待上次串流完成断开…"));
        try{s=MobileReconnectWait.resolve(s,retryOwnStream,this::readStatus,Thread::sleep,android.os.SystemClock::elapsedRealtime,()->cancelled);}catch(MobileReconnectWait.Busy busy){throw new Exception(LocalText.t("另一台设备正在远控，请先在 iPad 或原手机退出。"));}catch(MobileReconnectWait.Settling pending){throw new Exception(LocalText.t("电脑仍在确认串流断开，请稍后在本页重试。"));}
        if(cancelled)return;display=plan(s,new DecoderCapabilities());if(cancelled)return;progress(0,LocalText.t("正在建立安全连接"));tunnelLease.set(MobileTunnel.acquire(this));if(cancelled)return;
        progress(1,LocalText.t("正在准备电脑桌面 · ")+display.resolution());JSONObject ready=(s.optString("State").equals("ready")||s.optString("State").equals("reconnect"))?s:MobileRelay.activate(this,display);if(cancelled)return;
        progress(LocalText.t("正在验证电脑并准备桌面…"));connectDesktop(ready);
    }catch(Exception e){if(!retryOwnStream||cancelled)disconnectTunnel();runOnUiThread(()->{if(retryOwnStream&&!cancelled)keepTunnelForRetry();if(!isFinishing()){feedback.failed(e.getMessage()==null?LocalText.t("手机连接失败，请重试。"):LocalText.t(e.getMessage()));retry.setVisibility(android.view.View.VISIBLE);}});}finally{launching=false;runOnUiThread(()->retry.setEnabled(true));}});}
    private JSONObject readStatus()throws Exception{JSONObject reply=MobileRelay.request(this,"/phone/status",null),status=reply.optJSONObject("Status");if(!reply.optBoolean("Online")||status==null)throw new Exception(LocalText.t("电脑离线，请确认已开机联网。"));return status;}
    private void connectDesktop(JSONObject status) throws Exception {
        SharedPreferences prefs=getSharedPreferences("mobile-stream",MODE_PRIVATE);String unique=prefs.getString("uid","");if(unique.isEmpty()){unique=UUID.randomUUID().toString();prefs.edit().putString("uid",unique).commit();}
        String encoded=prefs.getString("server-cert","");X509Certificate cert=encoded.isEmpty()?null:(X509Certificate)CertificateFactory.getInstance("X.509").generateCertificate(new ByteArrayInputStream(Base64.decode(encoded,Base64.NO_WRAP)));
        NvHTTP http=new NvHTTP(new ComputerDetails.AddressTuple(MobileDeployment.load(this).pcHost,47989),0,unique,cert,PlatformBinding.getCryptoProvider(this));
        String info=null;for(int i=0;i<8;i++){try{info=http.getServerInfo(true);break;}catch(Exception e){if(i==7)throw e;Thread.sleep(500);}}
        if(http.getPairState(info)!=PairingManager.PairState.PAIRED){
            String pin=PairingManager.generatePinString();progress(LocalText.t("首次连接需要配对电脑。\n\n四位配对码：")+pin+LocalText.t("\n\n在电脑 niguang 的“配对 ▾ → Sunshine 配对 · 四位 PIN”中输入此码；也可使用 Sunshine 管理页。\n\n首次配对请先让电脑显示桌面。此四位 PIN 与八位控制配对码不同。"));
            PairingManager manager=http.getPairingManager();if(manager.pair(info,pin)!=PairingManager.PairState.PAIRED)throw new Exception(LocalText.t("桌面配对未完成，请重新尝试；不要重新输入服务器八位配对码。"));
            cert=manager.getPairedCert();prefs.edit().putString("server-cert",Base64.encodeToString(cert.getEncoded(),Base64.NO_WRAP)).commit();
            http=new NvHTTP(new ComputerDetails.AddressTuple(MobileDeployment.load(this).pcHost,47989),0,unique,cert,PlatformBinding.getCryptoProvider(this));info=http.getServerInfo(true);
        }
        ComputerDetails computer=http.getComputerDetails(info);if(computer.runningGameId!=0&&!status.optString("State").equals("reconnect"))throw new Exception(LocalText.t("电脑仍有串流会话，请先退出原设备，稍后重试。"));
        NvApp desktop=null;for(NvApp app:http.getAppList())if(app.getAppName().equalsIgnoreCase("Desktop")){desktop=app;break;}if(desktop==null)throw new Exception(LocalText.t("电脑没有 Desktop 应用，请检查 Sunshine 应用列表。"));if(computer.runningGameId!=0&&computer.runningGameId!=desktop.getAppId())throw new Exception(LocalText.t("电脑仍有串流会话，请先退出原设备，稍后重试。"));
        if(status.optInt("StreamWidth")!=display.width || status.optInt("StreamHeight")!=display.height)throw new Exception(LocalText.t("电脑代理尚未应用手机专用桌面，请更新电脑 niguang的远控。"));
        String resolution=display.resolution();
        PreferenceManager.getDefaultSharedPreferences(this).edit().putString("list_resolution",resolution).putString("list_fps","30").putInt("seekbar_bitrate_kbps",display.bitrate()).putString("video_format",display.codec).putBoolean("checkbox_stretch_video",false).putBoolean("checkbox_enable_hdr",false).putBoolean("checkbox_touchscreen_trackpad",true).putBoolean("checkbox_enable_sops",false).putBoolean("checkbox_enable_perf_overlay",prefs.getBoolean("stats-enabled",false)).apply();
        Intent stream=new Intent(this,MobileStreamActivity.class);stream.putExtra(Game.EXTRA_HOST,MobileDeployment.load(this).pcHost);stream.putExtra(Game.EXTRA_PORT,47989);stream.putExtra(Game.EXTRA_HTTPS_PORT,computer.httpsPort);stream.putExtra(Game.EXTRA_APP_NAME,desktop.getAppName());stream.putExtra(Game.EXTRA_APP_ID,desktop.getAppId());stream.putExtra(Game.EXTRA_APP_HDR,false);stream.putExtra(Game.EXTRA_UNIQUEID,unique);stream.putExtra(Game.EXTRA_PC_UUID,computer.uuid);stream.putExtra(Game.EXTRA_PC_NAME,computer.name);stream.putExtra(Game.EXTRA_SERVER_CERT,cert.getEncoded());
        stream.putExtra("NiguangAdaptive",display.adaptive);stream.putExtra("NiguangWidth",display.width);stream.putExtra("NiguangHeight",display.height);
        if(cancelled)return;runOnUiThread(()->{if(!isFinishing()&&!cancelled){retryOwnStream=false;startedStream=true;startActivityForResult(stream,42);}});
    }
    @Override protected void onActivityResult(int request,int result,Intent data){super.onActivityResult(request,result,data);if(request==41){if(result==RESULT_OK)connect();else{feedback.failed(LocalText.t("未获得 VPN 权限，尚未连接电脑。"));retry.setVisibility(android.view.View.VISIBLE);}}else if(request==42){startedStream=false;retryOwnStream=result!=RESULT_OK;if(retryOwnStream)keepTunnelForRetry();else worker.execute(this::disconnectTunnel);feedback.idle(result==RESULT_OK?LocalText.t("远控已结束"):LocalText.t("串流已断开"),result==RESULT_OK?LocalText.t("电脑已按设置恢复显示，本轮远控已结束。"):LocalText.t("可返回主界面检查电脑状态。若未结束整轮远控，重连窗口仍会保留。"));retry.setVisibility(android.view.View.VISIBLE);}}
    @Override public void onDestroy(){cancelled=true;lifecycle.removeCallbacks(idleTunnelExpiry);if(!startedStream){worker.execute(this::disconnectTunnel);}worker.shutdown();super.onDestroy();}
}
