---
type: feature
title: Window positions per monitor setup
created: 2026-11-26
updated: 2026-11-26
status: done
sources: [cd0a0e7, 95b8b51, docs/superpowers/plans/todo.md, docs/memory/laptop-moves-between-monitor-setups.md]
tags: [monitors, windows]
---

# Window positions per monitor setup

## What the user can do
- **Record current positions**: stores where every taskbar window is, once per [[monitor-setup]]
  (for example laptop only, laptop + one or two 27", two 27" with the laptop closed).
- **Restore**: puts open windows back for the monitors connected now. Windows that aren't open are
  skipped.
- Available in Settings (list, record, restore, delete), in the [[tray]] menu, and as two built-in
  [[actions]] that can be pinned or used in an activity.
- Related built-in action: "Move all windows to the main display" (`95b8b51`).

## How it works
- A setup is keyed by the **bounds of the connected monitors and which one is primary**.
- Windows are matched by program and title first, then by program in order.
- Stored in `%LOCALAPPDATA%`, next to `window.json` (the main window's own position), so **not** in the
  shared configuration.
- Restored by hand, not automatically ([[window-positions-restored-by-hand]], status: revisit).

## Status
Done 2026-11-26, "to try on the laptop". It hasn't been tested on the real multi-dock setup yet.

## Related
[[configuration-belongs-to-one-pc]], [[monitor-setup]]

## Sources
- `cd0a0e7`, `95b8b51`
- `docs/superpowers/plans/todo.md` ("Monitor dependant size profile", "Launcher window")
- `docs/memory/laptop-moves-between-monitor-setups.md`
