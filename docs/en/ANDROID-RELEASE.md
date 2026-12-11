> Current release: Android 1.1.0, Windows components 1.0.0. The author accepted 1.1.0-rc1; final changes are version/offline-notice metadata only. Full independent new-deployment coverage is not claimed.

# Android APK and corresponding source · 1.1.0

Independent package `cn.niguang.launcher.opensource`; it does not replace the private client. No deployed address/certificate/key/token is embedded. Import your own server-generated android-deployment.json under Control → Device and connection → Import deployment, then pair. HTTPS checks the imported leaf SHA-256 pin, validity and normal hostname; VPN routing is restricted to the configured PC. Deployment changes clear prior identities. The author accepted the public deployment/import and streaming flow. The author accepted the public flow and the feature RC; new users must still validate their own fresh deployment.

## Licensing and actual payload

The combined Android application is distributed under **GPL-3.0-only**, conservatively following the upstream Moonlight GPLv3 grant. Independently added first-party files remain GPL-3.0-or-later. Third-party copyrights and licenses are preserved; selecting a compatible option does not relicense upstream code.

| Component | Pinned input | Selected terms | Material supplied |
|---|---|---|---|
| Moonlight Android / common-c | v12.1 / pinned commits | Upstream GPLv3 | Vendored source, patches, modification notices |
| Mbed TLS crypto | Official full 3.6.8 release | Apache-2.0 option of its dual license | Original archive, hash, notices/headers |
| Opus | Official full 1.6.1 source | BSD-style and patent terms | Source archive, build configuration, COPYING |
| WireGuard Android non-root Java/JNI | 1.0.20260102 | Apache-2.0 | Full archive and local source module |
| wireguard-go / Go modules | go.mod/go.sum pinned versions | Retained MIT/BSD/Apache terms | Ten full module ZIPs plus offline vendor archive |
| Go runtime | 1.24.3 + upstream CLOCK_BOOTTIME patch | BSD and retained third-party terms | Full runtime source, patch and build steps |
| ENet, nanors, Reed-Solomon, controller/SDL-derived fragments | Pinned sources | Respective MIT/BSD/zlib terms | Original source headers and notices |
| Android cpufeatures | Pinned NDK source files | BSD; see NOTICE | Source and NOTICE |
| Java/Kotlin runtime | Fourteen resolved artifacts | Respective Apache/MIT/BSD terms | Sources, licenses, version/hash locks |

The public build no longer extracts native libraries from another APK or links historical OpenSSL 1.1.1. Unused root-only `libwg.so` / `libwg-quick.so` helpers are absent. Each of four ABIs contains only libmoonlight-core.so and libwg-go.so: eight native libraries. Android libc/libm/libdl/liblog are platform system libraries rather than bundled OS source; applicable NDK toolchain notices are retained.

See the [upstream Mbed TLS licensing explanation](https://mbed-tls.readthedocs.io/en/latest/kb/licensing/how-is-mbedtls-protected/) and [Apache's GPLv3 compatibility statement](https://apache.org/licenses/GPL-compatibility.html). Actual source license texts take precedence over this summary.

## Complete inputs, not homepage links

third-party/corresponding-source contains the real build inputs, pinned by three source-lock files. Go modules retain Go checksums, full original module ZIPs and an offline vendor archive. Complete upstream packages keep public test certificates/keys and fixtures. These are not deployment identities and are not imported into the APK as configuration.

third-party/license-index.json locks 43 notice groups. The offline Control → Device and connection → Open-source licenses screen shows full notices, rights, warranty disclaimer and the corresponding-source filename. The dependency inventory/SBOM distinguishes independent Sunshine/VoidLink reference snapshots from libraries actually linked into this APK.

## Build and verify

Use a short ASCII source path on Windows because the retained AGP/native tooling has non-ASCII path limitations. Requirements: Python 3.12+, Git, JDK 17, SDK 36/build-tools 35.0.0, NDK 28.2.13676358, CMake 3.31.6, Ninja and Go 1.24.3. Operators install build tools through official channels; those executables are not shipped in the APK.

```sh
python tools/fetch-android-sources.py
python tools/build-native.py --work-dir OUTSIDE_SOURCE --ndk NDK_PATH --go-root GO_PATH --cmake CMAKE --ninja NINJA
python tools/generate-notices.py
```

Set JAVA_HOME/ANDROID_HOME, then run deployment/build-android.ps1 -Unsigned. Gradle checks source receipts, native hashes and legal assets and refuses stale native inputs. Java/Kotlin dependency versions are locked. Generate and privately preserve your own signing key. Align with build-tools 35.0.0 `zipalign -P 16` before signing, then verify with apksigner and zipalign. Original private signing keys, server CAs and deployed settings are absent.

```sh
python tools/check-android-release.py PATH_TO_APK --report reports/android-compliance-check.json
python tools/package-release.py --output-directory OUTSIDE_SOURCE --name niguang-1.1.0-source.zip --android-corresponding-source
python tools/verify-backup.py OUTSIDE_SOURCE/niguang-1.1.0-source.zip
```

Rebuild ARM64 in another work directory and compare its two native hashes. This check does not claim independent reproduction of every ABI or the complete signed APK. tests/native covers AES-GCM/CBC known answers, authentication failures, padding, Opus encode/decode and loss concealment. Host tests do not replace real Android VPN/input/streaming acceptance.

## Distribute together in the same GitHub Release

Provide niguang-1.1.0-public.apk, niguang-1.1.0-source.zip, SHA256SUMS and bilingual release notes. Offer matching source through equivalent free access alongside the APK. A homepage link or stale source is insufficient. Preserve recipients' copying/modification/redistribution rights; do not add noncommercial or no-modification restrictions.

The APK source ZIP may omit eight optional independent host/reference snapshots, which are not its build inputs. The full offline project backup retains those separately. Automated checks and material preparation are not legal advice or proof of universal compatibility. The final security dependency update needs an attended smoke test. Nothing has been uploaded to GitHub.
