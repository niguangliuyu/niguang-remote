// SPDX-License-Identifier: GPL-3.0-or-later
package cn.niguang.launcher;

import java.util.HashSet;
import java.util.Set;

/** Pair hardware key-up with its original local or stream destination. */
final class LocalKeyboardRouting {
    private final Set<Integer> local = new HashSet<>(), remote = new HashSet<>();
    synchronized boolean down(int code, boolean editing) {
        if (local.contains(code)) return false;
        if (editing) { if (!remote.contains(code)) local.add(code); return false; }
        remote.add(code); return true;
    }
    synchronized boolean up(int code, boolean editing) {
        if (local.remove(code)) return false;
        if (remote.remove(code)) return true;
        return !editing;
    }
}
