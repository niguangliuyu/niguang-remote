package cn.niguang.launcher;
import org.json.JSONObject;
public final class MobileVpnConfigTests {
    static final DeploymentConfig CONFIG;static {try{CONFIG=new DeploymentConfig(new JSONObject().put("ControlUrl","https://relay.example.invalid:18443").put("CertificateSha256","00".repeat(32)).put("PcHost","10.203.0.2").put("TunnelEndpoint","192.0.2.10:51820"));}catch(Exception e){throw new RuntimeException(e);}}
    static final String BASE="{\"Address\":\"10.203.0.4/32\",\"Endpoint\":\"192.0.2.10:51820\",\"AllowedIPs\":[\"10.203.0.2/32\"],\"MTU\":1440}";
    static void reject(String input) throws Exception {boolean rejected=false;try{MobileVpnConfig.validate(new JSONObject(input),CONFIG);}catch(Exception e){rejected=true;}if(!rejected)throw new AssertionError("Unsafe VPN configuration accepted");}
    public static void main(String[] args) throws Exception {
        JSONObject plain=new JSONObject(BASE);String serialized=plain.getJSONArray("AllowedIPs").toString();
        if(serialized.equals("[\"10.203.0.2/32\"]"))throw new AssertionError("Regression harness must use Android JSON slash escaping");
        MobileVpnConfig.validate(plain,CONFIG);MobileVpnConfig.validate(new JSONObject(BASE.replace("/","\\/")),CONFIG);
        MobileVpnConfig.validate(new JSONObject(BASE.replace("10.203.0.4/32","10.203.0.11/32")),CONFIG);
        reject(BASE.replace("10.203.0.2/32","0.0.0.0/0"));reject(BASE.replace("[\"10.203.0.2/32\"]","[\"10.203.0.2/32\",\"0.0.0.0/0\"]"));
        reject(BASE.replace("10.203.0.4/32","10.203.0.2/32"));reject(BASE.replace("1440","1380"));reject(BASE.replace("192.0.2.10","127.0.0.1"));
        System.out.println("PASS: reproduced Android slash-escaping mismatch; parsed-value validation accepts equivalent JSON and rejects unsafe routes, endpoint, MTU and address");
    }
}
