# 图文上手：从新部署到第一轮远控

版本：项目 v1.1.0 / Android 1.1.0 / Windows 组件 1.0.0。本文的名称与图是通用示例，没有作者的地址、身份、桌面或文件。精确配置与维护动作见 [SETUP](SETUP.md)；第一次配置不要只依靠唯一远控通道。

## 1. 理解三部分

![架构示意](../media/architecture.svg)

PC 上 Sunshine 负责画面编码，本项目 Agent 负责会话／显示／声音策略；Linux 转发 VPN 数据并承接 HTTPS 控制；Android 整合控制与串流，iPad 用外部 VoidLink + WireGuard。Python 控制服务不转码视频。

## 2. 备齐文件与外部组件

同一 Release 下载 APK、Windows ZIP、对应源码和 SHA256。Windows ZIP 只有三个项目程序，不是全组件安装器。按[上游清单](../DEPENDENCIES.md)分别安装 Sunshine／基地版、WireGuard、VDD。虚拟显示驱动和显示模式必须适合自己的显卡与屏幕；不要照抄作者设备的 GPU 名称或分辨率。

## 3. 新 Linux 服务端

在完整源码根目录，先执行只读检查：

```sh
python3 deployment/server-bootstrap.py --public-ip YOUR_PUBLIC_IPV4 --check
```

`YOUR_PUBLIC_IPV4` 是部署者自己的新服务器地址。此命令不访问远端，也不检查云防火墙。确认新机、备份／SSH 恢复通道和安装授权后，才执行：

```sh
sudo python3 deployment/server-bootstrap.py --public-ip YOUR_PUBLIC_IPV4 --apply
```

脚本创建新密钥、证书、令牌和服务；私人输出在 `/root/niguang-bootstrap-private/`。按[服务端运维](../SERVER-OPERATIONS.md)配置云与主机防火墙：TCP 18443、UDP 51820，以及受限的 VPN peer 转发。发生部分安装失败先审阅已生成文件，不能当成可随意重跑的事务脚本。

## 4. Windows 的准备

1. 在 Sunshine 中确认 Desktop 应用能正常工作；确认 VDD 安装正常。
2. 安全交接并导入 `remote-windows.conf`，启用 Windows WireGuard 隧道，确认 SYSTEM 可用的隧道服务运行。
3. 把 Release 的三个 Windows EXE 放到干净源码的 `dist/`，或按 [BUILD](BUILD.md)构建。核对哈希。
4. 在没有活动远控、有本地恢复能力时，由管理员阅读并执行 `scripts/install.ps1 -TakeOverExisting`。它会停止 Sunshine、设为按需并建立 NiguangAgent，不会替你开始远控；已有 Agent 会拒绝安装，升级另走维护流程。
5. 按 [SETUP](SETUP.md)将 `agent-bootstrap.json` 的四个字段合并进私人 Windows `Relay` 配置，保留安装生成的 SID、路径和 ACL。

![实体屏四选项示意](../media/screen-modes.svg)

首次配对选 **显示远控桌面**，保持实体屏可见。不要在还需要输入配对信息时先选择壁纸或黑屏。

## 5. Android：先导入，再分别配对

安装公开 APK，在 **控制 → 设备与连接 → 导入自建部署** 选择自己的 `android-deployment.json`。经可信通道核对证书指纹；没有配置时软件不能连接。首次允许系统 VPN 权限，留意其他 VPN 的冲突。

![八位控制码与四位 PIN](../media/pairing.svg)

先输入 PC 生成的 **八位控制配对码**。开始 Sunshine 配对后，Android 显示 **四位 PIN**；PC 顶部 **配对 → Sunshine 配对 · 四位 PIN** 刷新并选中自己的待配对设备，输入 PIN（保留开头的 0）提交。若宿主版本不支持该接口，按提示使用本机 Sunshine 管理页。配对页的临时管理凭据不保存、不经过中转上传。

## 6. iPad／iPhone：外部客户端

安装官方 VoidLink 与 WireGuard。导入只属于自己的 Apple 设备的 `remote-ipad.conf` 或私人二维码；开启隧道，在 VoidLink 添加 PC 的 VPN 地址，完成四位 Sunshine 配对。本项目没有 iOS 控制应用；先从 PC 面板或已配对的 Android 控制端“为平板启用”，再在 VoidLink 连接。VoidLink 本身不会调用本项目控制中转，后续结束／再次启用仍需保留 Niguang 控制入口。启用前协调双方分辨率、FPS 和码率。不要在公开截图里展示隧道／二维码。

## 7. 检查新工具栏与键盘

![四分区侧栏](../media/sidebar-tools.png)

进入 Android 串流后，拉开右侧栏。四页是 **工具／键盘／开关／音量**；工具页六项动作保留，可通过自定义把任意几项加入横／竖悬浮条。桌面／窗口动作根据实际状态变化，无可操作窗口时禁用。

![键盘设置](../media/sidebar-keyboard.png)

键盘页选择 **电脑键盘**，再选底部展开／悬浮；默认仍是原系统键盘。悬浮模式用顶部握柄移动、右下角缩放。齿轮返回侧栏键盘设置。

![87 键电脑键盘](../media/keyboard-docked.png)

![快捷键编辑](../media/shortcut-editor.png)

在“管理快捷键”里新建、编辑、删除和拖动排序。Ctrl／Shift／Alt／Win 为一次性点选修饰键；自定义名称保留原文，默认名称随语言切换。先在无敏感内容的文本编辑器试按键，不要拿生产文档试验新快捷键。更多见 [KEYBOARD](KEYBOARD.md)。

## 8. 认真区分断流与结束

![会话与重连](../media/session-flow.svg)

由操作者依次验证：首次连接 → 客户端断流 → 60 秒内重连 → 明确结束 → 锁屏后不碰电脑重新启用。观察铺满、清晰度、声音、图标恢复和五个开关。壁纸只是显示方案，启动转换仍可能露出桌面，不能当成安全锁屏。

作者的 OPPO Find X8／iPad Air 8 预设不是全硬件标准。6 Mbps 是服务器配置上限而非恒定实际速率；30／60 FPS 的带宽需要不同。先用自己的低码率与分辨率验证，再调整。没有完成 IPv4／IPv6 直连验收；需要研究直连时请单独制定网络方案。
