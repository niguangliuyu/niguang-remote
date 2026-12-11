# AI deployment runbook

Read [Start here](../../START_HERE.md), [setup](SETUP.md), [dependencies](../DEPENDENCIES.md) and [AGENTS](../../AGENTS.md). This repository contains no working author deployment. Plan for Windows x64, a fresh Ubuntu/Debian IPv4 relay and an Android control device; iPad/iPhone use an external streaming client, not a native Niguang iOS controller.

## Inventory and authorization

Identify OS versions, encoder/driver compatibility, trusted install paths, fresh versus existing server, cloud/host firewall, SSH/local recovery, device resolutions and who will operate the initial session tests. Obtain operator inputs privately. Report a plan with changes, checkpoints and rollback; never paste full configurations, keys or endpoints into a public issue.

Builds and offline tests do not authorize installing services, replacing a deployed server or changing a real screen. Honour already-granted authorization for a concrete target; do not ask the same question repeatedly. Initial activation, disconnect, reconnect and end tests belong to the operator.

## Relay stage

Run `python3 deployment/server-bootstrap.py --public-ip <YOUR_PUBLIC_IPV4> --check` on the intended new system. This is a local parameter/overwrite check, not remote network validation. After review and target authorization, use root and `--apply` to install. Existing WG/relay/bootstrap files cause refusal. Bootstrap is not an atomic migration/rollback tool; inspect partial failures.

Public ports: TCP 18443 for HTTPS control, UDP 51820 for WireGuard. Review restricted peer forwarding and Windows traffic in [server operations](../SERVER-OPERATIONS.md). A WireGuard AllowedIPs entry is not a full firewall. Never expose the host management UI or private bootstrap directory. The generic subnet `10.203.0.0/24` is linked to client validation and peer registration; arbitrary subnet migration needs coordinated changes.

## Private outputs and Windows stage

| Output | Recipient / role |
|---|---|
| `agent-bootstrap.json` | Windows administrator; four Relay fields only |
| `remote-windows.conf` | PC's own SYSTEM-usable WireGuard tunnel |
| `android-deployment.json` | Android owner; import endpoint and verified leaf pin |
| `remote-ipad.conf` / QR | Apple device owner; private tunnel identity |
| `server.crt` | Administrators needing trusted certificate verification |

Install Sunshine/Foundation, WireGuard and VDD from official sources. Verify Sunshine Desktop and driver modes. Use `scripts/build.ps1` or place verified release EXEs in `dist/`. First installation uses administrator `scripts/install.ps1 -TakeOverExisting`, which stops Sunshine and refuses an existing Agent. Preserve generated `OwnerSid`, paths and ACLs; merge only Url, DeviceId, Token and CertificateSha256 into Relay. See [setup](SETUP.md). Keep a protected backup and restart only while idle with local access.

## Pairing and operator acceptance

![Pairing](../media/pairing.svg)

Keep the physical desktop visible for initial pairing. Eight digits authorize control; four digits authorize Sunshine streaming. Use the PC's local Sunshine PIN page with explicit pending-device selection. Deployment import and certificate rotation require trusted verification and clear prior identities; never bypass TLS validation.

For Apple streaming, enable the tablet session from the PC panel or a paired Android control device, then connect VoidLink. VoidLink does not itself send this project's relay-control commands. Maintain a Niguang control route for ending/restarting sessions.

The operator verifies image/input/audio, disconnect/reconnect within 60 seconds, explicit end, locking/re-entry, icon restoration and each screen/audio policy. Record generic resolution/FPS/bitrate, versions, completed checkpoints and untested features. Do not claim universal geometry, accepted direct IPv4/IPv6 connectivity, guaranteed 6 Mbps performance or perfectly concealed wallpaper transitions.

Keep configuration, keys, QR images, certificates tied to deployments, signing identities and rollback locations in private records. Publish only the clean tree and named release assets; notices and exact corresponding source remain available with binaries.
