# 服务端运维要点 / Relay operations

首次引导脚本适用于新的 Ubuntu／Debian 主机，需要 root、Python 3、apt、systemd 和支持 WireGuard 的内核。包依赖由脚本安装，云／主机防火墙需要管理员按环境配置。使用前阅读 `deployment/server-bootstrap.py`，不要在现有部署上实验。

| 边界 | 需要什么 |
|---|---|
| 公网入口 | UDP 51820 为 WireGuard，TCP 18443 为 HTTPS 控制服务；SSH 仅按自己的管理策略开放 |
| VPN 转发 | 按接口与 VPN 地址限制 Windows 与已授权手机／Apple peer 双向流量；别无差别开放 VPN 到服务器／内网的所有服务 |
| Windows | 允许需要的 Sunshine 媒体／输入流量来自 VPN；管理页面仅按上游本机管理设置使用 |
| 服务 | `wg-quick@wg-remote`, `niguang-mobile-vpn`, `niguang-relay` |
| 数据 | `/var/lib/niguang/`, `/var/lib/niguang-vpn/`, `/etc/wireguard/wg-remote.conf`；私人备份 |

只读检查可由管理员执行 `systemctl status niguang-relay niguang-mobile-vpn wg-quick@wg-remote`，及查看不带私钥输出的 `wg show wg-remote latest-handshakes`。不要将未经脱敏的 `wg showconf`、配置、日志或 bootstrap 内容发到 Issue。

HTTPS 叶证书 pin 需要与证书实际 DER SHA-256 相符，还要满足证书有效期与主机名检查。轮换证书会影响客户端；先计划如何安全分发新 pin。首次引导当前使用自签名证书和固定模板子网，不提供任意网络的自动迁移。

此项目不替你配置所有云厂商防火墙，也没有保证一个可粘贴的 iptables 命令适合所有系统。请在保留 SSH 回退通道时配置最小访问规则，验证同接口 peer 转发和返回路径。默认没有 IPv4／IPv6 直连／打洞验收结论。

Bootstrap is not a migration or atomic rollback tool. Review existing files/services after a partial failure; do not delete generated identities blindly. Keep your firewall, WireGuard state, TLS identities and relay data in a private backup, with retention and revocation appropriate to your deployment.
