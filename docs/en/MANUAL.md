# User manual · v1.1.0

[Illustrated setup](QUICKSTART.md) · [Setup](SETUP.md) · [Keyboard](KEYBOARD.md) · [Resolution](RESOLUTION.md) · [Troubleshooting](TROUBLESHOOTING.md)

## Session lifecycle

![Session](../media/session-flow.svg)

Activation prepares the host. Client streaming disconnect may retain a **60-second reconnect window**; it is not explicit session termination. Explicit end restores display/audio according to policies and locks/mutes if configured. Expiry can switch display modes and briefly flash after the PC is unlocked; use the waiting overlay to understand or end that wait.

The operator controls initial activation, disconnect, reconnect and end tests while observing both displays. Recovery/status confirmation is asynchronous; do not repeat actions blindly.

## Physical screen

![Modes](../media/screen-modes.svg)

Show remote desktop keeps content visible and is required for convenient first pairing. Screen off depends on hardware. Wallpaper trial includes a clear exit button and timeout; exiting ends the session. Formal wallpaper displays only an image without trial controls and suppresses its own local pointer. End it through normal controls.

**Wallpaper transitions may briefly reveal the desktop and are not a secure lock screen.** Test every screen policy on your hardware. Lock-on-end and later display recovery are distinct; immediate unlocking can expose subsequent mode changes.

## Policies, audio and desktop

Five policies cover physical-screen off, lock on end, host mute while streaming, mute after ending and always using the custom launcher. The last policy forces pagination even when the calculated native grid fits; otherwise capacity selects the native desktop or custom launch page. It does not create Windows virtual desktops.

Host master, per-application and phone playback volume are separate. Empty application lists can be normal when no app is producing audio. Host editions can differ in live audio API support. Pending commands retain state rather than being resent.

## Android controls and keyboard

The drawer has Tools / Keyboard / Switches / Volume. Six actions remain: keyboard, right click, taskbar, desktop/window restore, statistics and exit. The desktop action follows actual window state and disables when unavailable. Choose at least one action for the movable horizontal/vertical quick toolbar.

The system IME remains default. Select the 87-key PC keyboard for docked or floating mode, move by its top grip and resize at the corner. Manage shortcuts in the drawer; previews/editing are local and unsaved changes ask before leaving. Built-in names follow nine UI locales; custom names remain verbatim. See [KEYBOARD](KEYBOARD.md).

## Resolution and networking

The author's OPPO Find X8/iPad Air 8 presets are not universal. Adjust host modes, scaling, stream geometry, client fit and bitrate separately. Existing automatic negotiation is preliminary; [manual tuning](RESOLUTION.md) remains necessary for other hardware.

The relay ceiling was 6 Mbps, not a constant actual rate; 30/60 FPS, content, codec and overhead matter. Server relay use was tested; IPv4/IPv6 direct connectivity has not been accepted. Do not confuse WireGuard routes with a firewall, or eight-digit control pairing with the four-digit Sunshine PIN.

## Updating and help

Same-signature public APKs support upgrades; the private app is a separate package. Changing deployment clears old identities, and Android backup is disabled. Preserve your own private exports before any uninstall/downgrade. Maintain Windows services/drivers only while idle with local recovery; the first-install script refuses an existing Agent.

Check versions, certificate/network status, pairing stage, session state and geometry first. Public issues need only a sanitized minimal reproduction, not desktop photos, credentials, real endpoints or full logs. Use [SECURITY](../../SECURITY.md) for vulnerability details.
