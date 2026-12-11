# 从这里开始 / Start here

**新用户只需依次阅读三份文档：** [图文部署](docs/zh-CN/QUICKSTART.md) → [详细部署](docs/zh-CN/SETUP.md) → [操作说明](docs/zh-CN/MANUAL.md)。English: [illustrated setup](docs/en/QUICKSTART.md) → [setup](docs/en/SETUP.md) → [manual](docs/en/MANUAL.md).

## 下载哪些文件 / Release files

| 文件 | 用途 |
|---|---|
| `niguang-1.1.0-public.apk` | Android 公开正式版；首次安装为空配置 |
| `niguang-windows-1.0.0.zip` | Windows 三个项目组件及许可；不是全自动安装器 |
| `niguang-1.1.0-source.zip` | 同版本实际对应源码、依赖源码、补丁和构建说明 |
| `SHA256SUMS.json` / `SHA256SUMS.txt` | 校验下载文件，防止混用版本或传输损坏 |
| `RELEASE.md` / `VERIFICATION.json` | 版本组合、作者验收范围与隔离验证记录 |

在 GitHub 本仓库的 Releases 中获取同一发行的文件。若仅从 Git 下载代码，大的第三方源码归档按版本锁另取；完整离线材料在 source ZIP 中。不要从未知镜像下载带别人部署信息的修改包。

## 准备什么 / Prerequisites

1. 有本地恢复手段的 Windows x64 电脑、可用的硬件编码器，及管理员安装权限。
2. 一个新的 Ubuntu／Debian 服务器和公网 IPv4；已有服务器请走审阅与迁移，不用首次安装脚本覆盖。
3. Android 8.0+ 手机／平板，或使用 VoidLink + WireGuard 的 iPad／iPhone。
4. 从[上游清单](docs/DEPENDENCIES.md)安装 Sunshine／基地版、WireGuard、VDD；本工具没有替你捆绑这些安装器。

AI 助手请读 [AGENTS](AGENTS.md) 和 [AI_DEPLOYMENT](docs/AI_DEPLOYMENT.md)。它们指明脚本、输入／输出文件、风险边界和验收点；不能把示例地址当成真实服务器。

## 第一轮成功标准 / First acceptance

先让 VPN 与控制状态可达，再完成八位控制配对和四位串流配对；**首次配对保持电脑显示桌面**。由操作者启用串流，验证画面、输入、声音；结束后不碰电脑再连一次，接着测 60 秒内重连。之后再测试黑屏／壁纸、锁屏、应用音量和不同分辨率。

应用没有公共账号，也没有内置作者服务器。你需要生成自己的全部身份；任何生成的 bootstrap、隧道、二维码、令牌和证书身份文件都留在私人存储。
