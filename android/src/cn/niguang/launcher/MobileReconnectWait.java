package cn.niguang.launcher;
import org.json.JSONObject;
/** Read-only settling wait for this page's previous stream. Never takes over a stream. */
final class MobileReconnectWait {
 interface Reader{JSONObject read()throws Exception;}
 interface Delay{void pause(long millis)throws Exception;}
 interface Clock{long now();}
 interface Cancel{boolean cancelled();}
 static final class Busy extends Exception{}
 static final class Settling extends Exception{}
 static JSONObject resolve(JSONObject status,boolean ownPreviousStream,Reader reader,Delay delay,Clock clock,Cancel cancel)throws Exception{
  if(!status.optString("State").equals("connected"))return status;
  if(!ownPreviousStream)throw new Busy();
  long deadline=clock.now()+12000;
  while(status.optString("State").equals("connected")){
   if(cancel.cancelled())throw new InterruptedException();
   if(clock.now()>=deadline)throw new Settling();
   delay.pause(Math.min(400,deadline-clock.now()));status=reader.read();
  }
  return status;
 }
}
