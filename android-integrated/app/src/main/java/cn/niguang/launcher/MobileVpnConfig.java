package cn.niguang.launcher;
import org.json.JSONArray;
import org.json.JSONObject;
/** Validate parsed values, never the JSON serialization's escaping choices. */
final class MobileVpnConfig {
    static void validate(JSONObject peer,DeploymentConfig config) throws Exception {
        String address=peer.getString("Address");
        if(!address.endsWith("/32")||!DeploymentConfig.ipv4(address.substring(0,address.length()-3))||address.equals(config.pcHost+"/32"))throw new IllegalStateException("Invalid phone tunnel address");
        if(peer.getInt("MTU")!=1440)throw new IllegalStateException("手机隧道 MTU 与稳定配置不一致。");
        if(!peer.getString("Endpoint").equals(config.tunnelEndpoint))throw new IllegalStateException("服务器隧道端点不匹配。");
        JSONArray routes=peer.getJSONArray("AllowedIPs");
        if(routes.length()!=1 || !(routes.get(0) instanceof String) || !(config.pcHost+"/32").equals(routes.getString(0)))throw new IllegalStateException("手机隧道路由与电脑远控地址不匹配。");
    }
}
