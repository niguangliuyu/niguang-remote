# Changes / 修改摘要

## Unreleased / 待发布维护修正

- Relay: require an actual heartbeat before reporting the PC online or queuing a new command, even when the system monotonic clock starts below 35 seconds. Preserve the exact 35-second expiry and command cooldown; do not rate-limit the first command using a synthetic timestamp of zero.
- Four deterministic clock-boundary regressions reproduce the tag-run failure without sleeping or changing the real machine clock. Android/Windows binaries and the published v1.1.0 assets are unchanged.

## v1.1.0 · 2026-12-11

- Android: approved four-tab stream drawer, docked/floating/resizable 87-key PC keyboard, editable/reorderable shortcuts and nine-language UI. Existing six actions, five policies, volume and desktop/window behaviour retained.
- Accepted 1.1.0-rc1 by the author; final APK changes version/offline notice metadata only. Windows logic remains 1.0.0, with matching source/resources included.
- Publication: bilingual entry pages, illustrated setup, AI deployment runbook, dependency/license map, fresh privacy checks and complete source/archive checksums.
- Server preflight: unprivileged Linux checks report inaccessible deployment paths without crashing; installation still refuses unverified/existing paths, including dangling symlinks. Android/Windows binaries unchanged.
- No automatic session/display actions, server deployment or GitHub publication during packaging.

## v1.0.0

Stable locked re-entry lifecycle; standalone blue icon-page return window removed. Control-plane hardening and Java security dependency updates recorded in the versioned review. Historical details remain in MODIFICATIONS and versioned documents.
