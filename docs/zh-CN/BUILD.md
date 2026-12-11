# 从源码构建

构建不会自动部署服务器或安装 Windows 服务。请只在自己的私人开发副本配置真实端点；干净公开树保留未配置状态。公开 APK 与匹配的对应源码作为单独附件，见 [RELEASE](RELEASE.md)。

## Windows

需要 x64 Windows、Windows PowerShell 5.1、.NET Framework 4.x 自带的 C# 编译器，以及 Python 3.10+。无需把 Android SDK 或驱动二进制放入 Git。

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/build.ps1
python -m unittest discover -s tests -p 'test_*.py'
python tools/scan-release.py .
```

产物在忽略目录 `dist/`，包括 Agent、面板、壁纸组件及隔离测试程序。构建脚本不会安装/重启服务，不会改变当前显示或音量。它运行的是临时目录/模拟后端测试，不运行真机接管测试。

首次安装采用分步方式：自行安装并验证 Sunshine、WireGuard、VDD，配置 Sunshine 的 Desktop 应用；导入为新电脑生成的隧道；核对 `scripts/install.ps1` 后以管理员执行，安装本项目 Agent/面板；再把私有 Relay 配置写入受限的 ProgramData 设置。`config/agent-settings.example.json` 只演示字段，实际绝对路径由本机生成。不要将已有电脑的整个 settings.json 搬到另一台电脑。`scripts/setup.ps1` 会请求提升权限和安装，不属于构建检查步骤。

## Android

请按 [Android 发布与构建说明](ANDROID-RELEASE.md) 从锁定源码构建，旧 APK 原生库提取入口已禁用。公开包使用独立包名，源站配置不随包分发。



运行配置在安装后导入；不要改 MobileDeployment.java 或内置 CA。Android 唯一支持的构建入口为 android-integrated/，android/ 下历史 Manifest 不是单独构建工程。见 [MANUAL](MANUAL.md)。
