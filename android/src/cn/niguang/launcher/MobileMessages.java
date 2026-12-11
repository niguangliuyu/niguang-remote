package cn.niguang.launcher;

import org.json.JSONObject;

/** JSON null denotes no message; Android optString otherwise renders it as "null". */
final class MobileMessages {
    static String clean(String text) {
        if (text == null) return "";
        String value = text.trim();
        return value.equalsIgnoreCase("null") ? "" : value;
    }
    static String read(JSONObject object, String key, String fallback) {
        String value = object == null || object.isNull(key) ? "" : clean(object.optString(key, ""));
        return value.isEmpty() ? fallback : value;
    }
}
