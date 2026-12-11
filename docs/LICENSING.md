# 开源许可与发布边界 / Licensing and redistribution

本说明帮助区分材料，不替代原始许可文本。根目录 [LICENSE](../LICENSE) 保留 GPLv3 全文；本项目独立新增代码选择 GPL-3.0-or-later。与 Moonlight 等组合后的 Android 应用按 GPL-3.0-only 分发；上游文件、Apache/MIT/BSD/zlib 等依赖仍按自身条款，不把一份总 LICENSE 当成替全部依赖改协议。

| 材料 | 发布时如何处理 |
|---|---|
| 项目源码、修改过的上游 | 保留版权／许可／NOTICE，标记修改，提供可修改源码与必要脚本 |
| 本项目 APK | 同处提供 `niguang-1.1.0-source.zip`、哈希和离线许可；不是只给上游主页 |
| 本项目 Windows 组件 | 同版本项目源码包含其实际源码、资源与构建脚本；组件仍标 1.0.0 |
| 外部宿主／驱动／IPA | 本次不打包二进制；若以后捆绑，重新核对精确二进制、对应源码与许可义务 |
| 公开签名 | APK 内含公开证书以验证签名；私钥不属于应公开的源码，也不能随包提供 |
| 运行配置、隧道、部署身份 | 由新使用者生成，保持私人；不是公共源码依赖 |

可以把符合条件的他人开源内容放进项目，但要逐项遵守许可；开源不意味着可以抹掉作者、重新署为自己的作品，或给接收者加“禁止商用／禁止修改”的额外限制。GPLv3 的源码／二进制分发条件、版权与修改声明以[许可原文](../LICENSE)为准；[GitHub 的 GPLv3 摘要](https://choosealicense.com/licenses/gpl-3.0/)可辅助阅读。

本 APK 的四种 ABI 合计 8 个原生库来自保留的锁定源码，不从未知 APK 拆包。43 组许可在 `third-party/license-index.json` 和 APK 离线说明中；16 个 Java/Kotlin 运行组件、Go 模块及源码映射也有锁文件与哈希。系统库／构建工具和实际随 APK 分发的库分开说明。

Keep equivalent source access while offering the binaries. Retain notices, upstream authorship and the right to modify and redistribute under applicable terms. This independent build is not endorsed by Sunshine, Moonlight, WireGuard, VoidLink or VDD. No warranty. See [THIRD-PARTY-NOTICES](../THIRD-PARTY-NOTICES.md), [MODIFICATIONS](../MODIFICATIONS.md) and the retained original license files.
