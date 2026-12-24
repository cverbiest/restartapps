---
type: source
title: The uncommitted work of 2026-12-17 (window zoom)
created: 2026-12-17
updated: 2026-12-24
sources: [e50111f, src/DevWorkspaceLauncher.Core/RdpLauncher.cs]
tags: [rdp]
---

# The uncommitted work of 2026-12-17

> Committed since as `fc1f64d` ([[commits-007ea0f-to-f1b4eb5]]).

No new commits after the watermark `d28f8dc`: the only one, `e50111f`, is the previous wiki ingest
itself. The working tree has one change, in `src/DevWorkspaceLauncher.Core/RdpLauncher.cs` (last
changed 2026-12-14, still uncommitted on 2026-12-17). Docs, memory, specs, plans and the todo list
are unchanged.

## Uncommitted as of 2026-12-17
**RDP window zoom: wait until the window settles, then place it and check**
([[zooming-a-session-window-in-place]], [[rdp-launcher]], [[mstsc]])
- `SessionWindow.ZoomAsync` waits until the session window settles before it zooms, and again after
  the Zoom command, instead of a fixed 500 ms.
- It then sets the planned place **and size** (before: only the top-left, `SWP_NOSIZE`), checks the
  result and tries up to three times.
- New helpers: `SettleAsync` polls `GetWindowRect` every 150 ms and counts the window as settled after
  750 ms without change (it gives up after 5 s or when mstsc exits); `Matches` allows 2 px on the
  position and 4 px on the size.
- When the window ends up elsewhere, the log line says where it is, where it should be, and its
  rectangle before and after the zoom.

This is the refinement announced on 2026-12-14 ("works, result being refined"). It is not decided:
it may still change before it is committed ([[no-commit-before-feedback]]).

## Pages created or updated
[[zooming-a-session-window-in-place]] (new), [[rdp-launcher]], [[mstsc]], [[rdp-sessions]],
[[todo-list]], index.

## Sources
- `e50111f` (the previous ingest, skipped)
- `src/DevWorkspaceLauncher.Core/RdpLauncher.cs` (working tree, 2026-12-17)
