# 公开发行隐私复查 · 1.1.0

本次复查针对**干净源码、实际发行 APK、Windows 组件、文档图片和最终源码压缩包**。结果收据见 [privacy-summary-1.1.0.json](../reports/privacy-summary-1.1.0.json)；只有最终 `passed: true` 的收据才表示本轮指定检查全部通过。GitHub 创建／上传另行执行。

## 检查对象与方法

| 对象 | 检查 |
|---|---|
| 源码与锁定依赖归档 | 私人端点／身份指纹、个人路径、非示例地址、私钥格式、运行配置、构建缓存、归档内文件及路径 |
| APK | 解压成员中的原部署指纹、原生库构建路径、8 个库的精确哈希、许可和实际对应源码身份 |
| Windows EXE 与 ZIP | 已知私人指纹、编译机个人路径；随包文件和源码／资源对照 |
| PNG／SVG | 仅使用隔离通用渲染和新绘示意图；检查 EXIF、文本元数据、真实端点和身份痕迹 |
| 最终 source ZIP | 成员清单、逐文件 SHA256、CRC、原生／Android 构建输入及许可完整性 |
| Git 发布边界 | 新历史、忽略运行资料、所有索引中的许可仍可进入 Git；大依赖归档作为匹配 Release 源码附件 |

当前受 ACL 保护的服务运行配置未重新读取；本轮使用已有部署指纹及可读取的本机身份特征比对，不为扫描放宽服务 ACL。私人指纹列表存放在公开目录之外，包含已知原部署信息及可读取的本机身份特征。报告只记录类别和计数，不把被查的秘密值写进收据。发布树不带用户隧道、私钥、令牌、PIN、运行配置、设备序列号、个人路径、日志或私人桌面照片。

## 有意公开保留的内容

- 品牌名 **niguang / Niguang Remote**。
- 用户先前明确要求说明的测试型号 **OPPO Find X8 / iPad Air 8（用户提供的型号名称）**、通用分辨率预设与 **6 Mbps** 带宽经验；这些不含序列号、MAC、真实地址或账号。
- 上游项目、公开链接、原作者版权／许可、源码哈希；不能为脱敏删除合法归属。
- 签名 APK 必需的公开签名证书、公开依赖哈希，以及文档保留地址／通用模板子网。签名**私钥**和原部署证书／身份不公开。
- 哈希锁定上游源码中的公开测试证书／测试密钥可能保留；它们属于公开测试材料，不能当作真实部署凭据。

## 检查的实际边界

没有一组字符串扫描能数学上证明“绝不包含任何秘密”。本次在已知指纹、文件类型、元数据、人工审阅和归档校验范围内提供证据，不检查作者整机的所有文件，也不等于独立线上渗透测试。检测不自动恢复杀毒隔离、不添加排除项、不连接真实服务器，不进行作者远控会话或实体屏操作。

网络控制面沿用记录的 1.0.0 加固范围，参考 [基础安全审查](SECURITY-REVIEW-1.0.0.md)与当前 [SECURITY](../SECURITY.md)。依赖可能有版本／平台适用性告警，应查看随包分析，不能宣传零漏洞。

公开前仅上传指定发布目录和干净源码。若以后意外发布了部署秘密，删除文件并不足够：撤销／轮换对应身份，再处理公开副本和历史。未来截图和 Issue 同样需要脱敏。

English: this is a scoped review of the release tree, actual binaries, documentation media and verified archives, not a proof of universal secrecy or security. Only generic approved model/performance notes, project branding, public upstream attribution and necessary public signing material are intentionally retained. Private fingerprint values and signing/deployment secrets stay outside public artifacts.
