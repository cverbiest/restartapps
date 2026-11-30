---
type: solution
title: Opening an SSH tab in the WezTerm that is already running
created: 2026-11-26
updated: 2026-11-26
attempts: 4
resolved: yes
sources: [f04c088, docs/superpowers/specs/2026-10-29-ssh-hosts-design.md, src/DevWorkspaceLauncher.Core/SshHosts.cs]
tags: [ssh, wezterm]
---

# Opening an SSH tab in the running WezTerm

## Problem
Connect on an [[ssh-hosts]] row should open a **new tab in the WezTerm window already open**, in the
host's `SSH:<alias>` domain ([[wezterm-is-the-default-ssh-client]]), not a second WezTerm.

## Attempts
1. `wezterm connect --new-tab SSH:<alias>`: started a **second WezTerm**.
2. `wezterm start --new-tab --domain SSH:<alias>`: also started a second WezTerm.
3. `wezterm cli spawn --domain-name SSH:<alias>` relying on the CLI's own socket discovery: the CLI
   **picked a dead socket**.
4. `wezterm cli spawn` with **`WEZTERM_UNIX_SOCKET` set explicitly**: works.

The spec sums it up as "Found by trying".

## What worked
- Find the newest running `wezterm-gui` process that has a main window **and** a socket file
  `~/.local/share/wezterm/gui-sock-<pid>`.
- Run `wezterm cli spawn --domain-name SSH:<alias>` with `WEZTERM_UNIX_SOCKET` pointing at that
  socket, then bring its window to the front.
- If WezTerm isn't running or the spawn fails, use `wezterm-gui connect SSH:<alias>` (a new window).

## Gotchas
- Stale `gui-sock-*` files from WezTerm processes that have exited stay on disk. Match the socket to a
  *live* pid.
- The domain only exists because the user's WezTerm config calls `wezterm.default_ssh_domains()`. On a
  machine without that config, the domain name won't resolve.

## Related
[[wezterm]], [[ssh-hosts]], [[wezterm-is-the-default-ssh-client]]

## Sources
- `f04c088`
- `docs/superpowers/specs/2026-10-29-ssh-hosts-design.md` ("WezTerm")
- `src/DevWorkspaceLauncher.Core/SshHosts.cs` (socket lookup)
