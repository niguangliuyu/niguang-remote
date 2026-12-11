package cn.niguang.launcher;

import android.app.Activity;
import android.content.res.Configuration;
import android.graphics.*;
import android.view.*;
import android.widget.*;
import org.junit.*;
import org.junit.runner.RunWith;
import org.robolectric.*;
import org.robolectric.annotation.*;
import java.io.*;
import java.util.*;
import java.lang.reflect.*;
import static org.junit.Assert.*;

@RunWith(RobolectricTestRunner.class) @GraphicsMode(GraphicsMode.Mode.NATIVE)
@Config(sdk=34,qualifiers="w851dp-h393dp-xhdpi")
public class PcKeyboardTest {
    Activity a;
    @Before public void setup(){a=Robolectric.buildActivity(Activity.class).setup().get();a.setTheme(android.R.style.Theme_Material_Light_NoActionBar);LocalText.init(a);LocalText.select(a,"zh-Hans");a.getSharedPreferences("mobile-stream",0).edit().clear().apply();}
    @After public void close(){a.finish();}
    Object field(Object o,String name)throws Exception{Field f=o.getClass().getDeclaredField(name);f.setAccessible(true);return f.get(o);}
    void layout(View v,int w,int h){v.measure(View.MeasureSpec.makeMeasureSpec(w,View.MeasureSpec.EXACTLY),View.MeasureSpec.makeMeasureSpec(h,View.MeasureSpec.EXACTLY));v.layout(0,0,w,h);v.measure(View.MeasureSpec.makeMeasureSpec(w,View.MeasureSpec.EXACTLY),View.MeasureSpec.makeMeasureSpec(h,View.MeasureSpec.EXACTLY));v.layout(0,0,w,h);}
    void image(View v,String name,int w,int h)throws Exception{layout(v,w,h);Bitmap b=Bitmap.createBitmap(w,h,Bitmap.Config.ARGB_8888);Canvas c=new Canvas(b);c.drawColor(0xFFD6E4F5);v.draw(c);File out=new File("build/keyboard-previews");assertTrue(out.isDirectory()||out.mkdirs());try(FileOutputStream f=new FileOutputStream(new File(out,name+".png"))){b.compress(Bitmap.CompressFormat.PNG,100,f);}b.recycle();}
    Button button(View v,String title){if(v instanceof Button&&title.contentEquals(((Button)v).getText()))return (Button)v;if(v instanceof ViewGroup)for(int i=0;i<((ViewGroup)v).getChildCount();i++){Button found=button(((ViewGroup)v).getChildAt(i),title);if(found!=null)return found;}return null;}
    @Test public void all87KeysHaveUniquePacketsAndNonOverlappingRows(){
        assertEquals(87,PcKeys.ALL.size());Set<Integer> packets=new HashSet<>();for(PcKeys.Key k:PcKeys.ALL){assertTrue(packets.add(k.vk));assertTrue(k.x>=0&&k.units>0&&k.x+k.units<=PcKeys.UNITS);for(PcKeys.Key other:PcKeys.ALL)if(k!=other&&k.row==other.row)assertTrue(k.x+k.units<=other.x||other.x+other.units<=k.x);}
        assertEquals(0x43,PcKeys.get("C").vk);assertEquals(0xA3,PcKeys.get("RCTRL").vk);assertEquals(0x5B,PcKeys.get("LWIN").vk);
    }
    @Test public void shortcutPacketsAreBalancedAndModifiersOrdered(){
        List<String> sent=new ArrayList<>();PcKeyboardInput input=new PcKeyboardInput((key,down,mods)->sent.add(Integer.toHexString(key&65535)+":"+down+":"+mods));
        input.chord(PcKeys.CTRL|PcKeys.SHIFT,"S");assertEquals(Arrays.asList("80a2:true:2","80a0:true:3","8053:true:3","8053:false:3","80a0:false:2","80a2:false:0"),sent);assertEquals(0,input.heldCount());
        sent.clear();input.down("LALT");input.up("LALT");assertTrue(input.held("LALT"));input.down("TAB");input.repeat("TAB");input.up("TAB");assertEquals(0,input.heldCount());assertEquals("80a4:false:0",sent.get(sent.size()-1));
        input.down("A");input.down("B");input.releaseAll();assertEquals("8042:false:0",sent.get(sent.size()-2));assertEquals("8041:false:0",sent.get(sent.size()-1));
    }
    @Test public void transportFailureCannotLeaveModifiersOrKeysHeld(){
        List<Integer> attempts=new ArrayList<>();PcKeyboardInput input=new PcKeyboardInput((key,down,mods)->{attempts.add(key&65535);if((key&255)==0x43&&down)throw new IllegalStateException("offline");});
        try{input.chord(PcKeys.CTRL|PcKeys.ALT,"C");fail();}catch(IllegalStateException expected){}assertEquals(0,input.heldCount());assertEquals(Integer.valueOf(0x80A2),attempts.get(attempts.size()-1));
        PcKeyboardInput dead=new PcKeyboardInput((key,down,mods)->{throw new IllegalStateException("offline");});try{dead.down("LCTRL");fail();}catch(IllegalStateException expected){}dead.releaseAll();assertEquals(0,dead.heldCount());
    }
    @Test public void localEditorKeepsKeyPairsLocalAfterClosingAndReleasesEarlierRemoteKeys(){
        LocalKeyboardRouting routing=new LocalKeyboardRouting();
        assertFalse(routing.down(4,true));assertFalse("back key-up stays local after editor closed",routing.up(4,false));
        assertFalse(routing.down(31,true));assertFalse(routing.down(31,false));assertFalse(routing.up(31,false));
        assertTrue(routing.down(113,false));assertFalse(routing.down(113,true));assertTrue("a Ctrl held before opening editor still releases remotely",routing.up(113,true));
        assertFalse(routing.down(29,true));assertFalse(routing.up(29,true));assertTrue(routing.down(30,false));assertTrue(routing.up(30,false));
    }
    @Test public void preferencesAndDefaultNamesFollowLocaleButCustomNamesDoNot(){
        PcKeyboardPreferences p=new PcKeyboardPreferences(a);assertFalse(p.computer());assertEquals(5,p.shortcuts().size());ArrayList<PcKeyboardPreferences.Shortcut> list=new ArrayList<>(p.shortcuts());list.add(PcKeyboardPreferences.custom(null,"我的复制 / My copy","C",PcKeys.CTRL));p.save(list);p.computer(true);p.floating(true);p.bounds(.2f,.5f,.8f,.7f);
        for(String code:new String[]{"zh-Hans","zh-Hant","en","fr","ja","de","es","ko","pt-BR"}){LocalText.select(a,code);assertEquals(LocalText.t("复制"),p.shortcuts().get(0).title());assertEquals("我的复制 / My copy",p.shortcuts().get(5).title());assertEquals(0x43,PcKeys.get(p.shortcuts().get(0).key).vk);assertEquals("↑",PcKeys.get("UP").label());}
        PcKeyboardPreferences again=new PcKeyboardPreferences(a);assertTrue(again.computer());assertTrue(again.floating());assertEquals(.8f,again.fraction("width",0),.001);a.getSharedPreferences("mobile-stream",0).edit().putString("pc-keyboard-shortcuts","[{bad]").apply();assertEquals(5,p.shortcuts().size());p.save(Collections.emptyList());assertEquals(0,p.shortcuts().size());
        try{PcKeyboardPreferences.custom(null,"bad","LCTRL",0);fail();}catch(IllegalArgumentException expected){}
    }
    @Test public void keyboardRendersDockedFloatingAndReleasesOnHideAndCancel()throws Exception{
        PcKeyboardPreferences p=new PcKeyboardPreferences(a);List<String> packets=new ArrayList<>();PcKeyboardOverlay keyboard=new PcKeyboardOverlay(a,p,(k,d,m)->packets.add((k&65535)+":"+d),new PcKeyboardOverlay.Listener(){public void opening(){}public void settings(){}});a.setContentView(keyboard);keyboard.show();image(keyboard,"keyboard-docked-zh",1702,786);View panel=(View)field(keyboard,"panel");assertTrue(panel.getX()>=0&&panel.getY()>=0&&panel.getX()+panel.getWidth()<=1702&&panel.getY()+panel.getHeight()<=786);
        ViewGroup grid=(ViewGroup)field(keyboard,"grid");assertEquals(87,grid.getChildCount());Button ctrl=button(grid,"Ctrl"),c=button(grid,"C");assertNotNull(c.getLayout());assertTrue(c.getLayout().getLineCount()>0);assertEquals("C",c.getLayout().getText().toString());ctrl.performClick();assertTrue(ctrl.isSelected());long time=android.os.SystemClock.uptimeMillis();MotionEvent event=MotionEvent.obtain(time,time,MotionEvent.ACTION_DOWN,4,4,0);c.dispatchTouchEvent(event);event.recycle();keyboard.hide();assertEquals(0,((PcKeyboardInput)field(keyboard,"input")).heldCount());assertFalse(keyboard.showing());
        p.floating(true);keyboard.show();image(keyboard,"keyboard-floating-zh",1702,786);assertTrue(panel.getWidth()<1702);View grip=(View)field(keyboard,"grip");touch(grip,MotionEvent.ACTION_DOWN,0,0);touch(grip,MotionEvent.ACTION_MOVE,-9000,-9000);touch(grip,MotionEvent.ACTION_UP,-9000,-9000);assertTrue(panel.getX()>=0&&panel.getY()>=0);View resize=(View)field(keyboard,"resize");touch(resize,MotionEvent.ACTION_DOWN,0,0);touch(resize,MotionEvent.ACTION_MOVE,9000,9000);touch(resize,MotionEvent.ACTION_UP,9000,9000);layout(keyboard,1702,786);assertTrue(panel.getX()+panel.getWidth()<=1702&&panel.getY()+panel.getHeight()<=786);
        for(String code:new String[]{"en","fr","ja","de","es","ko","pt-BR","zh-Hant"}){LocalText.select(a,code);image(keyboard,"keyboard-floating-"+code,1702,650);for(int i=0;i<grid.getChildCount();i++){View key=grid.getChildAt(i);assertTrue(key.getRight()<=grid.getWidth()&&key.getBottom()<=grid.getHeight());}}
        ctrl=button(grid,PcKeys.get("LCTRL").label());ctrl.performClick();touch(c,MotionEvent.ACTION_CANCEL,0,0);assertEquals(0,((PcKeyboardInput)field(keyboard,"input")).heldCount());keyboard.destroy();
    }
    @Test @Config(qualifiers="w1280dp-h800dp-xhdpi") public void tabletKeyboardFitsSafeAreaWithoutBecomingFullHeight()throws Exception{
        PcKeyboardPreferences p=new PcKeyboardPreferences(a);PcKeyboardOverlay keyboard=new PcKeyboardOverlay(a,p,(k,d,m)->{},new PcKeyboardOverlay.Listener(){public void opening(){}public void settings(){}});a.setContentView(keyboard);keyboard.setPadding(40,24,40,40);keyboard.show();
        try{image(keyboard,"keyboard-tablet-docked",2560,1600);View panel=(View)field(keyboard,"panel");assertTrue(panel.getHeight()<=MobileUi.dp(a,320));assertTrue(panel.getX()>=40&&panel.getY()>=24&&panel.getX()+panel.getWidth()<=2520&&panel.getY()+panel.getHeight()<=1560);
            p.floating(true);keyboard.show();LocalText.select(a,"ja");image(keyboard,"keyboard-tablet-floating-ja",2560,1600);assertEquals(87,((ViewGroup)field(keyboard,"grid")).getChildCount());assertTrue(panel.getHeight()<=MobileUi.dp(a,320));assertTrue(panel.getX()+panel.getWidth()<=2520&&panel.getY()+panel.getHeight()<=1560);
        }finally{keyboard.destroy();}
    }
    void touch(View v,int action,float x,float y){long t=android.os.SystemClock.uptimeMillis();MotionEvent e=MotionEvent.obtain(t,t,action,x,y,0);v.dispatchTouchEvent(e);e.recycle();}
    StreamToolsOverlay tools(){return new StreamToolsOverlay(a,new StreamToolsOverlay.Callbacks(){public void openingTools(){}public void keyboard(){}public void rightClick(){}public void taskbar(){}public void statistics(){}public void desktop(){}public void mode(boolean t){}public void exit(){}public void dragStarted(){}},(p,b)->{throw new AssertionError("Keyboard settings must not send network requests");});}
    @Test public void drawerSettingsShortcutsAndLanguageChangesStayLocal()throws Exception{
        StreamToolsOverlay tools=tools();a.setContentView(tools);tools.show(true);try{image(tools,"sidebar-tools-zh",1702,786);assertEquals(4,((Button[])field(tools,"tabs")).length);assertNotNull(button(tools,"返回桌面"));assertNotNull(button(tools,"任务栏"));tools.openKeyboardPage();image(tools,"sidebar-keyboard-zh",1702,786);button(tools,"电脑键盘").performClick();image(tools,"sidebar-keyboard-pc-zh",1702,786);button(tools,"管理快捷键").performClick();image(tools,"sidebar-shortcuts-zh",1702,786);
            KeyboardSettingsPane pane=(KeyboardSettingsPane)field(tools,"keyboardPage");pane.reorder("copy","switch_windows");assertEquals("copy",tools.keyboardPreferences().shortcuts().get(4).id);pane.edit(null);EditText name=(EditText)field(pane,"name");name.setText("我的快捷键 / My key");assertTrue(pane.dirty());for(String code:new String[]{"fr","en","ja","de","es","ko","pt-BR","zh-Hant","zh-Hans"}){LocalText.select(a,code);image(tools,"sidebar-editor-"+code,1702,786);assertEquals("我的快捷键 / My key",((EditText)field(pane,"name")).getText().toString());View footer=(View)field(pane,"footer");assertTrue(footer.getBottom()<=pane.getHeight());}assertTrue(pane.save());assertEquals(6,tools.keyboardPreferences().shortcuts().size());pane.back();image(tools,"sidebar-settings-short",1702,650);assertTrue(tools.back());assertFalse(tools.opened());
        }finally{tools.destroy();}
    }
    @Test public void quickActionWaitsForUnsavedDraftDecision()throws Exception{
        int[] opened={0};StreamToolsOverlay tools=new StreamToolsOverlay(a,new StreamToolsOverlay.Callbacks(){public void openingTools(){}public void keyboard(){opened[0]++;}public void rightClick(){}public void taskbar(){}public void statistics(){}public void desktop(){}public void mode(boolean t){}public void exit(){}public void dragStarted(){}},(p,b)->{throw new AssertionError("No network while editing");});a.setContentView(tools);tools.openKeyboardPage();layout(tools,1702,786);
        try{KeyboardSettingsPane pane=(KeyboardSettingsPane)field(tools,"keyboardPage");pane.edit(null);((EditText)field(pane,"name")).setText("unsaved");ViewGroup palette=(ViewGroup)field(tools,"palette");palette.getChildAt(1).performClick();assertEquals(0,opened[0]);android.app.Dialog dialog=org.robolectric.shadows.ShadowDialog.getLatestDialog();assertTrue(dialog.isShowing());button(dialog.getWindow().getDecorView(),"继续编辑").performClick();assertEquals(0,opened[0]);assertTrue(tools.opened());palette.getChildAt(1).performClick();dialog=org.robolectric.shadows.ShadowDialog.getLatestDialog();button(dialog.getWindow().getDecorView(),"放弃修改").performClick();assertEquals(1,opened[0]);assertFalse(tools.opened());}finally{tools.destroy();}
    }
    @Test public void smallViewportLargeTextKeepsPinnedActionsInsideDrawer()throws Exception{
        Configuration config=new Configuration(a.getResources().getConfiguration());config.fontScale=1.5f;a.getResources().updateConfiguration(config,a.getResources().getDisplayMetrics());StreamToolsOverlay tools=tools();a.setContentView(tools);tools.show(true);try{tools.openKeyboardPage();image(tools,"sidebar-keyboard-large-font",1702,570);View panel=(View)field(tools,"panel");assertTrue(panel.getY()+panel.getHeight()<=tools.getHeight());KeyboardSettingsPane pane=(KeyboardSettingsPane)field(tools,"keyboardPage");pane.edit(null);image(tools,"sidebar-editor-large-font",1702,570);assertNotNull(button(pane,LocalText.t("保存")));assertTrue(((View)field(pane,"footer")).getBottom()<=pane.getHeight());}finally{tools.destroy();}
    }
    @Test public void fivePoliciesAndCompactMixerRetainAllControls()throws Exception{
        StreamToolsOverlay tools=tools();a.setContentView(tools);tools.show(true);layout(tools,1702,786);
        try{
            StreamSessionPane session=(StreamSessionPane)field(tools,"session");
            org.json.JSONObject state=new org.json.JSONObject().put("State","connected").put("BlackScreenOnRemote",true).put("LockOnEnd",true).put("MuteHostOnRemote",true).put("MuteAfterRemote",false).put("ForcePagedDesktop",false);
            session.status(state,true);
            SessionControlsView switches=(SessionControlsView)field(session,"switches");assertEquals(5,((SessionToggle[])field(switches,"toggles")).length);
            // Populate native views directly: there is no live client or host in this fixture.
            Field page=StreamToolsOverlay.class.getDeclaredField("selectedPage");page.setAccessible(true);page.setInt(tools,0);Method apply=StreamToolsOverlay.class.getDeclaredMethod("applyPage");apply.setAccessible(true);
            // Keep polling stopped while presenting the actual switches/mixer children.
            ((View)field(tools,"toolsScroll")).setVisibility(View.GONE);session.setVisibility(View.VISIBLE);((View)field(session,"settingsScroll")).setVisibility(View.VISIBLE);((View)field(session,"soundScroll")).setVisibility(View.GONE);
            Button[] tabs=(Button[])field(tools,"tabs");for(int i=0;i<tabs.length;i++)MobileUi.style(tabs[i],i==2?MobileUi.BLUE:0xFFEDF2FA,i==2?Color.WHITE:MobileUi.INK,i==2,6);image(tools,"sidebar-switches-zh",1702,786);
            org.json.JSONArray apps=new org.json.JSONArray();for(int i=0;i<5;i++)apps.put(new org.json.JSONObject().put("Key","fixture:"+i).put("Name",new String[]{"音乐播放器","浏览器","系统声音","视频播放器","会议"}[i]).put("Volume",60-i*10).put("Muted",i==2));
            session.mixer(new org.json.JSONObject().put("DeviceName","Test output").put("Master",new org.json.JSONObject().put("Key","device:fixture").put("Volume",65)).put("Apps",apps).put("TotalApps",5));
            ((View)field(session,"settingsScroll")).setVisibility(View.GONE);((View)field(session,"soundScroll")).setVisibility(View.VISIBLE);for(int i=0;i<tabs.length;i++)MobileUi.style(tabs[i],i==3?MobileUi.BLUE:0xFFEDF2FA,i==3?Color.WHITE:MobileUi.INK,i==3,6);image(tools,"sidebar-volume-zh",1702,786);
            RemoteVolumeView volume=(RemoteVolumeView)field(session,"volume");assertEquals(5,((Map<?,?>)field(volume,"rows")).size());View local=(View)field(volume,"local");int[] position=new int[2];local.getLocationInWindow(position);assertTrue("phone volume stays inside normal phone drawer",position[1]+local.getHeight()<=tools.getHeight());
            tools.show(false);tools.show(true);button(tools,"自定义").performClick();image(tools,"sidebar-custom-zh",1702,786);
        }finally{tools.destroy();}
    }
}
