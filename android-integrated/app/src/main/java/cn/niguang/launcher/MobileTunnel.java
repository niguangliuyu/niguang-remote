package cn.niguang.launcher;
import android.content.Context;
import com.wireguard.android.backend.GoBackend;
import com.wireguard.android.backend.Tunnel;
import com.wireguard.config.Config;
import com.wireguard.crypto.KeyPair;
import java.io.ByteArrayInputStream;
import java.nio.charset.StandardCharsets;
import org.json.JSONObject;
final class MobileTunnel {
    private static GoBackend backend;private static final MobileTunnelOwnership ownership=new MobileTunnelOwnership();
    private static final Tunnel tunnel=new Tunnel(){public String getName(){return "niguang-mobile";}public void onStateChange(Tunnel.State state){}};
    static synchronized void connect(Context context) throws Exception {
        if(backend==null)backend=new GoBackend(context.getApplicationContext());
        if(backend.getState(tunnel)==Tunnel.State.UP)return;
        String saved=MobileSecrets.read(context,"mobile-vpn-key");KeyPair pair=saved.isEmpty()?new KeyPair():new KeyPair(com.wireguard.crypto.Key.fromBase64(saved));
        if(saved.isEmpty())MobileSecrets.write(context,"mobile-vpn-key",pair.getPrivateKey().toBase64());
        JSONObject peer=MobileRelay.request(context,"/phone/vpn",new JSONObject().put("PublicKey",pair.getPublicKey().toBase64()));
        DeploymentConfig deployment=MobileDeployment.load(context);MobileVpnConfig.validate(peer,deployment);
        String config="[Interface]\nPrivateKey = "+pair.getPrivateKey().toBase64()+"\nAddress = "+peer.getString("Address")+"\nMTU = 1440\n[Peer]\nPublicKey = "+peer.getString("ServerPublicKey")+"\nEndpoint = "+deployment.tunnelEndpoint+"\nAllowedIPs = "+deployment.pcHost+"/32\nPersistentKeepalive = 25\n";
        backend.setState(tunnel,Tunnel.State.UP,Config.parse(new ByteArrayInputStream(config.getBytes(StandardCharsets.UTF_8))));
    }
    static synchronized long acquire(Context context)throws Exception{boolean wasUp=active();try{connect(context);return ownership.claim();}catch(Exception error){if(!wasUp)disconnect();throw error;}}
    static synchronized void disconnect(long lease){if(ownership.release(lease))disconnect();}
    static synchronized void disconnect(){ownership.invalidate();if(backend!=null)try{backend.setState(tunnel,Tunnel.State.DOWN,null);}catch(Exception ignored){}}
    static synchronized boolean active()throws Exception{return backend!=null&&backend.getState(tunnel)==Tunnel.State.UP;}
}
