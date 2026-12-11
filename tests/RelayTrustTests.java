package cn.niguang.launcher;
import javax.net.ssl.SSLSocketFactory;
public final class RelayTrustTests {
 public static void main(String[] args)throws Exception {
  String a="0123456789abcdef".repeat(4),b="fedcba9876543210".repeat(4);
  SSLSocketFactory first=RelayTrust.sockets(a);
  if(first!=RelayTrust.sockets(a.toUpperCase(java.util.Locale.ROOT)))throw new AssertionError("Same exact pin should reuse TLS context");
  if(first==RelayTrust.sockets(b))throw new AssertionError("Changed pin must use a fresh verifier");
  for(String bad:new String[]{"",a+"0","x".repeat(64)}){boolean rejected=false;try{RelayTrust.sockets(bad);}catch(java.security.cert.CertificateException expected){rejected=true;}if(!rejected)throw new AssertionError("Invalid pin accepted");}
  System.out.println("PASS: TLS factory reuse, pin rotation and invalid pin rejection; no sockets opened");
 }
}
