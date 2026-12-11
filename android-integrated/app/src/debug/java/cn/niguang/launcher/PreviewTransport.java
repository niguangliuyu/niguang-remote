package cn.niguang.launcher;
import org.json.*;
final class PreviewTransport implements MobileApi.Transport {
 final JSONObject status;final JSONArray apps=new JSONArray();int master=72;boolean masterMuted;
 PreviewTransport(){try{status=new JSONObject().put("Ok",true).put("State","connected").put("BlackScreenOnRemote",true).put("LockOnEnd",true).put("MuteHostOnRemote",true).put("MuteAfterRemote",false).put("HostEdition","foundation").put("Profile","balanced");String[] names={"波点音乐","浏览器","系统声音","视频播放器"};for(int i=0;i<38;i++)apps.put(new JSONObject().put("Key",String.format("%064x",i+1)).put("Name",i<4?names[i]:"应用 "+(i+1)).put("Volume",i==0?80:i==1?50:40).put("Muted",false));}catch(Exception e){throw new RuntimeException(e);}}
 JSONObject mixer(int offset)throws Exception{JSONArray page=new JSONArray();for(int i=offset;i<Math.min(offset+24,apps.length());i++)page.put(apps.getJSONObject(i));return new JSONObject().put("DeviceName","Steam Streaming Speakers").put("Master",new JSONObject().put("Key",String.format("%064x",999)).put("Name","当前设备音量").put("Volume",master).put("Muted",masterMuted)).put("Apps",page).put("Offset",offset).put("TotalApps",apps.length());}
 public synchronized JSONObject request(String path,JSONObject body)throws Exception{
  if(path.equals("/phone/status")){Thread.sleep(1800);return new JSONObject().put("Online",true).put("Status",new JSONObject(status.toString()));}
  if(path.equals("/phone/command")){String action=body.getString("Action");if(action.equals("set_session_switch")){String key=body.getString("Switch");status.put(key.equals("black")?"BlackScreenOnRemote":key.equals("lock")?"LockOnEnd":key.equals("mute_host")?"MuteHostOnRemote":"MuteAfterRemote",body.getBoolean("Enabled"));}
   if(action.equals("set_audio_mixer")){String key=body.getString("MixerKey");if(key.equals(String.format("%064x",999))){if(body.has("Volume"))master=body.getInt("Volume");if(body.has("Muted"))masterMuted=body.getBoolean("Muted");}else for(int i=0;i<apps.length();i++)if(apps.getJSONObject(i).getString("Key").equals(key)){if(body.has("Volume"))apps.getJSONObject(i).put("Volume",body.getInt("Volume"));if(body.has("Muted"))apps.getJSONObject(i).put("Muted",body.getBoolean("Muted"));}}
   JSONObject reply=new JSONObject(status.toString());if(action.equals("get_audio_mixer")||action.equals("set_audio_mixer"))reply.put("Mixer",mixer(body.optInt("MixerOffset")));return new JSONObject().put("Pending",false).put("Result",reply);
  }throw new Exception("Preview only");
 }
}
