# Physical-screen modes and wallpaper limits

While idle explicitly choose remote desktop, physical screen off, wallpaper trial (mouse exit), or specified wallpaper. Images stay local; Windows' original wallpaper is not replaced and author images are not distributed. Four session switches separately control screen-off, locking and audio policies.

Trial mode starts with a remote session and has a visible Exit trial button which ends that session and restores according to policy. Formal wallpaper displays the chosen image on the physical monitor while remote use continues on an independent virtual desktop. Validate taskbar/windows/display behavior on your hardware. The design primarily targets one physical monitor plus one VDD, not arbitrary monitor arrays.

Personal testing reached stable wallpaper rendering, but **startup/recovery transitions can still briefly expose desktop frames**. This limitation was retained at freeze. Wallpaper is not strong privacy isolation, does not promise zero exposed frames after a click, does not replace locking, and does not block all local input. Strict no-exposure use requires an independently validated alternative.

Disconnect may retain a 60-second grace period and expiry can switch topology. The waiting notice offers explicit early ending. Leaving a stream, ending a session and killing the wallpaper process are different. Wait for icon/taskbar/audio recovery and idle state before editing settings.

Isolated regressions do not change real displays and do not certify new hardware. Installation, activation, disconnection, reconnection and ending are operator actions; none was automatically performed for this archive.


## First pairing and Sunshine's four-digit PIN (0.8.16)

Before the first streaming pairing, choose Show remote desktop in the PC physical-screen options and confirm the screen-off policy is off. Do not begin with formal wallpaper or trial. Complete the eight-digit control pairing, then manually activate and leave the Android device showing its four-digit Sunshine PIN. On the PC choose Pair ▾ → Sunshine · 4-digit PIN, refresh pending devices, explicitly select yours and submit the four digits, including any leading zero. The eight-digit control-code entry remains separate.

Existing locally protected management credentials can be reused. Alternatively enter the Sunshine web username/password for this local request only: they are not saved or uploaded to the relay. The request targets only the loopback management port and checks the current host's certificate. Original and Foundation APIs use their respective explicit request IDs. Unsupported versions report a web-UI fallback; no device guessing or automatic submission retry occurs. This entry is on the PC; Android continues to display its PIN.

After successful pairing, manually end the session and return to idle before selecting wallpaper or screen-off for later use. Opening the pairing UI does not change displays or start/end sessions.

Formal wallpaper now renders only the image, with no exit button or trial hint, and hides the pointer only over that cover's client area. It does not manipulate the global ShowCursor counter or replace system cursors; the remote desktop cursor remains normal. Trial retains its exit control and three-minute limit. End formal sessions from niguang/your device rather than clicking the wallpaper.
