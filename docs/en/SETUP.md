# Detailed self-hosted deployment

Read the [illustrated guide](QUICKSTART.md) first. Release: Android 1.1.0 / Windows components 1.0.0. This is a fresh-deployment procedure, not an in-place migration. Reserved public example addresses and the generic `10.203.0.0/24` template are not working deployment identities.

## Fresh Ubuntu/Debian relay

Prepare root/sudo, apt, systemd, WireGuard kernel support and separate SSH recovery. From the complete source tree:

```sh
python3 deployment/server-bootstrap.py --public-ip YOUR_PUBLIC_IPV4 --check
```

This validates local parameters/code/overwrite conditions, not remote connectivity or firewall readiness. After reviewing the new target and authorizing installation:

```sh
sudo python3 deployment/server-bootstrap.py --public-ip YOUR_PUBLIC_IPV4 --apply
```

The script installs packages, creates identities, services and `/root/niguang-bootstrap-private/`. It refuses existing WG/relay/bootstrap state and is not an atomic rollback tool. Inspect partial failures before retrying. Configure UDP 51820, TCP 18443, restricted VPN forwarding and Windows rules using [server operations](../SERVER-OPERATIONS.md). Do not expose the Sunshine management UI. The fixed subnet is linked to Android validation and peer registration; changing it needs a coordinated review.

## Windows host and installation

Install Sunshine or Foundation Sunshine, WireGuard and VDD from their [upstreams](../DEPENDENCIES.md); verify Desktop streaming, encoder and driver modes. Import and enable your own `remote-windows.conf` as a tunnel service available to SYSTEM. Put the three verified Windows release EXEs in the clean source's `dist/`, or [build](BUILD.md) them.

During local maintenance with recovery access, review and execute as administrator:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File scripts/install.ps1 -TakeOverExisting
```

It stops Sunshine, makes it on-demand and creates NiguangAgent. It refuses an already installed Agent; this is not a generic upgrade command. `deployment/install-windows.ps1` is a disabled legacy entry point.

Keep generated `%ProgramData%\niguang\settings.json`, owner SID, paths and ACLs. Merge only `Url`, `DeviceId`, `Token`, `CertificateSha256` from private `agent-bootstrap.json` into the `Relay` object; preserve all other settings. The exact PowerShell merge example is in [Chinese setup, section 3](../zh-CN/SETUP.md). Save a private protected backup and restart Agent only while idle with local access. Use your own trusted Sunshine installation paths.

## Clients and pairing

Android: install the public APK, import your own `android-deployment.json` under Control → Devices and connection after securely verifying the leaf-certificate pin, then pair. Importing another deployment clears old control/VPN/stream identities and requires no active tunnel. Allow VPN permission; other VPNs can conflict. TLS validity and hostname checks remain mandatory.

Apple: install official VoidLink + WireGuard, import that device's own private tunnel and add the Windows VPN address. Complete Sunshine pairing; coordinate client and host resolution/FPS/bitrate.

![Pairing](../media/pairing.svg)

Keep the physical desktop visible for initial pairing. The eight-digit PC control code authorizes control; the four-digit client Sunshine PIN authorizes streaming. PC Pairing → Sunshine PIN targets the local host API and requires explicit device selection. Unsupported versions use the local host web UI. Temporary management credentials are not saved or uploaded to the relay.

Manually test low-bitrate 30 FPS streaming, input/audio, reconnects, explicit end, locking/re-entry and icon recovery before enabling privacy policies. Choose HEVC only when both ends support it, otherwise use a compatible codec. Wallpaper transitions can expose content. Preserve private configuration and rollback packages; Android upgrades/downgrades obey package, signature and version rules.
