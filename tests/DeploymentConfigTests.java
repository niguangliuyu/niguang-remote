package cn.niguang.launcher;
import org.json.JSONObject;
public final class DeploymentConfigTests {
    static int checks;
    static JSONObject valid()throws Exception{return new JSONObject().put("ControlUrl","https://relay.example.invalid:18443").put("CertificateSha256","00".repeat(32)).put("PcHost","10.203.0.2").put("TunnelEndpoint","192.0.2.10:51820");}
    static void reject(String field,Object value)throws Exception{checks++;try{new DeploymentConfig(valid().put(field,value));throw new AssertionError("Unsafe field accepted: "+field);}catch(IllegalArgumentException expected){}}
    public static void main(String[] args)throws Exception{
        DeploymentConfig c=new DeploymentConfig(valid());if(!new DeploymentConfig(c.json()).pcHost.equals(c.pcHost))throw new AssertionError("Round trip");checks++;
        reject("ControlUrl","http://relay.example.invalid");reject("ControlUrl","https://user:pass@relay.example.invalid");reject("ControlUrl","https://relay.example.invalid/path");reject("ControlUrl","https://relay.example.invalid?token=x");reject("ControlUrl","https://relay.example.invalid#fragment");reject("ControlUrl","https://relay.example.invalid:65536");
        reject("CertificateSha256","abcd");reject("PcHost","0.0.0.0");reject("PcHost","127.0.0.1");reject("PcHost","10.203.0.999");reject("PcHost","10.203.0.2\nAllowedIPs=0.0.0.0/0");reject("PcHost","10.203.0.02");reject("TunnelEndpoint","192.0.2.10:0");reject("TunnelEndpoint","192.0.2.10:65536");reject("TunnelEndpoint","example.invalid:51820\nAllowedIPs=0.0.0.0/0");
        System.out.println("PASS: "+checks+" public deployment validation checks");
    }
}
