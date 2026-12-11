# 0.8.20: repeated remote access after a locked end

## Regression and repair

Unifying icon backup/recovery across display modes left a pending icon restore after a normal locked end. Both clients and the PC activation path treated every pending restore as a blocking failure. Because restoration waited for local unlock, normal remote control could become a one-use operation.

The PC now distinguishes safe deferred icon housekeeping from failed or unproven restoration. A versioned durable record marks a retained original snapshot after display restoration is confirmed. A new session validates the same snapshot's schema, identities, origin and original DPI, then carries it forward without overwriting it or first unlocking the PC. Its original local scale is also retained in the new display snapshot. Active sessions never run deferred local cleanup over themselves. A later local unlock restores the original layout once.

`DesktopRecoveryPending` remains the blocking-unsafe flag used by existing clients; safe deferred housekeeping is reported separately as `DesktopRecoveryDeferred`. Thus older private and public clients regain activation without a mandatory APK replacement. New clients also display the explanatory status. Lock-on-end remains enabled according to the user's setting. Actual restore failure, missing/corrupt snapshots, inconsistent DPI and incomplete display phases remain blocked; a service restart cannot silently authorize a previously failed restoration.

## Isolated verification

75 checks exercise multiple locked end/start cycles, native-fit and paged cases, phone/tablet transitions, service restart, legacy-client enable conditions, immutable 86-item snapshots, original DPI and positions, and failure protection. Real PC and Android enable buttons are checked separately. No verification unlocks Windows or changes the user's real display. Attended hardware acceptance remains pending.

## Manual acceptance

End a session with lock-on-end enabled. Do not touch or unlock the PC locally. From the phone, start a new remote session, unlock Windows inside the remote image, and use the desktop. Repeat two or three times. Only afterward, optionally unlock the PC locally and verify its original icon arrangement. Enabling, ending and reconnecting remain user actions.

中文：锁屏结束后，正常延期的图标恢复不再阻止下一次远控。新会话校验并沿用首份备份，不覆盖原图标排列；旧版私有端和公开端都可继续启用。真实恢复失败仍会阻断，结束锁屏开关保留。真机验收时请不要本机解锁，直接从手机再次连接，并在远控画面中解锁 Windows。
