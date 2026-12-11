package cn.niguang.launcher;
import android.content.Context;
import org.json.JSONObject;
import java.io.*;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import javax.net.ssl.HttpsURLConnection;

final class MobileApi {
    interface Transport {JSONObject request(String path,JSONObject body)throws Exception;}
    static final class Rejected extends IOException{final int code;Rejected(int code,String message){super(message);this.code=code;}}
    static Transport transport(Context context){Context app=context.getApplicationContext();return (path,body)->request(app,path,body,true);}
    static JSONObject request(Context context,String path,JSONObject body,boolean auth)throws Exception{
        long started=android.os.SystemClock.elapsedRealtime();DeploymentConfig config=MobileDeployment.load(context);
        HttpsURLConnection c=(HttpsURLConnection)new URL(config.controlUrl+path).openConnection();c.setSSLSocketFactory(RelayTrust.sockets(config.certificateSha256));c.setInstanceFollowRedirects(false);c.setConnectTimeout(8000);c.setReadTimeout(path.equals("/phone/status")?5000:35000);c.setRequestProperty("Accept","application/json");
        if(auth){String token=MobileSecrets.read(context,"token");if(token.isEmpty())throw new Rejected(401,"请先配对电脑。");c.setRequestProperty("Authorization","Bearer "+token);}
        try{if(body!=null){c.setRequestMethod("POST");c.setDoOutput(true);c.setRequestProperty("Content-Type","application/json; charset=utf-8");byte[] data=body.toString().getBytes(StandardCharsets.UTF_8);c.setFixedLengthStreamingMode(data.length);try(OutputStream out=c.getOutputStream()){out.write(data);}}
            int code=c.getResponseCode();InputStream input=code>=400?c.getErrorStream():c.getInputStream();if(input==null)throw new IOException("服务器未返回数据。");ByteArrayOutputStream bytes=new ByteArrayOutputStream();try(InputStream in=input){byte[] buffer=new byte[4096];int n;while((n=in.read(buffer))!=-1){bytes.write(buffer,0,n);if(bytes.size()>65536)throw new IOException("服务器响应过大。");}}
            JSONObject result=new JSONObject(bytes.toString("UTF-8"));if(code!=200)throw new Rejected(code,code==401?"配对凭证失效，请重新配对。":MobileMessages.read(result,"Message","请求未被接受。"));return result;
        }finally{c.disconnect();android.util.Log.i("NiguangControl","request="+(path.equals("/phone/status")?"status":path.startsWith("/phone/result")?"result":"command")+" elapsed_ms="+(android.os.SystemClock.elapsedRealtime()-started));}
    }
}
