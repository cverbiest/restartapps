---
type: solution
title: Zooming a session window and keeping it in place
created: 2026-12-17
updated: 2026-12-17
attempts: 2
resolved: partly
sources: [d28f8dc, src/DevWorkspaceLauncher.Core/RdpLauncher.cs]
tags: [rdp, mstsc, window-zoom]
---

# Zooming a session window and keeping it in place

## Problem
A session in a window on a high-resolution monitor should look as it does at 150% (or another zoom).
[[mstsc]] ignores `desktopscalefactor` in a window, so the launcher asks for a remote desktop that is
that much smaller and then uses mstsc's own **Zoom** (system menu) to enlarge the window
([[rdp-sessions]], `d28f8dc`). Zooming grows the window from where it was, so afterwards the window
has to go back to the place and size the size preset planned. On 2026-12-14 the user reported that
the zoom works, but the result is not yet fully what they intend
([[commit-9f01db1-and-uncommitted-2026-12-14]]).

## Attempts
1. **Fixed delay, move only** (`d28f8dc`, 2026-12-14): post the Zoom command, wait 500 ms, then
   `SetWindowPos` with `SWP_NOSIZE`. Only the top-left goes back; the size stays whatever the zoom
   made it.
2. **Wait until the window settles, then place and check** (uncommitted as of 2026-12-17;
   `src/DevWorkspaceLauncher.Core/RdpLauncher.cs` last changed 2026-12-14):
   - before the zoom and after it, wait until the session window keeps the same place and size for
     750 ms (at most 5 s), instead of a fixed delay: mstsc may still be laying out the window when it
     first shows;
   - give the window the planned place **and size** (no more `SWP_NOSIZE`);
   - check the result, within 2 px for the position and 4 px for the size (mstsc rounds the zoomed
     client area to whole remote pixels), and try again up to three times, since mstsc may adjust
     the window once more after a move;
   - if it still doesn't match, log where the window ended up, with its rectangle before and after
     the zoom.

## What worked
Not settled yet. Attempt 2 is work in progress, and the sources don't yet say whether it gives the
intended result. Why attempt 1 fell short is not recorded either: the user only said the result was
not fully as intended. The code comments of attempt 2 point at two causes: timing (mstsc still moving
the window after the fixed 500 ms) and the size being left to mstsc.

## Gotchas
- Don't rely on a fixed delay after sending mstsc a window command: poll the window rectangle until
  it stops changing ([[mstsc-state-is-not-trusted]]).
- Compare window rectangles with a tolerance: the zoomed window snaps to whole remote pixels.
- mstsc offers the Zoom submenu only when Windows scales that screen. Without a matching item the
  launcher logs it and doesn't zoom ([[mstsc]]).

## Related
[[rdp-sessions]], [[rdp-launcher]], [[mstsc]], [[monitor-setup]]

## Sources
- `d28f8dc`
- `src/DevWorkspaceLauncher.Core/RdpLauncher.cs`: `SessionWindow.ZoomAsync`, `SettleAsync`, `Matches`
  (uncommitted as of 2026-12-17)
- [[uncommitted-window-zoom-2026-12-17]]
