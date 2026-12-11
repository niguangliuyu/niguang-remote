# Modifications / 修改记录

Freeze: 2026-12-10, public release 0.8.15-rc1. Windows source follows panel 0.8.15; Android follows private UI baseline 0.8.11, then adds blank runtime deployment import and public-source native packaging. Component version strings are not all synchronized; the public release tag and receipts identify the set.

Moonlight Android upstream v12.1, commit `1b1b100e63e8ffcf1496e324ff7b57ee9f2db2a9`. Modified Java files: Game.java, preferences/PreferenceConfiguration.java, utils/Dialog.java, utils/SpinnerDialog.java. The exact relative patch is `patches/moonlight-android-v12.1.patch`. It supplies integrated input/lifecycle hooks, preferences, themed dialogs and loading hooks; original copyright is retained. Our Android integration resides in android/ and android-integrated/.

First-party Windows work adds session policies, reversible display/icon recovery, wallpaper/trial modes and recovery notices, audio routing/mixer, grouped screen choices, localization, paginated desktop launch UI, state-aware window restore and initial bounded display negotiation. Android work adds matching responsive UI, four switches/mixer, configurable draggable tool strips, gesture input, state polling fixes, connection feedback, localization and frozen session geometry. Public deployment import replaces author endpoints/CA with operator-provided values, certificate pin validation and restricted VPN routes. Changing deployment clears prior pairing identities. No real screen/service is changed by packaging.

原生层沿用公开版本的完整源码构建：Moonlight common-c 使用 Mbed TLS 3.6.8 的 Apache-2.0 许可分支和 Opus 1.6.1；common-c/src/PlatformCrypto.c 显式选择 PKCS#7 CBC，见 patches/moonlight-common-c-mbedtls3.patch。没有将自用 APK 提取的 OpenSSL 库复制回来。WireGuard Android 1.0.20260102 Java 从保留源码构建；本地模块排除不用的 root-only 类/工具，不删除原始归档内容。wireguard-go 保留上游 Go CLOCK_BOOTTIME 补丁及完整 Go/模块源码。

Original upstream archives retain attribution and their own terms. Complete APK inputs are distinguished from filtered optional historical host snapshots in the lockfiles. No Sunshine/Foundation/VoidLink/WireGuard/VDD source is represented as our authorship. Source/hash matching does not certify arbitrary hardware or imply legal advice.


2026-12-10 / 0.8.16-rc1: formal wallpaper no longer creates trial exit controls; pointer suppression is scoped to its own client area. Added a local owner/admin-pipe Sunshine PIN dialog with explicit pending-request selection, current-host certificate checking and transient optional management credentials. Remote relay actions are unchanged. Added isolated controller/UI/cover regressions. First pairing instructions require the visible-desktop mode before using privacy modes.


2026-12-11 / 1.0.0: remove the standalone draggable blue icon-page return window for every client; retain Android desktop/window controls and validated locked re-entry. Harden relay HTTP framing, JSON object handling, global pairing throttling and worker-bounded TLS handshakes. Require canonical WireGuard public keys. Upgrade Android runtime OkHttp to 4.12.0, Okio JVM to 3.6.0 and Bouncy Castle jdk18on to 1.87; regenerate runtime locks, corresponding source and offline notices. No real session or screen is started by tests or packaging.


2026-12-11 / Android 1.1.0-rc1: add the approved four-tab stream drawer, an in-app docked/floating/resizable 87-key PC keyboard and editable, reorderable local shortcuts with nine UI locales. Existing five session policies, mixer, desktop/window action and quick toolbar remain. Game.java changes handleKeyMultiple from private to protected so the local shortcut editor can consume captured IME events; input packets and native libraries are unchanged. New first-party files are GPL-3.0-or-later. Native-graphics and fake-transport tests do not activate or end a real session. PC/server sources remain 1.0.0.


Formal v1.1.0: project identity is Niguang Remote; Android version/offline notices finalized after operator acceptance. The incremental Game.java change after the 1.0.0 base is patches/moonlight-local-keyboard-1.1.0.patch. This patch is already applied in the supplied vendor tree; do not apply it twice. Windows logic remains 1.0.0. Publication documentation/media and privacy receipts are new; packaging does not deploy a server or change a physical display.
