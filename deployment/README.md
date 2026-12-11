# 部署入口 / Deployment entry points

Read [START_HERE](../START_HERE.md) and [AI_DEPLOYMENT](../docs/AI_DEPLOYMENT.md) first.

| 文件 | 是否改变环境 | 用途 |
|---|---|---|
| `server-bootstrap.py ... --check` | 否 | 本机代码／参数／覆盖条件检查，不是远端网络预检 |
| `server-bootstrap.py ... --apply` | 是 | 新 Linux 服务器首次生成身份并安装服务；需要授权及 root |
| `systemd/` | 模板本身不执行 | Relay 和本机受限 VPN 注册单元 |
| `build-android.ps1` | 编译输出 | Android 构建入口封装；不安装到手机 |
| `install-windows.ps1` | 阻断 | 保留旧入口，不能作为当前安装方式 |

Windows 当前首次安装入口是 [scripts/install.ps1](../scripts/install.ps1)，带 `-TakeOverExisting` 并要求管理员；会停止 Sunshine。完整步骤和参数见[图文教程](../docs/zh-CN/QUICKSTART.md)与[部署](../docs/zh-CN/SETUP.md)。不要直接运行本目录所有脚本。
