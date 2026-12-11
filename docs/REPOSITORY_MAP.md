# 源码与资料导航 / Repository map

| 目录 | 职责 / Responsibility | 入口 |
|---|---|---|
| `src/` | Windows Agent、面板、显示／音频／图标恢复、壁纸进程 | `Core.cs`, `Agent.cs`, `Launcher.Ui.cs` |
| `android/` | Android 控制 UI、部署导入、HTTPS、语言及音量 | `src/cn/niguang/launcher/` |
| `android-integrated/` | 唯一支持的 Android Gradle 工程、串流侧栏与软件键盘 | `app/build.gradle`, `MobileStreamActivity.java` |
| `server/` | HTTPS 控制中转与受限 WireGuard 注册服务 | `relay.py`, `mobile_vpn.py` |
| `deployment/` | 新机引导、systemd、发布／构建入口 | `server-bootstrap.py`, `README.md` |
| `config/` | 无真实身份的字段／驱动示例，不是运行配置 | `server.example.json`, `agent-settings.example.json` |
| `scripts/` | Windows 编译、显式安装、隔离测试；不是全部都可直接执行 | `build.ps1`, `install.ps1` |
| `vendor/`, `native/`, `patches/` | 修改后的上游、原生构建和补丁 | 原版权／许可必须保留 |
| `third-party/` | 锁定版本、SBOM、许可、完整对应源码；大归档作为 Release 附件 | `dependencies.json`, `android-sbom.cdx.json` |
| `assets/i18n/` | 九语言源表与生成资源 | `source-strings.json`, `translations.tsv` |
| `tests/` | 假后端／临时目录／模型与网络回归，不代表全硬件验收 | Python / Java / C# / native tests |
| `tools/` | 构建、许可生成、脱敏、封包与校验 | `check-docs.py`, `scan-release.py`, `package-release.py` |
| `reports/` | 有明确范围的构建、依赖、隐私及验收记录 | `release-1.1.0.json` |
| `docs/zh-CN/`, `docs/en/` | 部署、操作、构建、分辨率与排障 | `QUICKSTART.md`, `MANUAL.md` |
| `docs/media/` | 通用示意图和隔离原生渲染图；无私人照片 | 教程内嵌引用 |

项目发行 v1.1.0 包含 Android 1.1.0 和 Windows 1.0.0，组件版本不必相同。历史带版本号的审查文档描述当时范围；当前发布入口以 README 与发行说明为准。
