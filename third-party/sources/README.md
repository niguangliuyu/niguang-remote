# Upstream source snapshots / 上游源码快照

The offline source bundle contains files listed in ../source-lock.json with exact URLs, sizes and SHA-256. These archives are intentionally Git-ignored; use ../../tools/fetch-sources.py to retrieve locked bytes. Keep upstream licenses and notices. Archives are filtered public source snapshots and may contain upstream artwork, author contacts and Git submodule references; those are upstream attribution, not this deployment's identity. Submodule contents are not implied. No official APK, Windows installer or proprietary driver is bundled.


Source snapshots are explicitly filtered: precompiled files, nested archives and public credential fixtures are omitted. The root-level `third-party/source-lock.json` records omissions and both upstream/archive hashes. These are not complete third-party distributions or proof of reproducible official binaries.
