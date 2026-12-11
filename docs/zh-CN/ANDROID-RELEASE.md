> Current release: Android 1.1.0, Windows components 1.0.0. The author accepted 1.1.0-rc1; final changes are version/offline-notice metadata only. Full independent new-deployment coverage is not claimed.

# Android APK 与对应源码发布 · 1.1.0

本次公开包为独立包名 `cn.niguang.launcher.opensource`，不覆盖自用客户端。默认没有部署地址/原证书/密钥/令牌；在“控制 → 设备与连接 → 导入自建部署”导入自己服务器生成的 android-deployment.json，再配对。运行时 HTTPS 使用导入的叶证书 SHA-256 pin、有效期及正常主机名验证；VPN 路由仅允许配置的 PC 地址。更换部署会清除旧身份。公开版导入与远控流程已由作者验收；作者已完成公开版和本次功能候选的验收；其他设备的新部署需分别验证。

## 许可与实际构建内容

组合后的 Android 程序按 **GPL-3.0-only** 分发，谨慎遵循 Moonlight 上游 GPLv3 授权范围；本项目独立新增源码仍按 GPL-3.0-or-later 提供。第三方代码保留自身版权和许可，选择兼容分支不等于替其重新许可。

| 实际内容 | 版本/来源 | 本次采用的许可 | 对应材料 |
|---|---|---|---|
| Moonlight Android / common-c | v12.1 / 固定提交 | GPLv3，上游文件条款保留 | vendor 源码、补丁、修改记录 |
| Mbed TLS 加密后端 | 3.6.8 官方完整发行源码 | 从双许可中选择 Apache-2.0 | 原包、哈希、全部许可/文件头 |
| Opus | 1.6.1 官方完整源码 | BSD 风格许可及专利声明 | 原包、构建配置、COPYING |
| WireGuard Android 非 root Java 与 JNI 桥接 | 1.0.20260102 | Apache-2.0 | 完整上游归档、本地源码模块 |
| wireguard-go 与 Go 模块 | go.mod/go.sum 锁定版本 | MIT / BSD / Apache 等逐项保留 | 10 个完整模块 ZIP、离线 vendor 包 |
| Go 运行时 | 1.24.3 + 上游 CLOCK_BOOTTIME 补丁 | BSD 及保留的第三方条款 | 完整 Go 源码、原始补丁、构建步骤 |
| ENet / nanors / Reed-Solomon / 控制器与 SDL 派生片段 | 固定上游源码 | 各自 MIT / BSD / zlib 等 | 原始文件头、LICENSE、离线声明 |
| Android cpufeatures | 固定 NDK 源文件 | BSD，见 NOTICE | 源文件、NOTICE |
| Java/Kotlin 运行依赖 | 16 个已解析组件 | Apache-2.0 / MIT / BSD 等 | 完整 sources JAR/归档、许可、版本与哈希 |

旧 OpenSSL 1.1.1 与从官方 APK 提取 `.so` 的流程已经退出公开构建。没有将 `libwg.so`、`libwg-quick.so` 等未使用的 root 工具塞入 APK。每个 ABI 仅包含 `libmoonlight-core.so` 与 `libwg-go.so`，四种 ABI 合计 8 个库。Android 的 libc/libm/libdl/liblog 等作为系统库，不把 Android 系统复制进源码包；NDK 工具链所需声明保留在许可材料中。

Mbed TLS 的许可选择依据[上游许可说明](https://mbed-tls.readthedocs.io/en/latest/kb/licensing/how-is-mbedtls-protected/)，Apache-2.0 与 GPLv3 的兼容性见 [Apache 官方说明](https://apache.org/licenses/GPL-compatibility.html)。各源码内的实际许可文本优先于摘要。

## 不是“补上几个链接”

`third-party/corresponding-source/` 提供真正的构建输入；三个 source-lock 文件锁定原包 SHA-256。Go 模块同时保留 Go 校验和、完整模块 ZIP 和可离线重建的 vendor 包。上游完整包保留公开测试证书/密钥和测试夹具，它们不属于原部署，不会导入 APK；不能为了表面扫描干净而删除重建所需材料。

`third-party/license-index.json` 锁定 43 组版权/许可材料。APK 的“控制 → 设备与连接 → 开源许可”入口可离线查看全文、权利与无担保说明及对应源码文件名。依赖清单与 SBOM 不把仅用于备份的 Sunshine、VoidLink 等独立宿主/客户端误写成 APK 链接库。

## 构建与复核

使用短的英文源码路径，避免旧版 AGP/部分 Windows 原生工具的非 ASCII 路径限制。需要 Python 3.12+、Git、JDK 17、Android SDK 36/build-tools 35.0.0、NDK 28.2.13676358、CMake 3.31.6、Ninja 与 Go 1.24.3。构建工具由操作者从官方源安装，不随 APK 复制。

```sh
python tools/fetch-android-sources.py
python tools/build-native.py --work-dir OUTSIDE_SOURCE --ndk NDK_PATH --go-root GO_PATH --cmake CMAKE --ninja NINJA
python tools/generate-notices.py
```

随后设置 JAVA_HOME、ANDROID_HOME，运行 `deployment/build-android.ps1 -Unsigned`。Gradle 会核对原生源码收据、8 个库的哈希及许可资产，拒绝过期原生输入；Java/Kotlin 依赖另有 Gradle 锁文件。自己生成并私下备份签名密钥；签名前使用 build-tools 35.0.0 的 `zipalign -P 16` 对齐，签名后运行 apksigner verify 与 zipalign 检查。原签名密钥、服务器 CA 和真实设置不在公开包里。

```sh
python tools/check-android-release.py PATH_TO_APK --report reports/android-compliance-check.json
python tools/package-release.py --output-directory OUTSIDE_SOURCE --name niguang-1.1.0-source.zip --android-corresponding-source
python tools/verify-backup.py OUTSIDE_SOURCE/niguang-1.1.0-source.zip
```

可在另一工作目录重建 ARM64，再比较 `reports/native-build.json` 对应项。本次重建比较的是两份 ARM64 库，不声称整个签名 APK 或所有 ABI 均已独立重现。原生主机测试位于 tests/native，覆盖 AES-GCM/CBC 标准向量、认证失败、填充与 Opus 编解码/丢包补偿。它不代替 Android 真机 VPN、输入与串流验收。

## 同一 GitHub Release 必须一起提供

上传 `niguang-1.1.0-public.apk`、`niguang-1.1.0-source.zip`、`SHA256SUMS` 和中英文发行说明；源码应与 APK 同处可免费访问的位置。不可只给上游主页或把不匹配的旧源码当对应源码。接收者有依许可复制、修改和再分发的权利，不添加“禁止商用/禁止修改”等额外限制。

APK 源码包可不含 8 份独立宿主的可选参考快照；它们不是该 APK 的构建输入。完整项目离线备份另保留这些快照。自动检查与材料整理不构成法律意见，也不能证明所有设备兼容；不同设备和新部署仍需使用者自行验收。GitHub 上传尚未执行。
