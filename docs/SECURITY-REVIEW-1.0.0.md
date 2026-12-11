# 1.0.0 security review / 安全复查

Date / 日期: 2026-12-11. Scope: this project's Windows control boundary, Python relay and VPN registrar, Android deployment/token/TLS handling, runtime dependency inventory and public release payload. This is a focused source review plus isolated regressions, not an independent penetration test or an audit of all third-party C/Go/driver code.

## 发布隐私 / Release privacy

Public builds begin unconfigured. No deployed server, WireGuard/SSH private key, bearer token, Sunshine password, user certificate/private key, APK signing private key, runtime settings, personal wallpaper or device log is intended for publication. Original upstream legal authorship and hash-locked upstream test fixtures are retained; upstream example/test keys are not operator deployment keys. Source and APK scans use an externally held fingerprint set; binary hashes and corresponding-source inventories are verified. A zero-finding scan cannot prove that every possible secret has been found. Public APK signatures contain a public signing certificate, never its private key.

公开版首次启动必须导入使用者自己的部署配置；源码不携带作者的可连接服务或身份。私人回退配置、签名密钥及扫描指纹清单必须放在公开目录之外。不要上传父目录、原开发历史或整台电脑的备份。

## Fixed in this release / 本次修复

* The relay previously performed a TLS handshake in its accept loop. A silent peer could delay all new connections for the handshake timeout. Handshakes now run inside bounded request workers. A local TLS regression keeps a silent peer open while authenticated status and health requests complete.
* Reject duplicate Content-Length/Authorization, Transfer-Encoding ambiguity, oversized/negative lengths, non-object JSON and duplicate JSON keys. Validate privileged registrar and agent payload shapes before dispatch.
* Pairing is short-lived, single-use and hash-checked. Per-address throttling now also has a 32-attempt/10-minute process-wide limit, reducing rotating-address brute-force attempts. This is not persistent across restarts or a volumetric DDoS defense.
* WireGuard registration requires canonical nonzero 32-byte public keys. Alternate Base64 spelling cannot alias a peer to bypass string identity checks.
* Runtime Java dependencies that matched public advisories were upgraded: OkHttp 3.12.13 → 4.12.0; Okio 1.17.5 → Okio JVM 3.6.0; Bouncy Castle jdk15on 1.70 → jdk18on 1.87. Dependency locks, exact source archives, hashes and license notices are updated together. The selected Maven runtime set was queried against OSV; see the machine-readable reports.

## Reviewed boundaries / 已核对边界

* Agent and phone bearer roles are separate; unauthorized callers cannot issue controls, open agent pairing or obtain authenticated status. A phone result lookup must match the command owner's token hash.
* Remote command actions and fields are allowlisted; no remote shell, arbitrary executable/path, host administration password or arbitrary URL operation is exposed by this relay API. Sunshine PIN submission is local owner/admin-pipe only.
* Android control requires HTTPS, exact imported certificate pin, validity and normal hostname checks. Redirects are disabled. Windows control uses an exact configured certificate pin and validity. Importing a different Android deployment clears prior connection identity. Token/private tunnel material uses app-private storage and Android Keystore protection; backup is disabled.
* The Windows service pipe has an explicit owner/SYSTEM/administrator ACL. Service programs and privileged settings must remain in administrator-controlled directories. The root VPN registrar uses a local Unix socket, peer UID checks, a public-key-only schema and subprocess argument arrays.
* No reviewed unauthenticated remote-command-execution or authorization-bypass path was found in this project's control APIs. This conclusion is scoped to reviewed paths and test inputs; it is not a guarantee of no vulnerabilities.

## Remaining limits / 剩余边界

The bundled WireGuard native layer remains built with the pinned upstream Go 1.24.3 toolchain plus its CLOCK_BOOTTIME patch. OSV reports package/version advisories in archived Go modules and the old standard library. The Android import set excludes the flagged module subpackages (SSH, HTML, HTTP/2, Windows-only helpers and text parsers). Source call analysis was run for all four Android architectures: the single reported called-symbol alert, GO-2025-3750, is explicitly Windows-only and is not applicable to these Android builds. Six package-level and 93 module-level alerts had no found call trace. The stripped-binary scan was broader (96 alerts), so its raw total was not treated as actual reachability. See reports/go-vulnerability-applicability.json; unused modules in full corresponding source do not imply those paths are linked or remotely reachable. Do not advertise a clean version-only dependency scan. Updating this native toolchain is a separate rebuild/compatibility task, not silently claimed here.

Python's `http.server` is a small personal-service foundation, not a hardened edge proxy. Keep cloud ingress limited; put rate limits/access controls in front if exposing it widely. Do not expose Sunshine administration or Windows SMB/RDP on the public Internet. The Windows pipe is not a public network API; keep SMB inaccessible to untrusted networks. Configure Sunshine's management-origin policy for local access and turn off unnecessary UPnP/port forwarding. AllowedIPs is routing, not a firewall: restrict WireGuard peers to the required PC streaming ports with host/server forwarding rules.

Paired tokens and tunnel keys grant control by design. Protect imported deployment configuration, the relay TLS private key and PC administrator access. To revoke a lost device: stop the relay/registrar during the maintenance operation, back up their private state, remove that device hash from phones.json, remove its matching peer from registrar state/config and `wg`, then restart and verify access denial. Removing only the phone token does not revoke an already registered WireGuard peer; changing a pairing code does not revoke old tokens.

TLS terminates at the relay, so the self-hosted relay operator is trusted for control/status; this is not end-to-end control encryption against a compromised relay. The review does not validate a user's deployed firewall, operating-system patch level, Sunshine/Foundation binary provenance, native streaming decoder or display driver. Follow upstream security notices and avoid antivirus exclusions for unverified host packages.

本次没有对作者服务器做压力、端口扫描或入侵测试，没有自动启用、断开、重连或结束远控。服务端加固仅进入发行源码；现网服务不会在打包时自动替换。作者已验收 0.8.20 的远控流程；1.0.0 Java 依赖升级后的配对、串流、重连仍需一次用户手动冒烟验收。

References: [OSV](https://osv.dev/), [Go vulnerability database](https://vuln.go.dev/), [OkHttp advisory](https://github.com/advisories/GHSA-3cqm-mf7h-prrj), [Okio advisory](https://github.com/advisories/GHSA-w33c-445m-f8w7), [Python HTTP server limits](https://docs.python.org/3/library/http.server.html), [Sunshine management configuration](https://github.com/SunshineStream/Sunshine/blob/master/docs/configuration.md), [Mbed TLS 3.6.8](https://github.com/Mbed-TLS/mbedtls/releases/tag/mbedtls-3.6.8).
