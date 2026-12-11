# Desktop capacity and status updates (0.8.17 candidate)

All physical-display modes (visible desktop, black screen, wallpaper and wallpaper trial) use the same measured grid formula:

`columns = floor((workWidth - 12) / horizontalSpacing)`
`rows = floor((workHeight - 12) / verticalSpacing)`
`capacity = columns * rows`

The workspace and spacing are read after target scaling settles. At 1280 x 608 with spacing 75 x 101, the product policy is 80 positions; this is not a Windows hard limit. Above that count the custom paged desktop is used. The fifth session switch, **Always use custom desktop**, forces paging even when native icons fit. Turning it off returns to the automatic capacity policy and does not force the native desktop. It can be changed during a session without restarting streaming or changing resolution. Original icon positions are backed up before display preparation and retained across reconnects for restoration. Capacity shortage falls back before position writes; DPI, backup and Shell errors still fail explicitly.

The icon host can run independently of the physical wallpaper cover. Visible/black/cloned/solo output modes do not load or paint a physical cover. Formal wallpaper and trial behavior remain separate.

Status relay long-poll idle time is capped at 1 second (0.75 seconds while desktop observation is active), regardless of whether the audio panel is open. Android polls status every second, bounds status reads to 5 seconds, reuses TLS contexts for the exact configured certificate pin, and fences out status replies captured during an action once that action completes. Commands retain their request IDs and are never automatically replayed after an uncertain result. TLS hostname and certificate validation remain enabled. Diagnostic request logs contain only request category and elapsed milliseconds.

Isolated tests passed; attended device acceptance remains pending. These changes reduce status delivery delay, not the time Windows itself needs to restore a display. No automated test switches the user's real display. Keep the accepted 0.8.16 build and private runtime configuration available for rollback.

## 中文
所有实体屏模式统一按当前网格公式检查容量。超出容量时启用自绘分页桌面；第五条“始终使用自绘桌面”开启后始终分页，关闭后按容量自动选择。该开关可在远控中修改，不改变串流分辨率。原图标排列在切屏前备份，重连沿用备份，结束后恢复。图标管理与实体屏壁纸遮挡已分离。

中转状态上报等待上限改为 1 秒，安卓状态读取间隔为 1 秒；复用证书固定校验的 TLS 上下文，丢弃操作期间产生的过期状态回包。保留不确定结果时不重复下发命令的保护。电脑实际恢复显示仍需要时间，手机、平板真机体验待用户手动验收。
