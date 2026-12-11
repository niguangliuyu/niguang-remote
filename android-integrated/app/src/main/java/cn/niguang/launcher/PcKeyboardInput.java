// SPDX-License-Identifier: GPL-3.0-or-later
package cn.niguang.launcher;

import java.util.*;

/** Balanced key delivery, one-shot modifiers and safe cleanup, independent of UI/transport. */
final class PcKeyboardInput {
    interface Output {void key(short code,boolean down,byte modifiers);}
    private final Output output;private final LinkedHashMap<String,PcKeys.Key> held=new LinkedHashMap<>();
    PcKeyboardInput(Output output){this.output=output;}
    int modifiers(){int mask=0;for(PcKeys.Key key:held.values())mask|=key.modifier;return mask;}
    boolean held(String id){return held.containsKey(id);}int heldCount(){return held.size();}
    private void emit(PcKeys.Key key,boolean down){output.key((short)(0x8000|key.vk),down,(byte)modifiers());}
    void down(String id){PcKeys.Key key=PcKeys.get(id);if(key.modifier!=0){if(held(id))upRaw(key);else downRaw(key);}else if(!held(id))downRaw(key);}
    private void downRaw(PcKeys.Key key){held.put(key.id,key);try{emit(key,true);}catch(RuntimeException error){releaseAll();throw error;}}
    private void upRaw(PcKeys.Key key){held.remove(key.id);emit(key,false);}
    void up(String id){PcKeys.Key key=PcKeys.get(id);if(key.modifier!=0)return;try{if(held(id))upRaw(key);}finally{if(!hasNormalKey())releaseModifiers();}}
    void repeat(String id){PcKeys.Key key=PcKeys.get(id);if(key.modifier==0&&held(id))emit(key,true);}
    private boolean hasNormalKey(){for(PcKeys.Key key:held.values())if(key.modifier==0)return true;return false;}
    private void releaseModifiers(){for(PcKeys.Key key:reverse())if(key.modifier!=0)try{upRaw(key);}catch(RuntimeException ignored){}}
    private List<PcKeys.Key> reverse(){ArrayList<PcKeys.Key> list=new ArrayList<>(held.values());Collections.reverse(list);return list;}
    void releaseAll(){for(PcKeys.Key key:reverse())try{upRaw(key);}catch(RuntimeException ignored){}held.clear();}
    void chord(int mods,String id){PcKeys.Key key=PcKeys.get(id);if((mods&~15)!=0||key.modifier!=0)throw new IllegalArgumentException("Invalid shortcut");releaseAll();try{for(String modifier:new String[]{"LCTRL","LSHIFT","LALT","LWIN"}){PcKeys.Key k=PcKeys.get(modifier);if((mods&k.modifier)!=0)downRaw(k);}downRaw(key);upRaw(key);}finally{releaseAll();}}
}
