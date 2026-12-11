# GitHub 发布执行单 / Publishing v1.1.0

## 1. 项目身份

- Repository: **`niguang-remote`**
- Display name: **Niguang Remote · niguang的远控**
- Release/tag: **v1.1.0**（Android 1.1.0 / Windows components 1.0.0）
- Description / Topics: 可直接使用 [repository-metadata.json](.github/repository-metadata.json)。关键词对应真实功能，便于检索；不保证推荐流曝光。

## 2. 从干净目录建立新历史

只使用本次 `niguang-open-source` 目录。不得上传父目录、私人工作区／回退目录、配置、完整日志、壁纸照片或签名私钥。先运行：

```sh
python tools/check-docs.py
python tools/scan-release.py .
python -m unittest discover -s tests -p 'test_*.py'
git init -b main
git add .
git diff --cached --stat
git diff --cached --check
```

审阅暂存区后再提交。真实 GitHub 用户名、仓库 URL 和提交作者身份由发布者自行配置，不在公共模板内预置。启用仓库 Security 中的 Private Vulnerability Reporting，避免在 Issue 讨论凭据或可利用的真实环境。完整扫描范围见[隐私复查](docs/PRIVACY-RELEASE-1.1.0.md)。

## 3. 同一 Release 上传什么

上传 `niguang-1.1.0-public.apk`、`niguang-windows-1.0.0.zip`、**`niguang-1.1.0-source.zip`**、`SHA256SUMS.json`／`.txt`、`RELEASE.md` 和 `VERIFICATION.json`。APK 内声明的源码文件名必须相同。需要完整离线参考快照时可另外上传 `niguang-source-backup.zip`。不要把某个旧包的源码当作当前对应源码。

大源码归档被 Git 忽略；Release 的对应源码 ZIP 保留实际构建材料。精简 Git 树可依据锁文件重新获取它们。GitHub CI 仅做检查／构建，不含私钥，不自动发布或安装。新账号自行建立仓库并选清楚 public 可见性；本文没有执行这些外部操作。

## 4. 版本与验收口径

作者已真机验收 1.1.0-rc1；正式 Android 1.1.0 只修改版本标签与离线发行元数据，没有再改已验收功能。Windows 仍为 1.0.0 逻辑，以本次公开资源重新编译后随对应源码提供，不在打包时安装到作者电脑。隔离回归与首次外部新部署验收仍有区别。

发行说明保留 OPPO Find X8／iPad Air 8 的个人测试范围、分辨率需调整、6 Mbps 带宽体验、直连未验收及壁纸转换暴露。不能写成全平台／全硬件或绝对安全保证。上游软件、再分发、对应源码及商标边界见[许可说明](docs/LICENSING.md)。

Before publishing, inspect the staged files, verify release hashes and keep source alongside binaries. Publish only the clean source tree and the designated public release assets. Repository metadata is provided, but no GitHub repository, tag or release is created automatically by this packaging work.
