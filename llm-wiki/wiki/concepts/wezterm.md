---
type: concept
title: WezTerm
created: 2026-11-26
updated: 2026-11-26
sources: [f04c088, docs/superpowers/specs/2026-10-29-ssh-hosts-design.md]
tags: [ssh, external]
---

# WezTerm

The user's terminal for SSH. Their WezTerm config calls `wezterm.default_ssh_domains()`, which creates
an `SSH:<alias>` domain for every host in `~/.ssh/config`. Its F6 SSH menu and clipboard-image paste
work through those domains, which is why the launcher opens a tab *in the domain* rather than running
`ssh` ([[wezterm-is-the-default-ssh-client]]).

Useful facts learned:
- Each running `wezterm-gui` has a socket at `~/.local/share/wezterm/gui-sock-<pid>`. Stale ones
  linger.
- `wezterm cli spawn` needs `WEZTERM_UNIX_SOCKET` set to a live socket
  ([[opening-a-tab-in-the-running-wezterm]]).

## Sources
- `f04c088`
- `docs/superpowers/specs/2026-10-29-ssh-hosts-design.md`
