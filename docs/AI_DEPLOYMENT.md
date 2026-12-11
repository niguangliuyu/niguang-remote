# AI-assisted deployment runbook / AI 辅助部署执行单

[English runbook](en/AI_DEPLOYMENT.md) · [中文图文教程](zh-CN/QUICKSTART.md)

This is a file map and staged procedure, not a request to deploy the author's infrastructure. Public examples contain no usable identities. 当前代码面向 Windows x64 + 新 Ubuntu／Debian IPv4 中转；不同子网／现有服务器／直连属于需要单独审阅的方案。

## 0. 建立上下文 / Establish context

读取 [从这里开始](../START_HERE.md)、[依赖](DEPENDENCIES.md)、[中文部署](zh-CN/SETUP.md)或[English setup](en/SETUP.md)。确认 Windows 版本、显卡编码能力、第三方安装路径、Linux 系统、是否新机、可用端口和本地／SSH 恢复通道。**不要询问作者的服务器、令牌或设备配置；部署者生成自己的。**

输出一份阶段计划：目标环境、将修改哪些文件／服务、验证方式、失败时如何恢复。不要把密钥或完整配置写入聊天总结。此仓库不会自动适配所有 Android 屏幕，预设需要由新使用者核对。

## 1. 服务端 / Relay

| 项目 | 精确入口／结果 |
|---|---|
| 只读参数检查 | `python3 deployment/server-bootstrap.py --public-ip <YOUR_PUBLIC_IPV4> --check` |
| 新机安装 | 审阅并得到对应目标的操作授权后，root 执行同命令并用 `--apply` 替换 `--check` |
| 既有部署 | 检测到已有 WG 配置、Relay 配置或 bootstrap 私人目录会拒绝覆盖；另行制定迁移／备份 |
| 控制服务 | `server/relay.py`；TCP 18443 HTTPS |
| 隧道 | UDP 51820，接口 `wg-remote`，模板子网 `10.203.0.0/24` |
| 受限 peer 注册 | `server/mobile_vpn.py`；本机 Unix socket，不是另一个公开 Web 端口 |
| 私人输出 | `/root/niguang-bootstrap-private/`；仅部署者保管，不提交 Git |

`--check` 仅检查本地代码／参数和覆盖条件，**不连接目标服务器，也不证明防火墙、内核、带宽或依赖已满足**。脚本为首次引导，不是原子事务安装器；部分失败时保留日志在私人位置，先检查已经生成的配置／服务，不要盲目删除后重跑。

主机／云防火墙步骤见 [SERVER-OPERATIONS](SERVER-OPERATIONS.md)。不能把 WireGuard AllowedIPs 当成完整防火墙。不要公开 Sunshine 管理页面、SMB/RDP 或私人 bootstrap 目录。

## 2. 私人交接文件 / Private handoff

| 文件 | 交给谁 | 含什么／如何使用 |
|---|---|---|
| `agent-bootstrap.json` | Windows 管理员 | `Url`, `DeviceId`, `Token`, `CertificateSha256`，合并至 Windows 的 `Relay` 对象 |
| `remote-windows.conf` | Windows WireGuard | 电脑自己的隧道身份，导入并按服务账户运行要求安装隧道服务 |
| `android-deployment.json` | Android 所有者 | 导入本应用；包含自己服务的地址及叶证书 pin，不是控制令牌 |
| `remote-ipad.conf` / `ipad-wireguard.png` | Apple 设备所有者 | 该 Apple 设备自己的隧道；二维码同样属于私人材料 |
| `server.crt` | 需要信任／核对证书的管理员 | 与实际 HTTPS 证书关联，应通过可信通道交接 |

重新导入 Android 部署会清除原来的控制／隧道／串流身份。新证书、主机名或部署变更不能通过“忽略 TLS 错误”处理。先重新核对可信文件和证书指纹，再配对。

## 3. Windows

从上游安装并分别验证 Sunshine 或 Foundation Sunshine、WireGuard 与 VDD；配置 Sunshine Desktop 应用。不要把上游安装器放进本项目源码或假定其默认路径相同。

构建入口是 `scripts/build.ps1`。仅获取 Release 三个 Windows EXE 时，放到干净源码的 `dist/` 后核对 SHA256；首次安装入口是管理员 PowerShell 下的 `scripts/install.ps1 -TakeOverExisting`，**会停止 Sunshine 并建立 Agent 服务**，只能在有本地恢复的维护阶段执行。此开关不是允许覆盖已有 Agent 的升级工具。`deployment/install-windows.ps1` 是保留的阻断入口，不用于新部署。

安装会生成 `%ProgramData%\niguang\settings.json` 和 ACL。保留生成的 `OwnerSid`、路径与其他选项，仅合并 `agent-bootstrap.json` 的四个字段到 `Relay`。详见 [SETUP](zh-CN/SETUP.md) 的 PowerShell 示例。更改配置后在待命状态维护 Agent；不要在唯一远控连接里停服务。

## 4. 配对、串流和验收

![Two pairing stages](media/pairing.svg)

先保持实体屏“显示远控桌面”。PC 生成八位控制码，Android 导入自己的部署后完成控制配对；Android 发起 Sunshine 配对时显示四位 PIN，在 PC 顶部“配对 → Sunshine 配对 · 四位 PIN”选择对应设备提交。Apple 端先用外部 WireGuard，再在 VoidLink 添加 PC 的 VPN 地址，完成 Sunshine 配对。

操作者手动开启、断开、60 秒内重连、结束、锁屏后重新启用，观察图标恢复、画面铺满、文字、音量和五个开关。不要以“服务进程存在”代替成功验收。壁纸有转换暴露限制；先用无敏感桌面验收，再选择策略。

## 5. 交付清单 / Completion record

记录组件版本、验证成功的阶段、未测功能、脱敏的分辨率／FPS／码率、回退文件保管位置（私人记录）和服务状态。不要输出密钥、真实 URL、设备序列号或完整配置。确认正常后关闭临时分享渠道，收好自己的密钥。公开 Issue 只放通用参数和最小复现。

For English-speaking assistants: use the same checkpoints with [English setup](en/SETUP.md). Do not infer working credentials from examples, execute a fresh-install script over an existing deployment, auto-activate a remote session, or publish private artifacts. Honour already-granted operator authorization and preserve a rollback path.
