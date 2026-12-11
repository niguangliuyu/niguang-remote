# Illustrated quick start

Project v1.1.0 contains Android 1.1.0 and Windows components 1.0.0. All diagrams and screenshots use generic isolated data. Read [SETUP](SETUP.md) for exact maintenance steps; retain local/SSH recovery access.

## 1. Know the three roles

![Architecture](../media/architecture.svg)

Sunshine captures/encodes on Windows. Niguang Agent manages sessions, display and audio. Linux provides HTTPS control and WireGuard forwarding, not Python video transcoding. Android integrates control and streaming; iPad/iPhone use external VoidLink and WireGuard.

## 2. Get the matching files and upstream prerequisites

Obtain the APK, Windows ZIP, matching source ZIP and checksums from one release. The Windows ZIP contains only three project programs, not a universal installer. Install Sunshine or Foundation Sunshine, WireGuard and VDD from the [upstream list](../DEPENDENCIES.md). Verify drivers and select display modes for your own hardware.

## 3. Fresh Linux relay

```sh
python3 deployment/server-bootstrap.py --public-ip YOUR_PUBLIC_IPV4 --check
```

Use your own public IPv4. This check does not contact a remote server or prove firewall readiness. Only after reviewing the fresh target and obtaining installation authorization:

```sh
sudo python3 deployment/server-bootstrap.py --public-ip YOUR_PUBLIC_IPV4 --apply
```

Private output is under `/root/niguang-bootstrap-private/`. Configure TCP 18443, UDP 51820 and restricted VPN peer forwarding as described in [server operations](../SERVER-OPERATIONS.md). Existing deployment files cause refusal. Bootstrap is not an atomic migration/rollback script; inspect state after a partial failure instead of rerunning blindly.

## 4. Windows host

Configure Sunshine Desktop and VDD. Securely import your own `remote-windows.conf`, activate the Windows tunnel and ensure its service is usable by SYSTEM. Put the three verified release EXEs into the clean source's `dist/`, or [build](BUILD.md) them. Review and run `scripts/install.ps1 -TakeOverExisting` as administrator during local maintenance. It stops Sunshine and creates the Agent; it refuses an existing Agent. Preserve generated paths, owner SID and ACLs, and merge only the four Relay fields from private `agent-bootstrap.json` as shown in [SETUP](SETUP.md).

![Screen modes](../media/screen-modes.svg)

Keep **Show remote desktop** selected for initial pairing. Do not hide the PC before entering pairing information.

## 5. Android import and two pairings

Install the public APK. In Control → Devices and connection → Import self-hosted deployment, choose your own `android-deployment.json` after verifying the certificate fingerprint through a trusted channel. Allow the initial Android VPN permission; other VPNs may conflict.

![Pairing](../media/pairing.svg)

Use the PC-generated **eight-digit control code** first. Streaming pairing displays a **four-digit Sunshine PIN** on the client. On the PC, Pairing → Sunshine pairing → select your pending device and submit all four digits, including leading zeroes. Unsupported host APIs offer the local Sunshine web-UI fallback. Temporary management credentials are not saved or uploaded through the relay.

## 6. iPad / iPhone

Install official VoidLink and WireGuard, import the Apple device's own private tunnel/QR, enable it, add the PC VPN address in VoidLink and perform Sunshine pairing. Enable the tablet session from the PC panel or a paired Android control device before connecting VoidLink. There is no Niguang iOS control app; VoidLink does not itself call this project’s relay API. Keep a control route for ending or reactivating sessions. Coordinate the PC tablet preset with client resolution/FPS/bitrate. Never publish tunnel or QR screenshots.

## 7. Drawer and keyboard

![Drawer tools](../media/sidebar-tools.png)

Open the right drawer inside an Android stream: Tools, Keyboard, Switches and Volume. Six actions can be selected for the movable horizontal/vertical toolbar. Desktop/window restore follows actual state.

![Keyboard settings](../media/sidebar-keyboard.png)

Select PC keyboard under Keyboard; the existing system IME remains the default. Dock at the bottom or float it. Move using the top grip and resize at the lower-right. The gear returns to keyboard settings inside the drawer.

![PC keyboard](../media/keyboard-docked.png)

![Shortcut editor](../media/shortcut-editor.png)

Create/edit/delete/reorder shortcuts in Manage shortcuts. Modifiers are one-shot sticky keys. Built-in titles follow UI language; custom names remain verbatim. Test in a non-sensitive editor; see [keyboard details](KEYBOARD.md).

## 8. Disconnect is not session end

![Session flow](../media/session-flow.svg)

Manually verify connect, disconnect, reconnect within 60 seconds, explicit end and re-entry after locking without touching the PC. Inspect filling/clarity, audio, icon recovery and policies. Wallpaper transitions may expose the desktop and are not a security lock screen.

The author's OPPO Find X8/iPad Air 8 presets are not universal. The 6 Mbps relay ceiling is an experience report, not a throughput promise; FPS/content/codec/overhead matter. Tune your own devices. IPv4/IPv6 direct connections have not received acceptance testing.
