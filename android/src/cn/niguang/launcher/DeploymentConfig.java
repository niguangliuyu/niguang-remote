package cn.niguang.launcher;
import java.net.URI;
import org.json.JSONObject;
/** Value validation only. Initial release deliberately supports IPv4 deployments. */
final class DeploymentConfig {
    final String controlUrl,certificateSha256,pcHost,tunnelEndpoint;
    DeploymentConfig(JSONObject data)throws Exception{
        controlUrl=data.getString("ControlUrl").trim().replaceAll("/+$","");
        URI uri=new URI(controlUrl);
        if(!"https".equals(uri.getScheme())||uri.getHost()==null||uri.getUserInfo()!=null||uri.getRawQuery()!=null||uri.getRawFragment()!=null||!uri.getPath().isEmpty()||uri.getPort()==0||uri.getPort()>65535)throw new IllegalArgumentException("Invalid HTTPS control URL");
        certificateSha256=data.getString("CertificateSha256").toLowerCase(java.util.Locale.ROOT);
        if(!certificateSha256.matches("[a-f0-9]{64}"))throw new IllegalArgumentException("Expected SHA-256 of the relay leaf certificate");
        pcHost=data.getString("PcHost");
        if(!ipv4(pcHost))throw new IllegalArgumentException("Expected an IPv4 PC tunnel address");
        tunnelEndpoint=data.getString("TunnelEndpoint");
        if(!tunnelEndpoint.matches("[A-Za-z0-9.-]+:[0-9]{1,5}"))throw new IllegalArgumentException("Invalid WireGuard endpoint");
        int port=Integer.parseInt(tunnelEndpoint.substring(tunnelEndpoint.lastIndexOf(':')+1));
        if(port<1||port>65535)throw new IllegalArgumentException("Invalid WireGuard port");
    }
    static boolean ipv4(String value){
        if(value==null||!value.matches("[0-9]{1,3}(\\.[0-9]{1,3}){3}"))return false;
        String[] parts=value.split("\\.");for(String part:parts)if(Integer.parseInt(part)>255||part.length()>1&&part.charAt(0)=='0')return false;
        int first=Integer.parseInt(parts[0]);return first>0&&first<224&&first!=127;
    }
    JSONObject json()throws Exception{return new JSONObject().put("ControlUrl",controlUrl).put("CertificateSha256",certificateSha256).put("PcHost",pcHost).put("TunnelEndpoint",tunnelEndpoint);}
}
