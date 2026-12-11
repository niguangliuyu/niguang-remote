# Resolution: personal presets and initial automatic selection

Personal devices are OPPO Find X8 and iPad Air 8 (author-supplied name). Typical phone settings are 1280×608/100%; tablet presets are 1652×1148, 1888×1312 and 2360×1640. These are project choices, not physical display specifications or universal recommendations.

Four geometries interact: usable client viewport after bars/cutouts, Windows virtual-screen pixels/DPI, Sunshine's capture size, and the negotiated encoded output. Mismatched pixels cause scaling, mismatched ratios leave bars, and insufficient bitrate damages text. Explorer capacity also depends on work area, icon spacing and taskbar size. Resolution/DPI alone cannot ensure all icons fit.

Target scaling and capacity checks now use a consistent policy; overflow uses a rendered paginated launcher while retaining native icon-recovery data. It does not create extra Windows virtual desktops. Automatic selection reads existing host VDD modes and landscape viewport/AVC/HEVC 30 FPS decoder declarations; it neither installs drivers nor creates modes. Bounds are width 960–2560, height 608–1920, even dimensions, aspect ratio ≤3 and ≤4,194,304 pixels. Decoder declarations do not guarantee every real workload.

Size is frozen throughout one session and its 60-second reconnect grace. End the whole session before switching devices/sizes. External VoidLink tablet presets do not inherit this Android negotiation. The accepted Foundation reconnect fix uses `dynamic_resolution_follow_display = false` to keep encoded output fixed despite changing initial capture size; verify API/config support in other host versions yourself.

Edit `src/Core.cs` Profiles/mobile compatibility bounds, `src/AdaptiveDisplay.cs`, `android-integrated/app/src/main/java/cn/niguang/launcher/MobileDisplay.java` (selection/compatibility/bitrate), `MobileConnectActivity.java` (viewport/FPS), your VDD modes and external client settings together. Changing labels alone is insufficient. Do not experiment with real topology automatically during a running session.

Universal adaptation is unfinished: bars, lower selections or decoder-capability refusal remain possible. The Control page offers compatibility mode. Other Android hardware needs user tuning; no exhaustive automatic-optimal allocation is promised after this freeze. The 12 Mbps automatic bitrate ceiling is not the bandwidth of the author's 6 Mbps server.
