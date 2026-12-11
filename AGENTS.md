# Niguang Remote: repository instructions for coding/deployment assistants

Read `START_HERE.md`, `docs/AI_DEPLOYMENT.md`, `docs/DEPENDENCIES.md` and the relevant language's `SETUP.md` before suggesting installation commands. `docs/REPOSITORY_MAP.md` maps components. The supported Android build root is `android-integrated/`, not the historical manifest under `android/`.

## Deployment contract

- This repository is unconfigured. Documentation public addresses are reserved examples; `10.203.0.0/24` is a generic private template. Ask the operator for their own environment through a private channel; never send their credentials to an external service.
- Inventory first. `deployment/server-bootstrap.py --public-ip <operator-ip> --check` makes no changes and does not prove the target server's packages, firewall or connectivity. `--apply` installs services and creates identities on a fresh host. Confirm the target and operator authorization before applying; do not ask again when the current request already authorizes that exact operation.
- Do not run installers, change an existing server, terminate a session, switch the real display, unlock the host or install a driver as part of a build/test. Initial activation, disconnect, reconnect and end-of-session tests are operator-controlled.
- Keep secrets outside this repository, including private bootstrap output, tunnel configs/QR codes, TLS private keys, signing keys, runtime settings and pairing identities. Report readiness and field names rather than secret values. Never include real endpoints or full logs in public issues or screenshots.
- Preserve configured Windows paths and ACLs. `agent-bootstrap.json` supplies only the four `Relay` fields; it is not a replacement for the whole `settings.json`. The first-install script refuses an existing Agent; upgrades need an explicit rollback plan.
- Control pairing (8 digits) and Sunshine streaming pairing (4 digits) are separate. Keep the host desktop visible for initial pairing, then let the operator choose physical-screen policies.

## Checks and packaging

Use `python tools/check-docs.py` and `python -m unittest discover -s tests -p 'test_*.py'` for portable checks. Follow `docs/zh-CN/BUILD.md` / `docs/en/BUILD.md` for Windows/Android toolchains. Native libraries must be rebuilt from their exact retained sources; never extract them from an unrelated APK.

Preserve licenses, upstream authorship, notices and source locks. Combined Android APK: GPL-3.0-only; independent new project code: GPL-3.0-or-later. Distribute the APK with the named matching source ZIP and checksums. Public signing private keys are intentionally absent; forks use their own identity and cannot overwrite the original signed app without Android's signature rules.

Do not claim universal resolution adaptation, validated IPv4/IPv6 direct connections, guaranteed performance on 6 Mbps, perfect wallpaper concealment or zero vulnerabilities. Hardware acceptance and offline regressions are distinct. Prefer small scoped changes, record component versions, and keep a tested rollback.
