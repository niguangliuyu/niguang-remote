# 依赖、上游与打包范围 / Dependencies and upstreams

本项目是独立整合工具，不是这些上游的官方发行版；下列公开链接用于确认来源，实际 APK 精确版本／源码哈希以 `third-party/*-lock.json` 和 `reports/` 为准。不要把上游最新版本直接视作本次已验收版本。

| 软件 | 使用位置与用途 | 本包中有什么 | 官方来源 |
|---|---|---|---|
| Sunshine | Windows 采集／编码／串流宿主 | 可选过滤后的参考源码，不捆绑宿主安装器 | [Sunshine](https://github.com/LizardByte/Sunshine) |
| Foundation Sunshine／基地版 | 可选增强宿主，包含该分支的音频／虚拟屏能力 | 可选参考源码，分支接口不能当成原版完全相同 | [AlkaidLab](https://github.com/AlkaidLab/foundation-sunshine) |
| Moonlight Android / common-c | Android 串流、输入与协议基础 | 修改后的源码、补丁、原生构建材料 | [Moonlight Android](https://github.com/moonlight-stream/moonlight-android) |
| WireGuard Android / Go | Android 内置非 root VPN；Linux 中转 | 对应源码、实际 Go 模块、构建与许可 | [WireGuard](https://www.wireguard.com/), [Android source](https://git.zx2c4.com/wireguard-android/) |
| WireGuard Windows | PC 的 VPN 隧道，供 SYSTEM Agent 使用 | 参考源码，不捆绑 MSI／隧道身份 | [Installation](https://www.wireguard.com/install/) |
| Virtual Display Driver | Windows 虚拟显示器与模式 | 参考源码／示例，驱动安装器另取 | [VirtualDrivers](https://github.com/VirtualDrivers/Virtual-Display-Driver) |
| VoidLink | iPad／iPhone 外部串流客户端，需配合外部 WireGuard | 参考源码；不包含 IPA，不是本项目 iOS 客户端 | [VoidLink](https://github.com/The-Fried-Fish/VoidLink-previously-moonlight-zwm) |
| Mbed TLS / Opus / ENet 等 | APK 原生加密、音频与传输 | 锁定对应源码、构建输入和各自许可 | 见 [Android 发布](zh-CN/ANDROID-RELEASE.md) 与锁文件 |
| OkHttp / Okio / Bouncy Castle 等 | APK Java/Kotlin 运行依赖 | 16 项实际运行组件的源码／许可与哈希 | `third-party/android-source-lock.json` |

作者环境使用过原版 Sunshine `v2026.914.233613`、Foundation `v2026.1202`、VDD `25.7.23` 和 Moonlight Android `v12.1` 代码基础。当前 APK 原生层包含 Mbed TLS 3.6.8、Opus 1.6.1；WireGuard Android 锁为 1.0.20260102，Go 工具链 1.24.3 加记录的补丁。完整列表以机器可读材料为准。

第三方虚拟音频／手柄驱动如有需要，按其来源和分发条款单独安装；本项目不捆绑 Valve 或其他厂商的安装器，不宣称本项目有权替它们重新许可。Windows/.NET、Android/SDK/NDK、Linux/Python/systemd 等系统／通用构建工具也不是随 APK 再分发的应用库。

**Included versus external:** modified Moonlight/WireGuard source and actual native/Go/Java corresponding sources are supplied for this APK. Host/driver installers and Apple IPAs are obtained separately. Optional historical source snapshots do not establish binary correspondence for externally downloaded releases. Preserve all upstream authorship and notices; see [licensing](LICENSING.md).
