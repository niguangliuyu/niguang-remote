package cn.niguang.launcher;
public final class PreviewActivity extends MainActivity {
 @Override protected boolean preview(){return true;}
 @Override protected MobileApi.Transport transport(){PreviewTransport t=new PreviewTransport();if(getIntent().getBooleanExtra("reference",false))try{while(t.apps.length()>3)t.apps.remove(t.apps.length()-1);t.apps.getJSONObject(2).put("Volume",100);t.status.put("BlackScreenOnRemote",false).put("LockOnEnd",false);}catch(Exception ignored){}try{t.status.put("AudioMessage",getIntent().getBooleanExtra("notice",false)?"音频提示测试，不应遮挡按钮。":org.json.JSONObject.NULL);}catch(Exception ignored){}if(getIntent().getBooleanExtra("idle",false))try{t.status.put("State","idle");}catch(Exception ignored){}return t;}
}
