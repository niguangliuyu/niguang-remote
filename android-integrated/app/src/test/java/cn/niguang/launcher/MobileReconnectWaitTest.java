package cn.niguang.launcher;
import android.app.Application;import org.json.JSONObject;import org.junit.Test;import org.junit.runner.RunWith;import org.robolectric.RobolectricTestRunner;import org.robolectric.annotation.Config;import java.util.concurrent.atomic.AtomicLong;import java.util.concurrent.atomic.AtomicInteger;import static org.junit.Assert.*;
@RunWith(RobolectricTestRunner.class) @Config(sdk=34,application=Application.class)
public class MobileReconnectWaitTest {
 private JSONObject state(String name)throws Exception{return new JSONObject().put("State",name).put("StreamWidth",1280).put("StreamHeight",608);}
 @Test public void ownRetryWaitsForDisconnectAndKeepsNegotiatedGeometry()throws Exception{
  AtomicLong now=new AtomicLong();AtomicInteger reads=new AtomicInteger();JSONObject reconnect=state("reconnect");
  JSONObject result=MobileReconnectWait.resolve(state("connected"),true,()->reads.incrementAndGet()<3?state("connected"):reconnect,ms->now.addAndGet(ms),now::get,()->false);
  assertSame(reconnect,result);assertEquals(1280,result.getInt("StreamWidth"));assertEquals(608,result.getInt("StreamHeight"));assertEquals(3,reads.get());assertEquals(1200,now.get());
 }
 @Test public void freshConnectionCannotTakeOverAnActiveDevice()throws Exception{
  AtomicInteger reads=new AtomicInteger();try{MobileReconnectWait.resolve(state("connected"),false,()->{reads.incrementAndGet();return state("idle");},ms->{},()->0,()->false);fail();}catch(MobileReconnectWait.Busy expected){}assertEquals(0,reads.get());
 }
 @Test public void settlingIsBoundedAndCancellationDoesNotMutateAnything()throws Exception{
  AtomicLong now=new AtomicLong();try{MobileReconnectWait.resolve(state("connected"),true,()->state("connected"),ms->now.addAndGet(ms),now::get,()->false);fail();}catch(MobileReconnectWait.Settling expected){}assertEquals(12000,now.get());
  try{MobileReconnectWait.resolve(state("connected"),true,()->{throw new AssertionError("no read after cancel");},ms->{throw new AssertionError("no wait after cancel");},()->0,()->true);fail();}catch(InterruptedException expected){}
 }
 @Test public void existingReconnectAndReadyStatesReturnImmediately()throws Exception{
  for(String name:new String[]{"ready","reconnect","idle"}){JSONObject value=state(name);assertSame(value,MobileReconnectWait.resolve(value,true,()->{throw new AssertionError();},ms->{throw new AssertionError();},()->0,()->false));}
 }
 @Test public void staleTunnelCleanupCannotReleaseANewerActivityLease(){
  MobileTunnelOwnership leases=new MobileTunnelOwnership();long old=leases.claim(),fresh=leases.claim();assertFalse(leases.release(old));assertTrue(leases.release(fresh));assertFalse(leases.release(fresh));assertFalse(leases.release(0));long later=leases.claim();leases.invalidate();assertFalse(leases.release(later));
 }
}
