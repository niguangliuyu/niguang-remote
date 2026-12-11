// SPDX-License-Identifier: GPL-3.0-or-later
package cn.niguang.launcher;

import android.content.Context;import android.content.SharedPreferences;import org.json.*;import java.util.*;

/** Local-only settings. Built-in names remain translatable; custom names remain verbatim. */
final class PcKeyboardPreferences {
    static final int MAX_SHORTCUTS=64;
    static final class Shortcut {
        final String id,builtin,name,key;final int modifiers;
        Shortcut(String id,String builtin,String name,String key,int modifiers){
            if(id==null||!id.matches("[a-zA-Z0-9_-]{1,64}")||name!=null&&(name.trim().isEmpty()||name.length()>48)||PcKeys.get(key).modifier!=0||(modifiers&~15)!=0)throw new IllegalArgumentException("Invalid shortcut");
            this.id=id;this.builtin=builtin;this.name=name;this.key=key;this.modifiers=modifiers;
        }
        String title(){if(name!=null)return name;String source=source(builtin);return LocalText.t(source==null?"快捷键":source);}
        String chord(){return PcKeys.chord(modifiers,key);}
    }
    private static String source(String id){if(id==null)return null;switch(id){case "copy":return "复制";case "paste":return "粘贴";case "select_all":return "全选";case "undo":return "撤销";case "switch_windows":return "切换窗口";default:return null;}}
    private final SharedPreferences prefs;
    PcKeyboardPreferences(Context c){prefs=c.getSharedPreferences("mobile-stream",Context.MODE_PRIVATE);}
    boolean computer(){return prefs.getBoolean("pc-keyboard-selected",false);}void computer(boolean enabled){prefs.edit().putBoolean("pc-keyboard-selected",enabled).apply();}
    boolean floating(){return prefs.getBoolean("pc-keyboard-floating",false);}void floating(boolean enabled){prefs.edit().putBoolean("pc-keyboard-floating",enabled).apply();}
    float fraction(String key,float fallback){float v=prefs.getFloat("pc-keyboard-"+key,fallback);return Float.isNaN(v)||Float.isInfinite(v)?fallback:v;}
    void bounds(float x,float y,float width,float height){prefs.edit().putFloat("pc-keyboard-x",x).putFloat("pc-keyboard-y",y).putFloat("pc-keyboard-width",width).putFloat("pc-keyboard-height",height).apply();}
    static List<Shortcut> defaults(){return Arrays.asList(new Shortcut("copy","copy",null,"C",PcKeys.CTRL),new Shortcut("paste","paste",null,"V",PcKeys.CTRL),new Shortcut("select_all","select_all",null,"A",PcKeys.CTRL),new Shortcut("undo","undo",null,"Z",PcKeys.CTRL),new Shortcut("switch_windows","switch_windows",null,"TAB",PcKeys.ALT));}
    List<Shortcut> shortcuts(){String value=prefs.getString("pc-keyboard-shortcuts",null);if(value==null)return new ArrayList<>(defaults());try{JSONArray data=new JSONArray(value);if(data.length()>MAX_SHORTCUTS)throw new IllegalArgumentException();ArrayList<Shortcut> list=new ArrayList<>();HashSet<String> seen=new HashSet<>();for(int i=0;i<data.length();i++){JSONObject item=data.getJSONObject(i);String id=item.getString("id"),builtin=item.optString("builtin","");if(!seen.add(id)||!builtin.isEmpty()&&source(builtin)==null)throw new IllegalArgumentException();list.add(new Shortcut(id,builtin.isEmpty()?null:builtin,item.isNull("name")?null:item.getString("name"),item.getString("key"),item.getInt("modifiers")));}return list;}catch(Exception bad){return new ArrayList<>(defaults());}}
    void save(List<Shortcut> list){if(list.size()>MAX_SHORTCUTS)throw new IllegalArgumentException("Too many shortcuts");try{JSONArray values=new JSONArray();Set<String> seen=new HashSet<>();for(Shortcut s:list){if(!seen.add(s.id))throw new IllegalArgumentException("Duplicate shortcut");values.put(new JSONObject().put("id",s.id).put("builtin",s.builtin==null?"":s.builtin).put("name",s.name==null?JSONObject.NULL:s.name).put("key",s.key).put("modifiers",s.modifiers));}prefs.edit().putString("pc-keyboard-shortcuts",values.toString()).apply();}catch(JSONException error){throw new IllegalArgumentException(error);}}
    static Shortcut custom(String id,String name,String key,int mods){return new Shortcut(id==null?UUID.randomUUID().toString():id,null,name.trim(),key,mods);}
}
