# 1.0.0 正式封档 / Formal release

基于作者已验收的 0.8.20：结束锁屏后可再次远控，60 秒重连及画面尺寸保持，图标备份延续并安全恢复。

* 删除所有客户端中的独立蓝色“← 图标页”浮窗及其拖动代码；保留安卓快捷栏、悬浮条的桌面／窗口功能。
* 更新 Android 网络与证书依赖、许可及匹配源码；加固中转 TLS 调度、HTTP/JSON 解析和配对限额。
* 公开 APK 无预置部署，覆盖安装同签名公开版可保留本机配置；自用 APK 不卸载。

1.0.0 is based on the author-accepted 0.8.20 lifecycle. The standalone blue return tab is removed; Android desktop/window controls remain. Android security dependencies and relay input/concurrency handling are updated. See [security review](SECURITY-REVIEW-1.0.0.md) for evidence and limits.

作者已验收此前公开 APK 的导入与使用流程。本次 Java 依赖升级后，请在发布前手动确认配对身份加载、连接、正常结束锁屏、无需本机解锁再次连接，以及 60 秒内重连。不会自动进行真机操作。保留原 0.8.20 回退程序。

Only publish the clean source and public release assets. Do not upload private deployment/rollback material. No GitHub upload is performed by packaging.
