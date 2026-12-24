---
type: concept
title: The todo list
created: 2026-11-26
updated: 2026-12-24
sources: [cdf4c9d, 70c6bb2, docs/superpowers/plans/todo.md, docs/memory/todo-list.md]
tags: [process]
---

# The todo list

`docs/superpowers/plans/todo.md` is the **user's own** working list, tracked in git since 2026-10-26
(`70c6bb2`). Done items get **done** added to the item itself; there is no separate Done section. The
user adds and removes items, so Claude never drops or rewords them.

For this wiki it is the best source of *how features grew*: sub-bullets show rounds of refinement
(e.g. [[network-status]] in about six rounds) and record decisions with dates.

Open items as of 2026-12-24:
- Set up the RDP signing certificate from the app.
- Choose an RDP size preset by monitor setup (per-monitor `Variants` done, `d28f8dc`; window zoom works, confirmed 2026-12-24:
  [[zooming-a-session-window-in-place]]).
- SSH tunnels for the `rdp` command line and VS Code workspaces ([[ssh-tunnels]]). The
  rest of the tunnel work is marked done, "to try".
- Folders as launch items, opened with Obsidian as a vault (e.g. this wiki) (added 2026-12-14,
  `d28f8dc`).
- ~~Update the [[winforms-app]] to the new configuration~~: done in `cdf4c9d`, "to try".
- Activities inside activities.
- Profile-management items (now meaning activities), partly superseded.
- [[browser-integration]].
- [[user-guide]]: a picture of the tray menu (the scripted capture can't open it). The guide itself
  is "started", and the four bugs its screenshots showed are done (`c0e9ba8`).

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- `70c6bb2`, `025e886`
- `docs/superpowers/plans/todo.md`, `docs/memory/todo-list.md`
