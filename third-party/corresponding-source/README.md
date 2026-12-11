# APK corresponding source / APK 对应源码

The matching source ZIP contains the complete, unfiltered upstream archives listed
in native-source-lock.json, android-source-lock.json and go-module-source-lock.json
(all paths relative to third-party/). These are the inputs for the source-built
APK, rather than the optional filtered host/reference snapshots in ../sources/.

Git ignores downloaded archives; run `python tools/fetch-android-sources.py` from
the repository root. The generated WireGuard Go vendor archive remains tracked so
the native build can run with vendored Go modules without network access. Full
original Go module ZIPs are also included in the corresponding-source release.

Upstream archives intentionally retain public test keys/certificates, test binary
fixtures and required notices. They are identified by immutable locked hashes,
are not this deployment's identities, and are never imported into the APK as
configuration. The release scanner checks private fingerprints inside archive
members and rejects deployed private material in first-party files.

完整对应源码包保留上游原始源码及其测试夹具，不再用删掉证书测试数据的参考快照
替代真正的构建输入。应用并不携带这些测试身份。所有修改、Go 时钟补丁、生成步骤、
许可和构建说明随源码提供；编译器/SDK 由构建者另行安装。
