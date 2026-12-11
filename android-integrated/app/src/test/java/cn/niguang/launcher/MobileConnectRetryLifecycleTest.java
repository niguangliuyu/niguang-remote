package cn.niguang.launcher;
import android.app.Activity;import android.app.Application;import org.junit.Test;import org.junit.runner.RunWith;import org.robolectric.Robolectric;import org.robolectric.RobolectricTestRunner;import org.robolectric.annotation.Config;import org.robolectric.annotation.LooperMode;import java.lang.reflect.Field;import java.util.concurrent.ExecutorService;import java.util.concurrent.TimeUnit;import java.util.concurrent.atomic.AtomicLong;import static org.junit.Assert.*;
/** Activity result and cleanup only. No stream, emulator, VPN backend or network. */
@RunWith(RobolectricTestRunner.class) @Config(sdk=34,application=Application.class) @LooperMode(LooperMode.Mode.PAUSED)
public class MobileConnectRetryLifecycleTest {
 private Object field(Object owner,String name)throws Exception{Field f=owner.getClass().getDeclaredField(name);f.setAccessible(true);return f.get(owner);}
 private MobileTunnelOwnership ownership()throws Exception{Field f=MobileTunnel.class.getDeclaredField("ownership");f.setAccessible(true);return (MobileTunnelOwnership)f.get(null);}
 @Test public void abnormalReturnKeepsTheRouteUntilTheUserLeavesTheRetryPage()throws Exception{
  MobileConnectActivity activity=Robolectric.buildActivity(MobileConnectActivity.class).create().get();MobileTunnelOwnership ownership=ownership();long token=ownership.claim();((AtomicLong)field(activity,"tunnelLease")).set(token);
  try{activity.onActivityResult(42,Activity.RESULT_CANCELED,null);assertTrue((Boolean)field(activity,"retryOwnStream"));assertEquals(token,((AtomicLong)field(activity,"tunnelLease")).get());}
  finally{activity.onDestroy();((ExecutorService)field(activity,"worker")).awaitTermination(2,TimeUnit.SECONDS);}
  assertEquals(0,((AtomicLong)field(activity,"tunnelLease")).get());assertFalse(ownership.release(token));
 }
 @Test public void confirmedEndStillReleasesTheTunnel()throws Exception{
  MobileConnectActivity activity=Robolectric.buildActivity(MobileConnectActivity.class).create().get();long token=ownership().claim();((AtomicLong)field(activity,"tunnelLease")).set(token);activity.onActivityResult(42,Activity.RESULT_OK,null);activity.onDestroy();assertTrue(((ExecutorService)field(activity,"worker")).awaitTermination(2,TimeUnit.SECONDS));assertFalse((Boolean)field(activity,"retryOwnStream"));assertEquals(0,((AtomicLong)field(activity,"tunnelLease")).get());
 }
 @Test public void unusedRetryRouteExpiresWithoutEndingThePcSession()throws Exception{
  MobileConnectActivity activity=Robolectric.buildActivity(MobileConnectActivity.class).create().get();long token=ownership().claim();((AtomicLong)field(activity,"tunnelLease")).set(token);activity.onActivityResult(42,Activity.RESULT_CANCELED,null);
  org.robolectric.Shadows.shadowOf(android.os.Looper.getMainLooper()).idleFor(java.time.Duration.ofSeconds(66));((ExecutorService)field(activity,"worker")).submit(()->{}).get(2,TimeUnit.SECONDS);assertEquals(0,((AtomicLong)field(activity,"tunnelLease")).get());activity.onDestroy();
 }
 @Test public void expiryCannotCloseAStreamAlreadyStartedAgain()throws Exception{
  MobileConnectActivity activity=Robolectric.buildActivity(MobileConnectActivity.class).create().get();long token=ownership().claim();((AtomicLong)field(activity,"tunnelLease")).set(token);activity.onActivityResult(42,Activity.RESULT_CANCELED,null);Field started=MobileConnectActivity.class.getDeclaredField("startedStream");started.setAccessible(true);started.setBoolean(activity,true);
  org.robolectric.Shadows.shadowOf(android.os.Looper.getMainLooper()).idleFor(java.time.Duration.ofSeconds(66));((ExecutorService)field(activity,"worker")).submit(()->{}).get(2,TimeUnit.SECONDS);assertEquals(token,((AtomicLong)field(activity,"tunnelLease")).get());started.setBoolean(activity,false);activity.onDestroy();
 }

}
