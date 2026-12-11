# 0.8.18 candidate: rendering and completed-session feedback

Grid policy is unchanged. Native icon capacity is derived from the measured target workspace and Shell grid, not a fixed count of 80. At 1280 x 608, a 75 x 101 grid yields 80 slots; a 75 x 98 grid yields 96 slots. The 86-item native result observed during 0.8.17 testing is consistent with the latter. Both cases have isolated regression coverage.

Paged desktop labels now use grayscale antialiasing on opaque surfaces instead of RGB subpixel GDI text. Icons are requested at 64 x 64 through the Shell image factory on the existing bounded background STA, retaining the old icon fallback if extraction is unavailable. Synthetic full-frame and pixel-coverage tests pass. The reported device-side corruption still requires attended streaming verification; no claim is made that a local bitmap test proves every decoder/encoder path correct.

Streaming completion and deferred icon restoration are separate states. A completed session reports "Remote control ended" even if the original icon layout awaits Windows unlock. Recovery retains its journal, backup, DPI checks and failure protection. Slow recovery IPC runs on one serialized background task so status reads do not wait on it; new topology operations are serialized behind it. Pending restoration still guards a new session until the layout is safe. No test switches the user's real display.

本候选容量公式未变，80 不是固定上限。实测间距不同会得到不同容量。图标恢复与远控结束分开显示；保留锁屏后解锁恢复原排列的安全保护。界面本地绘制测试不能替代手机端串流验收，仍需用户手动启用、断开、重连和结束。
