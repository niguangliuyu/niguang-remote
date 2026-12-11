<p align="center"><img src="assets/niguang.svg" width="88" alt="Niguang Remote logo"></p>

# Niguang Remote · niguang的远控

**为 Android 与 iPad 整理好的自建 Windows 远控工作流。** Sunshine / Moonlight 串流，WireGuard 中转，统一管理电脑显示、声音和会话。

[English](README.en.md) · [从这里开始](START_HERE.md) · [图文部署](docs/zh-CN/QUICKSTART.md) · [使用说明](docs/zh-CN/MANUAL.md) · [AI 部署指南](docs/AI_DEPLOYMENT.md) · [许可与上游](THIRD-PARTY-NOTICES.md)

![Niguang Remote architecture](docs/media/architecture.svg)

**当前正式归档：项目 v1.1.0，Android 1.1.0 / Windows 组件 1.0.0。** 作者已实测通过 1.1.0-rc1；正式 APK 只提升版本号并更新离线发行说明，功能代码与已验收候选一致。发布材料在本地完成准备，GitHub 上传另行执行。无公共服务器、原部署地址、密钥、设备身份或可直接登录的账号。

## 你可能需要它，如果……

- 希望用手机或 iPad 操作自己的 Windows 桌面，并把启用、断流重连、整轮结束区分清楚。
- 希望集中管理实体屏显示方式、结束后锁屏、电脑静音和各应用音量。
- 希望 Android 局内有可自选的快捷悬浮条、桌面／窗口切换，以及完整 87 键电脑键盘。
- 愿意自建服务、安装驱动并按自己的屏幕和网络调整参数。

这是个人使用后整理的开源工具。首次部署需要 Windows、Linux、VPN、证书和 Sunshine 的基础知识；[AI 部署指南](docs/AI_DEPLOYMENT.md)提供文件映射与逐步验收点，**不宣称全设备一键安装、自动穿透或无风险隐私遮屏**。

## 功能与界面

| 能力 | 已实现 |
|---|---|
| 会话 | 待命、启用、断流后 60 秒重连、明确结束、恢复状态提示 |
| 五个开关 | 实体屏关闭、结束锁屏、远控时电脑静音、结束后静音、强制自绘桌面 |
| 电脑画面 | 显示远控桌面、关闭实体屏、壁纸试运行、显示指定壁纸 |
| 声音 | 电脑主音量、逐应用音量／静音、手机自身播放音量 |
| Android 工具 | 触摸／鼠标、右键、任务栏、桌面／窗口、统计、退出串流；可拖动横／竖悬浮条 |
| 键盘 | 系统 IME 或 87 键电脑键盘；底部／悬浮、拖动缩放；自定义与排序快捷键 |
| 桌面与语言 | 网格容不下图标时使用自绘分页启动页；九种界面语言 |

![In-app PC keyboard](docs/media/keyboard-docked.png)

<p><img src="docs/media/sidebar-keyboard.png" width="720" alt="Keyboard settings in the four-tab stream drawer"></p>

图片来自隔离测试的通用界面数据；不含作者桌面照片、应用文件列表、服务器或配对信息。更多图例见[教程](docs/zh-CN/QUICKSTART.md)和[键盘说明](docs/zh-CN/KEYBOARD.md)。

## 从哪里开始

| 你的目的 | 入口 |
|---|---|
| 第一次安装 | [START_HERE](START_HERE.md) → [图文部署](docs/zh-CN/QUICKSTART.md) |
| 让 AI 协助部署 | [AI_DEPLOYMENT](docs/AI_DEPLOYMENT.md) 和 [AGENTS](AGENTS.md) |
| 日常操作／键盘 | [完整说明](docs/zh-CN/MANUAL.md)、[键盘](docs/zh-CN/KEYBOARD.md) |
| 编译或修改源码 | [构建](docs/zh-CN/BUILD.md)、[源码结构](docs/REPOSITORY_MAP.md) |
| 分辨率、重连、壁纸问题 | [分辨率](docs/zh-CN/RESOLUTION.md)、[排障](docs/zh-CN/TROUBLESHOOTING.md) |
| 发布与合规 | [发行说明](docs/zh-CN/RELEASE.md)、[许可边界](docs/LICENSING.md)、[发布流程](PUBLISHING.md) |

Android 推荐本项目 APK；iPad / iPhone 推荐独立项目 [VoidLink](https://github.com/The-Fried-Fish/VoidLink-previously-moonlight-zwm) 配合 [WireGuard](https://www.wireguard.com/install/)。电脑依赖 [Sunshine](https://github.com/LizardByte/Sunshine) 或 [基地版 Foundation Sunshine](https://github.com/AlkaidLab/foundation-sunshine)、WireGuard Windows 与 [Virtual Display Driver](https://github.com/VirtualDrivers/Virtual-Display-Driver)。完整角色、打包范围和版本锁见[依赖说明](docs/DEPENDENCIES.md)。

## 已验证范围与需要知道的限制

- 作者使用 **OPPO Find X8** 与 **iPad Air 8（作者提供的型号名称）**。这些是公开的测试型号描述，不含设备序列号。手机历史预设为 1280×608；其他设备应按实际屏幕修改分辨率／缩放。已有早期自动协商及兼容模式，**不承诺适配全部 Android 硬件**。
- 作者服务器带宽配置上限为 **6 Mbps**，实际用量随 30／60 FPS、分辨率、画面和编码而变；曾在更低码率下获得可用体验，不是带宽或画质保证。Mbps 不是 MB/s；音频、FEC 和 VPN 也有开销。
- 已使用服务器中转；没有完成可宣称支持的 IPv4／IPv6 直连验收。其他使用者可以据此研究直连，本项目不提供自动打洞承诺。
- **壁纸启动转换可能短暂显示桌面。** 不适合要求全程无内容暴露的环境，也不替代锁屏。各种实体屏策略都应先在自己的硬件上观察确认。
- 断流与结束不同：重连期到期恢复虚拟显示可能闪烁。已解锁电脑时可用等待浮窗提前结束；先阅读[会话流程图](docs/media/session-flow.svg)。
- Windows 服务／驱动安装需要管理员权限；Linux 首次引导仅针对新 Ubuntu／Debian 主机，遇到既有配置会拒绝覆盖。首次配对先选“显示远控桌面”，避免挡住四位 PIN。

## 开源与分发

本项目独立新增代码采用 **GPL-3.0-or-later**；组合 Android 应用按 **GPL-3.0-only** 分发，上游保留各自许可与版权。可以依许可使用、修改、商用和再分发；必须保留适用的声明并履行对应源码义务。我们没有给第三方作品重新授权，也不代表任何上游项目。

正式 APK 应和 **`niguang-1.1.0-source.zip`**、许可、校验与发行说明一同提供。源码包包含实际原生／Go／Java 依赖源码与构建材料，43 组离线许可随 APK 提供。Sunshine／基地版、VDD、WireGuard Windows 的安装器和 VoidLink IPA **不捆绑**；从上游获取。可选历史参考源码不等于那些第三方二进制的完整对应源码。

[LICENSE](LICENSE) · [NOTICE](NOTICE) · [第三方声明](THIRD-PARTY-NOTICES.md) · [修改记录](MODIFICATIONS.md) · [隐私发布复查](docs/PRIVACY-RELEASE-1.1.0.md) · [SECURITY](SECURITY.md)

只从本次干净源码目录建立新 Git 历史；不要上传父目录、私人回退包、运行配置、完整日志或签名私钥。软件无担保；安全与隐私检查是有范围的证据，不是绝对无漏洞或绝无秘密的保证。
