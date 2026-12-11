// SPDX-License-Identifier: GPL-3.0-or-later
package cn.niguang.launcher;

import java.util.*;

/** Stable Windows virtual-key identities. Labels never determine protocol data. */
final class PcKeys {
    static final int SHIFT=1,CTRL=2,ALT=4,WIN=8;
    static final class Key {
        final String id,legend,source;final int vk,modifier;final float x,units;final int row;
        Key(String id,String legend,String source,int vk,int modifier,int row,float x,float units){this.id=id;this.legend=legend;this.source=source;this.vk=vk;this.modifier=modifier;this.row=row;this.x=x;this.units=units;}
        String label(){String lang=LocalText.effective();return source==null||id.equals("PRINT")||id.equals("SCROLL")||id.equals("PAUSE")||id.equals("UP")||id.equals("DOWN")||id.equals("LEFT")||id.equals("RIGHT")||lang.startsWith("zh")||lang.equals("en")?legend:LocalText.t(source);}
        String description(){return source==null?legend:LocalText.t(source);}
    }
    static final List<Key> ALL;static final Map<String,Key> BY_ID;static final float UNITS=18.5f;
    static {
        ArrayList<Key> keys=new ArrayList<>();
        add(keys,"ESC","Esc","退出键",0x1B,0,0,0,1.25f);
        for(int i=1;i<=12;i++)add(keys,"F"+i,"F"+i,null,0x6F+i,0,0,2+(i-1)+(i>4?.35f:0)+(i>8?.35f:0),1);
        add(keys,"PRINT","PrtSc","打印屏幕",0x2C,0,0,15.5f,1);add(keys,"SCROLL","ScrLk","滚动锁定",0x91,0,0,16.5f,1);add(keys,"PAUSE","Pause","暂停键",0x13,0,0,17.5f,1);
        String[] ids={"GRAVE","1","2","3","4","5","6","7","8","9","0","MINUS","EQUAL"};String[] legends={"`","1","2","3","4","5","6","7","8","9","0","-","="};int[] codes={0xC0,0x31,0x32,0x33,0x34,0x35,0x36,0x37,0x38,0x39,0x30,0xBD,0xBB};
        for(int i=0;i<ids.length;i++)add(keys,ids[i],legends[i],null,codes[i],0,1,i,1);
        add(keys,"BACKSPACE","Backspace","退格键",0x08,0,1,13,2);
        nav(keys,1,new String[]{"INSERT","HOME","PAGEUP"},new String[]{"Ins","Home","PgUp"},new String[]{"插入键","行首键","上一页键"},new int[]{0x2D,0x24,0x21});
        add(keys,"TAB","Tab","制表键",0x09,0,2,0,1.5f);letters(keys,"QWERTYUIOP",2,1.5f);
        add(keys,"LBRACKET","[",null,0xDB,0,2,11.5f,1);add(keys,"RBRACKET","]",null,0xDD,0,2,12.5f,1);add(keys,"BACKSLASH","\\",null,0xDC,0,2,13.5f,1.5f);
        nav(keys,2,new String[]{"DELETE","END","PAGEDOWN"},new String[]{"Del","End","PgDn"},new String[]{"删除键","行尾键","下一页键"},new int[]{0x2E,0x23,0x22});
        add(keys,"CAPS","Caps","大写锁定",0x14,0,3,0,1.75f);letters(keys,"ASDFGHJKL",3,1.75f);
        add(keys,"SEMICOLON",";",null,0xBA,0,3,10.75f,1);add(keys,"QUOTE","'",null,0xDE,0,3,11.75f,1);add(keys,"ENTER","Enter","回车键",0x0D,0,3,12.75f,2.25f);
        add(keys,"LSHIFT","Shift","上档键",0xA0,SHIFT,4,0,2.25f);letters(keys,"ZXCVBNM",4,2.25f);
        add(keys,"COMMA",",",null,0xBC,0,4,9.25f,1);add(keys,"PERIOD",".",null,0xBE,0,4,10.25f,1);add(keys,"SLASH","/",null,0xBF,0,4,11.25f,1);add(keys,"RSHIFT","Shift","上档键",0xA1,SHIFT,4,12.25f,2.75f);
        add(keys,"UP","↑","向上键",0x26,0,4,16.5f,1);
        add(keys,"LCTRL","Ctrl","控制键",0xA2,CTRL,5,0,1.25f);add(keys,"LWIN","Win",null,0x5B,WIN,5,1.25f,1.25f);add(keys,"LALT","Alt",null,0xA4,ALT,5,2.5f,1.25f);add(keys,"SPACE","Space","空格键",0x20,0,5,3.75f,6.25f);
        add(keys,"RALT","Alt",null,0xA5,ALT,5,10,1.25f);add(keys,"RWIN","Win",null,0x5C,WIN,5,11.25f,1.25f);add(keys,"MENU","Menu","菜单键",0x5D,0,5,12.5f,1.25f);add(keys,"RCTRL","Ctrl","控制键",0xA3,CTRL,5,13.75f,1.25f);
        nav(keys,5,new String[]{"LEFT","DOWN","RIGHT"},new String[]{"←","↓","→"},new String[]{"向左键","向下键","向右键"},new int[]{0x25,0x28,0x27});
        LinkedHashMap<String,Key> map=new LinkedHashMap<>();for(Key key:keys){if(map.put(key.id,key)!=null)throw new IllegalStateException("Duplicate keyboard identity");}
        if(map.size()!=87)throw new IllegalStateException("Expected 87 keys");ALL=Collections.unmodifiableList(keys);BY_ID=Collections.unmodifiableMap(map);
    }
    private static void add(List<Key> keys,String id,String legend,String source,int vk,int mod,int row,float x,float units){keys.add(new Key(id,legend,source,vk,mod,row,x,units));}
    private static void letters(List<Key> keys,String text,int row,float start){for(int i=0;i<text.length();i++){String c=text.substring(i,i+1);add(keys,c,c,null,text.charAt(i),0,row,start+i,1);}}
    private static void nav(List<Key> keys,int row,String[] id,String[] text,String[] source,int[] vk){for(int i=0;i<3;i++)add(keys,id[i],text[i],source[i],vk[i],0,row,15.5f+i,1);}
    static Key get(String id){Key key=BY_ID.get(id);if(key==null)throw new IllegalArgumentException("Unknown keyboard key");return key;}
    static String modifierLabel(int mod){return get(mod==SHIFT?"LSHIFT":mod==CTRL?"LCTRL":mod==ALT?"LALT":"LWIN").label();}
    static String chord(int mods,String id){StringBuilder s=new StringBuilder();for(int m:new int[]{CTRL,SHIFT,ALT,WIN})if((mods&m)!=0)s.append(modifierLabel(m)).append('+');return s.append(get(id).label()).toString();}
}
