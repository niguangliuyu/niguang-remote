package cn.niguang.launcher;
import javax.net.ssl.*;
import java.security.MessageDigest;
import java.security.cert.*;
/** Exact imported leaf pin plus validity, with normal HTTPS hostname checks. */
final class RelayTrust {
    private static String cachedPin;private static SSLSocketFactory cachedFactory;
    static synchronized SSLSocketFactory sockets(String sha256)throws Exception{
        if(sha256==null||!sha256.matches("[a-fA-F0-9]{64}"))throw new CertificateException("Invalid relay certificate pin");
        String pin=sha256.toLowerCase(java.util.Locale.ROOT);if(pin.equals(cachedPin)&&cachedFactory!=null)return cachedFactory;
        X509TrustManager trust=new X509TrustManager(){
            public X509Certificate[] getAcceptedIssuers(){return new X509Certificate[0];}
            public void checkClientTrusted(X509Certificate[] c,String type)throws CertificateException{throw new CertificateException("Client certificates unsupported");}
            public void checkServerTrusted(X509Certificate[] c,String type)throws CertificateException{
                if(c==null||c.length==0)throw new CertificateException("Missing server certificate");
                c[0].checkValidity();try{
                    byte[] expected=new byte[32];for(int i=0;i<32;i++)expected[i]=(byte)Integer.parseInt(sha256.substring(i*2,i*2+2),16);
                    if(!MessageDigest.isEqual(expected,MessageDigest.getInstance("SHA-256").digest(c[0].getEncoded())))throw new CertificateException("Relay certificate pin mismatch");
                }catch(CertificateException e){throw e;}catch(Exception e){throw new CertificateException(e);}
            }
        };
        SSLContext ssl=SSLContext.getInstance("TLS");ssl.init(null,new TrustManager[]{trust},null);cachedFactory=ssl.getSocketFactory();cachedPin=pin;return cachedFactory;
    }
}
