---
type: source
title: Commits 007ea0f to f1b4eb5 (SSH tunnels, Duplicate, zoom refinement)
created: 2026-12-24
updated: 2026-12-24
sources: [007ea0f, 4c5a968, 73c8b21, 220036e, 4d0f8f4, d8532e8, fc1f64d, f1b4eb5]
tags: [rdp, ssh, network]
---

# Commits 007ea0f to f1b4eb5 (2026-12-12 to 2026-12-24)

- **SSH tunnels** ([[ssh-tunnels]]): for RDP sessions (`4c5a968`), on the RDP tab (`73c8b21`), then for
  SSH hosts, as a network mode, with retry and an off switch (`4d0f8f4`).
- **Tunnel follow-up** (`f1b4eb5`): a readable name in the full-screen bar, and the credential saved
  without the port ([[full-screen-bar-shows-the-address-not-the-title]]).
- **Edit on the start page's tile menu** (`007ea0f`): the edit dialogs moved out of their pages into
  `ApplicationEditor`, `RdpSessionEditor` and `SshHostEditor`; `ItemActions.EditAsync` picks one
  ([[start-page-and-favorites]]).
- **Duplicate** on the RDP and SSH tabs (`220036e`): the todo item "add a copy button" really meant
  this ([[rdp-sessions]], [[ssh-hosts]]).
- **Window zoom refinement** (`fc1f64d`): the work described in [[uncommitted-window-zoom-2026-12-17]],
  now committed ([[zooming-a-session-window-in-place]]).
- **A VS Code workspace file** in the repo root (`d8532e8`).
- Skipped: `b4ecdf4`, the previous ingest.

`docs/memory` did not change. Only `todo.md` changed under `docs` ([[todo-list]]).

## Sources
- The commits above, `docs/superpowers/plans/todo.md`
