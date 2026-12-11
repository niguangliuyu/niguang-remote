# Architecture and boundaries

The integrated Android client sends HTTPS control requests to a self-hosted service; the Windows Agent polls that service and returns command results. WireGuard connects clients and the Windows host through the server. Sunshine captures/encodes the desktop and exchanges media and input with the streaming client. The control service does not encode or transcode video. Apple clients use WireGuard plus VoidLink separately.

Control commands, mouse input and media have distinct timing paths. A single latency statistic cannot identify every source of stutter. The Windows panel uses a local named pipe to the privileged Agent; do not expose that pipe or management APIs publicly. The VPN registrar accepts constrained public-key requests rather than arbitrary remote shell commands.

Android creates a separate WireGuard identity and protects its local secret storage using Android Keystore. These identities are not shipped in source. Android normally permits one active VPN; check routing compatibility before combining VPN products. Apple streaming settings remain controlled by the external client.

Foundation Sunshine is a third-party fork, not our own streaming engine. Keep original/Foundation configurations and executables separate and run only the selected host. Switching requires a stream reconnect. API, display and audio behavior can change across versions, so compare pinned releases rather than assuming all newer versions are faster.

Host muting uses audio routing or supported backend APIs rather than reducing the captured application's volume to zero. Application volume and client playback volume provide two independent controls; application-internal volume, Windows session volume and endpoint volume may also multiply. Mute-after-session is a separate policy. Device hot-plugging requires revalidating available endpoints and the restoration target.
