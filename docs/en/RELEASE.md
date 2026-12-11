# v1.1.0 release / 正式归档

Project: **Niguang Remote · niguang的远控**. Android **1.1.0** (public package `cn.niguang.launcher.opensource`); Windows components **1.0.0**.

作者已实测通过 Android 1.1.0-rc1 的键盘、侧栏和现有功能。正式 APK 只提升 versionCode／versionName 与离线发行说明；Java 功能代码和八个原生库与已验收候选一致。Windows 功能源码保持 1.0.0，使用本次公开资源编译，不在打包期间安装或切屏。隔离测试与不同使用者的新环境部署验收不是一回事。

The author accepted the RC's application behaviour. Final Android changes are version/offline-notice metadata only; native payloads are unchanged. Windows stays at 1.0.0 logic and is compiled against the included source/resources. Packaging does not install services, change displays or publish GitHub assets.

## Release assets / 同批提供

- `niguang-1.1.0-public.apk`
- `niguang-windows-1.0.0.zip`
- `niguang-1.1.0-source.zip` — exact source/build materials for this release
- `SHA256SUMS.json`, `SHA256SUMS.txt`, `RELEASE.md`, `VERIFICATION.json`
- Optional full offline reference backup: `niguang-source-backup.zip`

首次安装为空配置。自建部署者生成自己的身份，公开包不提供作者的服务器、隧道、令牌、私钥或配对数据。仅上传公开发布目录与干净源码，不能上传父目录或私人回退资料。No usable author deployment is included.

已知范围：作者使用 OPPO Find X8／iPad Air 8；其他设备自行调整分辨率和缩放。6 Mbps 是配置上限和个人经验，不是性能保证；IPv4／IPv6 直连未验收。壁纸转换可能暴露桌面，不能当安全锁屏。详见 README、图文教程和 SECURITY。

License: independent new project source GPL-3.0-or-later; combined APK GPL-3.0-only; retained upstream licenses/notices apply. Distribute matching source alongside the binaries. External Sunshine/WireGuard/VDD installers and VoidLink IPAs are obtained separately.
