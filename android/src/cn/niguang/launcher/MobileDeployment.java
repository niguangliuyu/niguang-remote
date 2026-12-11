package cn.niguang.launcher;
import android.content.Context;
import org.json.JSONObject;
/** Blank on install. Imported identity stays in app-private storage. */
final class MobileDeployment {
    static DeploymentConfig load(Context c)throws Exception{
        String json=c.getSharedPreferences("deployment",0).getString("json","");
        if(json.isEmpty())throw new java.io.IOException("请先导入自建部署配置。 / Import your own deployment first.");
        return new DeploymentConfig(new JSONObject(json));
    }
    static void save(Context c,DeploymentConfig config)throws Exception{
        if(MobileTunnel.active())throw new java.io.IOException("End streaming before importing a deployment");
        // A new relay must never receive the previous deployment's pair token.
        if(!c.getSharedPreferences("deployment",0).getString("json","").equals(config.json().toString())){
            c.getSharedPreferences("connection",0).edit().clear().commit();
            c.getSharedPreferences("mobile-stream",0).edit().clear().commit();
        }
        if(!c.getSharedPreferences("deployment",0).edit().putString("json",config.json().toString()).commit())throw new java.io.IOException("Cannot save deployment");
    }
}
