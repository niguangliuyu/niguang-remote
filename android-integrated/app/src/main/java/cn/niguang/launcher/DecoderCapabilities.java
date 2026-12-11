package cn.niguang.launcher;
import android.media.MediaCodecInfo;import android.media.MediaCodecList;import android.os.Build;import java.util.*;
/** Read codec declarations once; never opens a codec or starts playback. */
final class DecoderCapabilities implements MobileDisplay.Decoder {
    private final List<MediaCodecInfo.VideoCapabilities> avc=new ArrayList<>(),hevc=new ArrayList<>();private final Map<String,Integer> cache=new HashMap<>();
    DecoderCapabilities(){try{for(MediaCodecInfo codec:new MediaCodecList(MediaCodecList.REGULAR_CODECS).getCodecInfos()){
        if(codec.isEncoder())continue;String name=codec.getName().toLowerCase(Locale.ROOT);boolean hardware=Build.VERSION.SDK_INT>=29?codec.isHardwareAccelerated()&&!codec.isSoftwareOnly():!(name.startsWith("omx.google.")||name.startsWith("c2.android.")||name.contains("ffmpeg")||name.contains(".sw."));if(!hardware)continue;
        for(String type:codec.getSupportedTypes())if(type.equalsIgnoreCase("video/avc")||type.equalsIgnoreCase("video/hevc"))try{MediaCodecInfo.VideoCapabilities value=codec.getCapabilitiesForType(type).getVideoCapabilities();if(value!=null)(type.equalsIgnoreCase("video/avc")?avc:hevc).add(value);}catch(RuntimeException ignored){}
    }}catch(RuntimeException ignored){}}
    private boolean supports(List<MediaCodecInfo.VideoCapabilities> values,int w,int h){for(MediaCodecInfo.VideoCapabilities c:values)try{if(w%c.getWidthAlignment()==0&&h%c.getHeightAlignment()==0&&c.areSizeAndRateSupported(w,h,30))return true;}catch(RuntimeException ignored){}return false;}
    public int formats(int w,int h){String key=w+"x"+h;Integer result=cache.get(key);if(result==null){result=(supports(avc,w,h)?1:0)|(supports(hevc,w,h)?2:0);cache.put(key,result);}return result;}
}
