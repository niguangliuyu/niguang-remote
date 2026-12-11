package cn.niguang.launcher;
import static org.junit.Assert.*;
import android.content.Context;
import com.limelight.binding.crypto.AndroidCryptoProvider;
import java.nio.charset.StandardCharsets;
import java.security.Signature;
import java.security.cert.X509Certificate;
import okhttp3.HttpUrl;
import okhttp3.OkHttpClient;
import okio.Buffer;
import org.junit.Test;
import org.junit.runner.RunWith;
import org.robolectric.RobolectricTestRunner;
import org.robolectric.RuntimeEnvironment;
import org.robolectric.annotation.Config;

@RunWith(RobolectricTestRunner.class) @Config(sdk=28)
public class SecurityDependencyTest {
 @Test public void pairingIdentityGeneratesAndReloadsAfterCryptoUpgrade() throws Exception {
  Context c=RuntimeEnvironment.getApplication();new java.io.File(c.getFilesDir(),"client.crt").delete();new java.io.File(c.getFilesDir(),"client.key").delete();
  AndroidCryptoProvider first=new AndroidCryptoProvider(c);X509Certificate cert=first.getClientCertificate();assertNotNull(cert);cert.verify(cert.getPublicKey());
  byte[] challenge="isolated-pairing-challenge".getBytes(StandardCharsets.UTF_8);Signature signature=Signature.getInstance("SHA256withRSA");signature.initSign(first.getClientPrivateKey());signature.update(challenge);byte[] signed=signature.sign();
  AndroidCryptoProvider reloaded=new AndroidCryptoProvider(c);assertArrayEquals(cert.getEncoded(),reloaded.getClientCertificate().getEncoded());signature.initVerify(reloaded.getClientCertificate());signature.update(challenge);assertTrue(signature.verify(signed));
 }
 @Test public void httpAndBufferApisRemainCompatibleWithoutNetwork() throws Exception {
  OkHttpClient client=new OkHttpClient.Builder().followRedirects(false).build();assertFalse(client.followRedirects());assertEquals("/serverinfo",HttpUrl.get("https://127.0.0.1:47984/serverinfo").encodedPath());
  Buffer b=new Buffer();b.writeUtf8("remote-control");assertEquals("remote-control",b.readUtf8());
 }
}
