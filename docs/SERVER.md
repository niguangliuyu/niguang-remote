# Server deployment / 服务端部署

Read [中文部署指南](zh-CN/SETUP.md) / [English setup](en/SETUP.md) and the complete manuals. Bootstrap is for a fresh server only; run --check before reviewing --apply. No server is deployed by the archive tools.

普通 Linux 账号可能无法检查 `/root` 等受保护目录。此时 `--check` 返回 `check: incomplete` 和 `uncheckedPaths`，不安装、不生成身份，也不表示服务器为空。管理员应在同一台目标服务器上用 sudo/root 再做只读预检。检测到既有部署仍拒绝覆盖；`--apply` 遇到无法检查的路径也会在任何安装动作前拒绝执行。

An unprivileged Linux account may be unable to inspect protected deployment paths. In that case, `--check` reports `check: incomplete` and `uncheckedPaths` without installing or generating identities; it does not certify a fresh host. An administrator must repeat the read-only preflight with sudo/root on the intended server. Existing deployments remain protected, and `--apply` refuses unverified paths before making changes.
