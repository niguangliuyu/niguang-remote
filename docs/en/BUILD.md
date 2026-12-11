# Building from source

Building does not deploy servers or install services. Import runtime endpoints after installation; keep all deployed data outside the public source tree. The public APK and matching source are separate release assets; see [RELEASE](RELEASE.md).

## Windows

Use x64 Windows, Windows PowerShell 5.1, the .NET Framework 4.x C# compiler and Python 3.10+. No Android SDK or driver installer belongs in Git.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/build.ps1
python -m unittest discover -s tests -p 'test_*.py'
python tools/scan-release.py .
```

Outputs go to ignored `dist/`: Agent, panel, wallpaper helper and isolated tests. The build does not install/restart services or change displays/audio. It runs temporary-data/mock-backend tests, not live takeover tests.

For a new installation, separately obtain/verify Sunshine, WireGuard and VDD, configure Sunshine's Desktop application, import the new PC's tunnel, then review and run `scripts/install.ps1` as administrator. Configure private Relay settings in protected ProgramData storage. `config/agent-settings.example.json` is illustrative; machine-specific paths are generated locally. Do not migrate an entire deployed settings.json to another PC. `scripts/setup.ps1` requests elevation and installs software; it is not a build check.

## Android

Follow [Android build/release instructions](ANDROID-RELEASE.md) to build from locked source. APK extraction is disabled. The public package has a separate ID and no deployed endpoint.



Runtime deployment is imported after installation; do not edit MobileDeployment.java or embed a CA. The supported Android entry point is android-integrated/, not the historical android/AndroidManifest.xml. See [MANUAL](MANUAL.md).
