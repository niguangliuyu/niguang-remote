package cn.niguang.launcher;

import org.json.JSONObject;

public final class MobileMessagesTests {
    static void equal(String expected, String actual) {
        if (!expected.equals(actual)) throw new AssertionError("Expected ["+expected+"], got ["+actual+"]");
    }
    public static void main(String[] args) throws Exception {
        JSONObject status = new JSONObject("{\"AudioMessage\":null}");
        equal("", MobileMessages.read(status, "AudioMessage", ""));
        equal("", MobileMessages.read(status, "Missing", ""));
        for (String empty : new String[]{"", "  ", "null", " NULL "}) {
            status.put("AudioMessage", empty);
            equal("", MobileMessages.read(status, "AudioMessage", ""));
            equal("操作未完成。", MobileMessages.read(status, "AudioMessage", "操作未完成。"));
        }
        equal("", MobileMessages.clean(null));
        status.put("AudioMessage", "  电脑声音设置未确认。  ");
        equal("电脑声音设置未确认。", MobileMessages.read(status, "AudioMessage", ""));
        equal("请求未被接受。", MobileMessages.read(null, "Message", "请求未被接受。"));
        System.out.println("PASS: JSON null, absent/blank/literal-null messages, actionable text and fallback");
    }
}
