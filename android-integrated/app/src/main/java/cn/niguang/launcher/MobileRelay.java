package cn.niguang.launcher;
import android.content.Context;
import java.io.*;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import java.util.UUID;
import javax.net.ssl.HttpsURLConnection;
import org.json.JSONObject;
final class MobileRelay {
    static JSONObject request(Context context,String path,JSONObject body) throws Exception {
        return MobileApi.request(context,path,body,true);
    }
    static JSONObject activate(Context context,MobileDisplay display) throws Exception {
        JSONObject body=new JSONObject().put("Action",display.adaptive?"activate_adaptive":"activate_mobile").put("MobileWidth",display.width).put("MobileHeight",display.height).put("RequestId",UUID.randomUUID().toString());JSONObject reply=request(context,"/phone/command",body);
        for(int i=0;reply.optBoolean("Pending")&&i<40;i++){Thread.sleep(1000);reply=request(context,"/phone/result?id="+body.getString("RequestId"),null);}
        if(reply.optBoolean("Pending"))throw new IOException("电脑仍在启动，请返回主界面检查状态后重试。");
        JSONObject status=reply.getJSONObject("Result");if(!status.optBoolean("Ok"))throw new IOException(status.optString("Message","电脑启动失败。"));return status;
    }
    static JSONObject displayOptions(Context context)throws Exception{String id=UUID.randomUUID().toString();JSONObject reply=request(context,"/phone/command",new JSONObject().put("Action","get_display_options").put("RequestId",id));for(int i=0;reply.optBoolean("Pending")&&i<10;i++){Thread.sleep(500);reply=request(context,"/phone/result?id="+id,null);}if(reply.optBoolean("Pending"))throw new IOException("适配尚未确认，请返回检查电脑状态。");JSONObject result=reply.optJSONObject("Result"),options=result==null?null:result.optJSONObject("AdaptiveDisplay");if(result==null||!result.optBoolean("Ok")||options==null||options.optInt("Version")!=1)throw new IOException("电脑尚未支持自动适配，请更新电脑端或使用兼容模式。");return options;}
}
