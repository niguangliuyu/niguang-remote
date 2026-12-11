package cn.niguang.launcher;
import android.os.Handler;
import android.os.Looper;
import org.json.JSONObject;
import java.util.UUID;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

final class RemoteControlClient {
    interface Listener{void status(JSONObject status,boolean online);void mixer(JSONObject mixer);void activity(boolean busy,boolean uncertain);void notice(String text);}
    private final Handler ui=new Handler(Looper.getMainLooper());private final ExecutorService reads=Executors.newSingleThreadExecutor(),actions=Executors.newSingleThreadExecutor();
    private final MobileApi.Transport api;private final Listener listener;private final MobileRequestState state=new MobileRequestState();
    private boolean active,closed,statusReading,mixerReading,pendingReading,soundVisible;private String pendingId;private int mixerOffset;private int interval=1000;
    RemoteControlClient(MobileApi.Transport api,Listener listener){this.api=api;this.listener=listener;}
    private final Runnable tick=new Runnable(){public void run(){if(active&&!closed){refresh();if(pendingId!=null)resolvePending();else if(soundVisible)refreshMixer();ui.postDelayed(this,interval);}}};
    void interval(int value){interval=Math.max(750,value);}
    void start(){if(closed)return;active=true;ui.removeCallbacks(tick);ui.post(tick);}
    void stop(){active=false;ui.removeCallbacks(tick);state.invalidate();}
    void close(){closed=true;stop();reads.shutdownNow();actions.shutdownNow();}
    boolean busy(){return state.busy()||state.uncertain();}
    void sound(boolean visible){soundVisible=visible;if(visible&&active)refreshMixer();}
    void page(int offset){mixerOffset=offset;refreshMixer();}
    void refresh(){if(closed||statusReading)return;statusReading=true;long captured=state.revision();reads.execute(()->{
        try{JSONObject result=api.request("/phone/status",null);ui.post(()->{statusReading=false;if(!closed&&active&&state.accepts(captured)){boolean online=result.optBoolean("Online");listener.status(result.optJSONObject("Status"),online);}});}
        catch(Exception e){ui.post(()->{statusReading=false;if(!closed&&active&&state.accepts(captured)){if(e instanceof MobileApi.Rejected&&((MobileApi.Rejected)e).code==401)listener.status(null,false);listener.notice(e.getMessage()==null?LocalText.t("状态暂未更新，保留当前显示。"):e.getMessage());}});}
    });}
    void switchValue(String key,boolean value){try{command(new JSONObject().put("Action","set_session_switch").put("Switch",key).put("Enabled",value));}catch(Exception e){listener.notice(e.getMessage());}}
    void volume(String key,Integer value,Boolean mute){try{JSONObject body=new JSONObject().put("Action","set_audio_mixer").put("MixerKey",key).put("MixerOffset",mixerOffset);if(value!=null)body.put("Volume",value);if(mute!=null)body.put("Muted",mute);command(body);}catch(Exception e){listener.notice(e.getMessage());}}
    void command(JSONObject body){if(closed||!state.begin()){listener.notice(LocalText.t("上一个操作仍在确认，请稍候。"));return;}listener.activity(true,false);
        String id=UUID.randomUUID().toString();try{body.put("RequestId",id);}catch(Exception e){state.complete();listener.activity(false,false);return;}
        actions.execute(()->{try{JSONObject reply=api.request("/phone/command",body);ui.post(()->handleReply(id,reply));}
            catch(MobileApi.Rejected e){ui.post(()->{if(closed)return;state.complete();listener.activity(false,false);listener.notice(e.getMessage());refresh();});}
            catch(Exception e){ui.post(()->{if(closed)return;pendingId=id;state.pending();listener.activity(false,true);listener.notice(LocalText.t("操作结果待确认，正在查询原请求；不会重复下发。"));resolvePending();});}
        });
    }
    private void handleReply(String id,JSONObject reply){if(closed)return;
        if(reply.optBoolean("Pending")){pendingId=id;state.pending();listener.activity(false,true);listener.notice(LocalText.t("后台正在处理，保留连接并等待结果。"));if(active)ui.postDelayed(this::resolvePending,1000);return;}
        pendingId=null;state.complete();JSONObject result=reply.optJSONObject("Result");if(result!=null){if(result.has("State"))listener.status(result,true);JSONObject mixer=result.optJSONObject("Mixer");if(mixer!=null)listener.mixer(mixer);listener.notice(result.optBoolean("Ok")?MobileMessages.read(result,"AudioMessage",LocalText.t("设置已同步。")):MobileMessages.read(result,"Message",LocalText.t("操作未完成。")));}else listener.notice(LocalText.t("回复不完整，请刷新状态确认。"));listener.activity(false,false);
    }
    private void resolvePending(){if(closed||pendingReading||pendingId==null)return;pendingReading=true;String id=pendingId;actions.execute(()->{try{JSONObject reply=api.request("/phone/result?id="+id,null);ui.post(()->{pendingReading=false;if(!closed&&id.equals(pendingId))handleReply(id,reply);});}catch(Exception e){ui.post(()->{pendingReading=false;if(!closed)listener.notice(LocalText.t("结果尚未确认，请保持联网；不会自动重复操作。"));});}});}
    void refreshMixer(){if(closed||!active||mixerReading||busy())return;mixerReading=true;long captured=state.revision();int offset=mixerOffset;actions.execute(()->{try{
        JSONObject body=new JSONObject().put("Action","get_audio_mixer").put("RequestId",UUID.randomUUID().toString()).put("MixerOffset",offset);JSONObject reply=api.request("/phone/command",body);
        for(int i=0;reply.optBoolean("Pending")&&i<12;i++){Thread.sleep(800);reply=api.request("/phone/result?id="+body.getString("RequestId"),null);}
        final JSONObject response=reply;ui.post(()->{mixerReading=false;if(closed||!active||!state.accepts(captured)||offset!=mixerOffset)return;JSONObject result=response.optJSONObject("Result");if(result!=null&&result.optBoolean("Ok")&&result.optJSONObject("Mixer")!=null)listener.mixer(result.optJSONObject("Mixer"));else if(result!=null)listener.notice(MobileMessages.read(result,"Message",LocalText.t("音量列表暂不可用。")));});
    }catch(Exception e){ui.post(()->{mixerReading=false;if(!closed&&active&&state.accepts(captured))listener.notice(LocalText.t("音量列表暂未更新，保留已有音量。"));});}});}
}
