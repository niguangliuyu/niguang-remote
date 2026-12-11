# Niguang Remote

**A self-hosted Windows remote desktop workflow for Android and iPad.** Sunshine / Moonlight streaming, WireGuard relay networking, physical-screen policies, per-app audio and an in-app PC keyboard.

[简体中文](README.md) · [Start here](START_HERE.md) · [Illustrated setup](docs/en/QUICKSTART.md) · [Manual](docs/en/MANUAL.md) · [AI deployment](docs/AI_DEPLOYMENT.md) · [Dependencies](docs/DEPENDENCIES.md)

![Architecture](docs/media/architecture.svg)

**Release v1.1.0: Android 1.1.0 / Windows components 1.0.0.** The author accepted 1.1.0-rc1 on their hardware. The final APK changes version metadata and offline release notices, preserving the accepted application behaviour. Local release materials are prepared; GitHub publication is a separate step. No usable public service, original endpoint, account, deployment key or pairing identity is included.

## What it does

- Coordinates standby, activation, streaming disconnects, a 60-second reconnect window and explicit session termination.
- Offers five policies: turn off the physical display, lock at session end, mute host audio while streaming, mute after ending, and always use the custom desktop launcher.
- Provides host master/app volume and mute, plus separate phone playback volume.
- Keeps six stream actions in a configurable draggable horizontal/vertical toolbar; desktop/window restore follows actual host state.
- Adds a docked or draggable/resizable floating **87-key QWERTY keyboard** without a numpad. Create, edit, delete and reorder local shortcuts; keep the system IME when preferred.
- Uses a paginated custom launcher when the native desktop icon grid cannot fit; supports nine UI locales.

![PC keyboard](docs/media/keyboard-docked.png)

Screenshots are native isolated renders using generic fixture data, not the author's live desktop or deployment. This is a personal open-source tool, not a universal one-click product. Setup requires Windows drivers, a Linux relay, VPN identities, certificates and Sunshine pairing.

## Choose your route

| Goal | Documentation |
|---|---|
| New installation | [Illustrated quick start](docs/en/QUICKSTART.md), [setup](docs/en/SETUP.md) |
| AI-assisted deployment | [AI runbook](docs/AI_DEPLOYMENT.md), [repository instructions](AGENTS.md) |
| Daily operation | [Manual](docs/en/MANUAL.md), [keyboard](docs/en/KEYBOARD.md) |
| Build / change code | [Build](docs/en/BUILD.md), [repository map](docs/REPOSITORY_MAP.md) |
| Troubleshooting | [Resolution](docs/en/RESOLUTION.md), [troubleshooting](docs/en/TROUBLESHOOTING.md) |
| Redistribute / publish | [Licensing](docs/LICENSING.md), [publishing](PUBLISHING.md) |

Use this integrated APK on Android. On iPad/iPhone, use the independent [VoidLink](https://github.com/The-Fried-Fish/VoidLink-previously-moonlight-zwm) client and [WireGuard](https://www.wireguard.com/install/). Windows needs Sunshine or Foundation Sunshine, WireGuard and a suitable virtual display driver; see [exact roles and sources](docs/DEPENDENCIES.md).

## Tested scope and limits

The author uses **OPPO Find X8** and **iPad Air 8 (the author's supplied model name)**. These are generic published test-model descriptions, not device identifiers. The historical phone preset is 1280×608. Tune resolution, scaling, codec, FPS and bitrate for your own devices. Existing automatic negotiation is preliminary, with a manual compatibility mode; universal Android compatibility is not claimed.

The relay's configured bandwidth ceiling was **6 Mbps**, with actual usage depending on 30/60 FPS, resolution, content, encoding and audio/FEC/VPN overhead. Lower bitrate was usable for the author, not a benchmark guarantee. IPv4/IPv6 direct connectivity has not received acceptance testing, and automatic NAT traversal is not promised.

**Wallpaper transitions can briefly reveal the desktop.** Wallpaper is not a secure lock screen. Test every physical-display policy on your own hardware before relying on it. Ending a reconnect window can cause a display-mode flash; see the [session diagram](docs/media/session-flow.svg). Keep the desktop visible for initial pairing: the eight-digit control code and four-digit Sunshine PIN are separate.

## License and complete source

Independent new project code is **GPL-3.0-or-later**; the combined Android app is distributed as **GPL-3.0-only**. Upstream files retain their own licenses, notices and authorship. Applicable licenses permit use, modification, commercial use and redistribution subject to their terms. This independent project is not endorsed by Sunshine, Moonlight, WireGuard, VoidLink or VDD.

Distribute the APK together with **`niguang-1.1.0-source.zip`**, notices, hashes and release notes. Actual native/Go/Java source and build materials are included; 43 offline notice groups are embedded. External host/driver installers and Apple IPAs are not bundled. Historical reference snapshots are not a corresponding-source claim for third-party binaries.

[License](LICENSE) · [Notices](THIRD-PARTY-NOTICES.md) · [Changes](MODIFICATIONS.md) · [Privacy release review](docs/PRIVACY-RELEASE-1.1.0.md) · [Security](SECURITY.md)

Create a new Git history from the clean source tree. Do not publish private workspaces, rollback directories, runtime configuration, full logs or signing keys. No warranty; scoped checks cannot prove the absence of every secret or vulnerability.
