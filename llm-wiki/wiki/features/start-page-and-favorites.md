---
type: feature
title: Start page and favorites (pins)
created: 2026-11-26
updated: 2026-12-24
status: done
sources: [8d7d829, 8d96716, 1ebde29, f812e3b, docs/superpowers/plans/todo.md]
tags: [start-page, favorites, ux]
---

# Start page and favorites

## What the user can do
- **Pin** any [[launch-item]] (action, activity, VS Code workspace, RDP session, SSH host). The pin is
  orange, or a star for workspaces. Pinned items are the **favorites**.
- The **start page** shows the favorites as tiles. Click one to run it.
- **Order** them by dragging a tile, or right-click for move first / earlier / later / last, or unpin.
  The order is stored as `FavoriteOrder` on each item. A new pin goes last. The [[tray]] menu follows
  the same order.
- Right-click also offers **Edit**, the item's own edit dialog (not for built-in actions, `007ea0f`), and
  for RDP sessions "Connect through SSH tunnel…" ([[ssh-tunnels]]).
- Under the heading: [[network-status]] chips and [[host-checks]].
- Refresh button, F5.

## How it works
Favorites are not a separate list: each item carries `Favorite` and `FavoriteOrder`. SSH hosts keep
them in the launcher's config keyed by alias ([[ssh-config-is-the-one-list]]).

## History
- 2026-10-27: start page, pins, tray (`8d7d829`). Ordering (`8d96716`).
- 2026-11-17: network status (`1ebde29`). 2026-11-21: Refresh (`f812e3b`).
- 2026-11-26: host checks (uncommitted).

## Related
[[tray-is-the-daily-ui]], [[consistent-ux-across-tabs]]

## Sources
- [[commits-007ea0f-to-f1b4eb5]]
- `8d7d829`, `8d96716`, `1ebde29`, `f812e3b`
- `docs/superpowers/plans/todo.md` ("Start page")
