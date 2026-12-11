# Third-party notices / 第三方开源说明

The combined Android application is distributed under GPL-3.0-only. Independently
added first-party source remains GPL-3.0-or-later; every upstream file retains its
original grant and copyright. This is an independent project, without upstream
endorsement. Actual license texts and file-specific notices prevail over summaries.

## Android 1.0.0 actual build

All four ABIs use source-built Moonlight/Mbed TLS 3.6.8/Opus 1.6.1 plus source-built
WireGuard Go. No historical OpenSSL 1.1.1 library or root-only helper is packaged.
WireGuard Java comes from the retained Apache-2.0 source module, not an opaque AAR.

| Material / 材料 | Inventory / 清单 |
|---|---|
| Native originals, Go runtime and vendor source | native-source-lock.json |
| Sixteen actual Java/Kotlin runtime artifacts and sources | android-source-lock.json |
| Ten complete Go module ZIPs/checksums | go-module-source-lock.json |
| Forty-three notice groups, including source headers and toolchain notices | license-index.json |
| Machine-readable component inventory | android-sbom.cdx.json |
| Source-to-binary checks and verification boundaries | ../reports/android-compliance-check.json |

All paths in the table are relative to third-party/. APK includes the offline
notice asset through its Open-source licenses screen. Upstream public test keys
and certificates remain inside hash-locked source archives; no deployed identities
are included. Go's upstream CLOCK_BOOTTIME patch is retained, and our explicit CBC
PKCS7 compatibility change is documented in MODIFICATIONS.md and patches/.

本次选择 Mbed TLS 双许可中的 Apache-2.0 分支，与 GPLv3 组合；Opus/ENet/FEC、
Go、Java/Kotlin 等分别保留 BSD/MIT/Apache/zlib 等适用条款。没有把各组件改署名，
也没有因聚合而重新许可独立第三方源码。APK 必须与匹配的完整对应源码一起提供。

## Independent tools and historical references / 独立工具及历史参考

Sunshine, Foundation Sunshine, WireGuard Windows, Virtual Display Driver and
VoidLink are independent upstream projects. Their optional filtered reference
snapshots are listed in source-lock.json and retain licenses in licenses/.
They are not linked APK dependencies. Their installers, drivers and Apple IPAs are
not bundled. Historical OpenSSL 1.1.1q / Opus 1.3 snapshots are provenance references
only and are not the new APK's native build inputs. Original component references
remain in components.json, distinguished from the actual Android SBOM above.

See docs/zh-CN/ANDROID-RELEASE.md / docs/en/ANDROID-RELEASE.md for distribution,
source access and test scope. A source/hash check is not a legal opinion or proof
of real-device compatibility.

## Architecture credits / 架构基础

| Project / 项目 | Role / 用途 | Official source / 官方源码 |
|---|---|---|
| Sunshine | Windows capture, hardware encoding, media and input host / 串流宿主 | https://github.com/LizardByte/Sunshine |
| Foundation Sunshine / 基地版 | Alternative Sunshine branch, runtime audio and display integration APIs used where supported / 可选宿主分支，按版本使用相关接口 | https://github.com/AlkaidLab/foundation-sunshine |
| Moonlight Android + common-c | Android stream negotiation, decode/render and input protocol / 安卓串流基础 | https://github.com/moonlight-stream/moonlight-android |
| Virtual Display Driver | Independent virtual display modes / Windows 虚拟显示器 | https://github.com/VirtualDrivers/Virtual-Display-Driver |
| WireGuard | Windows/Apple tunnels and integrated non-root Android VPN / 各端受限加密隧道 | https://www.wireguard.com/ |
| VoidLink | Recommended independent iPad/iPhone client / 推荐 Apple 外部客户端 | https://github.com/The-Fried-Fish/VoidLink-previously-moonlight-zwm |

Snapshots record specific historical commits, not recommendations to install an old release. Operators must check current upstream releases/security. No proprietary virtual-audio driver, Microsoft runtime, Android SDK/NDK installer or third-party executable is redistributed here. An available compatible output device is still required for private local-mute routing features. File-specific licenses and the actual APK SBOM prevail over this role summary.
