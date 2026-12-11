# Security / 安全

No deployed credentials are shipped. Generate new identities for every installation and keep private bootstrap material outside Git. Never disable TLS verification to solve certificate problems. Limit firewall exposure, retain separate administration access and review privileged scripts before running them.

发现安全问题时不要在公开 Issue 粘贴可利用的真实端点、令牌、隧道私钥或个人记录。仓库发布后，若启用了 GitHub Private Vulnerability Reporting，请通过其私密渠道报告；未启用时先提出不含敏感细节的联系请求。当前模板不附个人邮箱或服务器联系地址。

Use sanitized minimal reproductions. The release scanner is an additional check, not a guarantee or a substitute for reviewing staged changes and binary/source obligations. If a secret was published, remove it from public assets/history where appropriate and rotate it; deleting a file does not revoke credentials.


1.0.0 review and limits: [security review](docs/SECURITY-REVIEW-1.0.0.md). Locked upstream Go modules/toolchain may still produce version-only vulnerability alerts; consult the applicability notes instead of assuming a zero-alert dependency scan.
