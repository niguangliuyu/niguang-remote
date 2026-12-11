# 自建部署详细步骤

先读[图文教程](QUICKSTART.md)。当前正式归档为 Android 1.1.0 / Windows 组件 1.0.0。只针对新部署介绍；已有服务器／Agent 应另做迁移与回退方案。文档公网地址 `192.0.2.10` 是保留示例，`10.203.0.0/24` 是通用私网模板，没有可用作者身份。

## 1. Linux 新服务器

准备 Ubuntu／Debian、root／sudo、apt、systemd、WireGuard 内核支持，以及独立 SSH 恢复通道。从完整源码根目录执行：

```sh
python3 deployment/server-bootstrap.py --public-ip YOUR_PUBLIC_IPV4 --check
```

`--check` 只检查当前主机上的参数／代码／覆盖条件，不是远端网络探测。新机确认后由操作者显式执行：

```sh
sudo python3 deployment/server-bootstrap.py --public-ip YOUR_PUBLIC_IPV4 --apply
```

脚本安装依赖、建立服务用户，生成新的 WG 密钥、TLS 证书和 Agent 令牌，创建 systemd 服务及私人引导文件。发现既有 `/etc/wireguard/wg-remote.conf`、Relay 配置或私人输出目录时拒绝覆盖。它没有事务式自动回滚；失败后先审查现状。

按[服务端运维](../SERVER-OPERATIONS.md)配置云和主机防火墙。公网需要 UDP 51820、TCP 18443；VPN peer 转发与 Windows 放行另行限制。不要暴露 Sunshine 管理端口。模板子网和 Android 注册／校验相互关联，更换时需要统一审阅，不是只改一行。

## 2. Windows 安装前

从[官方来源](../DEPENDENCIES.md)分别安装 Sunshine 或 Foundation Sunshine、WireGuard 和 VDD；核对签名与版本。确认 Sunshine Desktop 应用和显卡硬件编码可用、VDD 模式正确。导入私人输出的 `remote-windows.conf` 并启用隧道服务，确认 SYSTEM 服务能使用对应网络。

准备有本地恢复能力的维护时段。Release 的三个 Windows EXE 放到干净源码的 `dist/`，或按 [BUILD](BUILD.md)构建。`scripts/install.ps1` 要求管理员、`-TakeOverExisting` 且无已安装 NiguangAgent；它会停止 Sunshine、设为手动按需启动并建立 Agent 服务。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/install.ps1 -TakeOverExisting
```

**此命令是安装动作，不是构建检查。** `deployment/install-windows.ps1` 为旧版阻断入口，不能替代它。双宿主可选脚本会停服务和串流，初次部署不需要运行。

## 3. 合并私人 Relay 配置

安装生成 `%ProgramData%\niguang\settings.json` 和受限 ACL。`agent-bootstrap.json` 仅含 `Url`, `DeviceId`, `Token`, `CertificateSha256`，不能覆盖整个 settings。下面示例只在你自己的电脑、无活动远控时由管理员执行：

```powershell
$bootstrapPath = Read-Host '输入你私有 agent-bootstrap.json 的完整路径'
$bootstrap = Get-Content -Raw -LiteralPath $bootstrapPath | ConvertFrom-Json
$settingsPath = Join-Path $env:ProgramData 'niguang\settings.json'
$beforePath = Join-Path $env:ProgramData 'niguang\settings.before-relay.json'
Copy-Item -LiteralPath $settingsPath -Destination $beforePath
$settings = Get-Content -Raw -LiteralPath $settingsPath | ConvertFrom-Json
$relay = [ordered]@{
    Url = $bootstrap.Url
    DeviceId = $bootstrap.DeviceId
    Token = $bootstrap.Token
    CertificateSha256 = $bootstrap.CertificateSha256
}
$settings | Add-Member -NotePropertyName Relay -NotePropertyValue $relay -Force
$settings | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $settingsPath -Encoding UTF8
Restart-Service -Name NiguangAgent
```

这会重启 Agent，因此必须待命并保留本地控制。备份仍在受保护的 ProgramData 目录，不能上传。若 Sunshine 不在默认安装路径，按实际受信任目录修改对应配置，不复用别人的路径或 OwnerSid。核对代理状态和 HTTPS 证书验证成功后再配对。

## 4. Android 与 Apple

Android 安装公开 APK，在“控制 → 设备与连接 → 导入自建部署”导入自己的 `android-deployment.json`。核对 `ControlUrl`、实际叶证书 DER SHA-256、`PcHost` 和 `TunnelEndpoint`。文件仅通过可信渠道交接；导入他人的配置相当于信任其服务器。首次允许 VPN，留意系统同时只能使用一个活动 VPN 等限制。

导入部署仅限无活动隧道／结束远控之后；换部署会清除旧令牌、手机 VPN 私钥和串流配对缓存。证书 pin 还需满足有效期和正常主机名校验；没有忽略 TLS 错误的开关。

iPad／iPhone 从官方安装 VoidLink 和 WireGuard，导入该设备自己的 `remote-ipad.conf`，添加 Windows VPN 地址并完成 Sunshine 配对。不要把二维码、隧道内容或设备身份公开。

## 5. 两次配对与验收

![配对](../media/pairing.svg)

PC 先选“显示远控桌面”，完成八位控制码配对，再由操作者启用并进行四位 Sunshine PIN 配对。PC 顶部“配对 → Sunshine 配对 · 四位 PIN”只向本机受信任管理接口提交；明确选择自己的设备，不会自动猜选。版本不支持时使用本机管理页。

初次用较低码率、30 FPS 测试；HEVC 仅在双方支持时选择，否则用兼容编码。验证输入、声音、图标恢复、断开重连、结束锁屏后再次连接，再选择壁纸／黑屏与更高帧率。壁纸有转换暴露限制。回退程序、自己的配置与签名身份保留在私人存储；公开 APK 只能按 Android 包名／签名／版本规则覆盖或回退。
