# Troubleshooting input, video and audio

These are diagnostic clues, not universal root causes.

| Symptom | Check first | Do not assume |
|---|---|---|
| Sticky mouse followed by catching up | Drag a window using the host's local mouse while observing the client; check whether the whole frame stops | A smooth client-local pointer proves smooth remote video |
| Host frametime spikes coincide with stalls | Correlate frame intervals, host processing, capture and encoding load using continuously changing content | Correlation alone identifies a defective encoder |
| Stutter with zero network drops | Frame cadence, repeated frames, capture timing and client presentation queues | Zero dropped frames means uniformly timed frames |
| Worse only during network degradation | RTT, jitter, media loss, route and actual bitrate; compare lower bitrate | A static desktop's low traffic measures available bandwidth |
| Whole-frame shaking / illegible text | Resolution, refresh rate, scaling, interpolation and display-management conflicts | Every visual defect is an input problem |
| Host responds quickly but client lags | Return video path, buffering, decode/presentation; compare local input | Input delivery and video return have the same latency |

## Controlled comparisons

Keep host version, resolution, FPS, codec and bitrate fixed. Keep the client awake and continuously drag a window for 20–60 seconds to distinguish idle power-saving from active playback stalls. Compare host-local input with client input and correlate frametime/network/decode data. Static-desktop update reduction can affect observed FPS and does not alone prove a 60 FPS limit.

Clients normally request 30/60 FPS, but host refresh rate, capability limits and configuration still matter. AV1 requires compatible host encoding and client decoding; it is not a general frametime-spike fix. ×2 interpolation may increase compute cost, latency or artifacts and cannot restore real input that was not captured on time. Buffering can smooth jitter while increasing latency. Change one setting at a time and retain a baseline.

Foundation can improve particular capture/display/input cases, but a short smooth test after switching versions does not prove sustained stability. Compare independent pinned configurations under similar load/network conditions. Host switching interrupts streaming. Avoid competing display, refresh-rate and audio-route managers.

## Audio and restoration

- If local client apps are audible but the remote stream is silent, check the client's playback backend and try Stereo (SDL) if supported. Verify actual host application playback before investigating capture and virtual output routing.
- Application volume and phone/tablet volume are independent. In-app, Windows session, endpoint and client volumes can multiply.
- The streaming client's Play audio on PC option and this project's host-mute preference can both affect speakers. Confirm backend behavior; original Sunshine may defer some changes until the next activation.
- Headphone hot-plugging must revalidate endpoints; restoration should fall back to an available device rather than remain bound to a removed headset.
- A brief idle black screen that recovers on input warrants checking display-off policies, screen saver/lock state, display takeover and streaming state. It does not prove GPU damage. Do not restart display services through your only connection.

## UI and safe reports

Poll updates should change only affected controls. Rebuilding a whole page can cause flicker and lost scroll state. Custom switches must invalidate when checked/drawable state changes. Messages must filter JSON null, blank values and literal "null". These are included repair patterns in this project.

Report public component versions, codec/FPS/generic resolution, reproduction steps, whole-frame versus pointer-only impact, sanitized statistics and approximate timing. Do not attach real IPs, serial numbers, user names, paired identities, tokens, full logs, certificates or private desktop content. Prefer reproduction with fictional test endpoints.
