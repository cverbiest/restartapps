---
type: feature
title: SSH hosts
created: 2026-11-26
updated: 2026-12-24
status: done
sources: [d6fecd6, 10a3136, f04c088, f812e3b, c373334, docs/superpowers/specs/2026-10-29-ssh-hosts-design.md]
tags: [ssh]
---

# SSH hosts

## What the user can do
- The SSH hosts tab lists every `Host` entry of `~/.ssh/config` (not wildcard ones such as
  `Host *`), with alias, host name, user and identity file.
- Connect (double-click), add, edit (alias, host name, user, identity file, SSH tunnel), delete, pin, add to
  activity, Refresh / F5 (`f812e3b`).
- **Copy key** (`c373334`) does what `ssh-copy-id` does, which Windows' OpenSSH lacks: it adds the
  host's identity file `.pub` (or the first default key: ed25519, ecdsa, rsa) to the host's
  `~/.ssh/authorized_keys`, unless it is already there. ssh asks for the password once, in a console
  that stays open on failure. The host needs a POSIX shell. `SshCopyId` in Core, tested.
- **SSH tunnel** (`4d0f8f4`): `ProxyJump` in `~/.ssh/config`, or the tunnel mode of the host's network
  ([[ssh-tunnels]]).
- **Duplicate** (`220036e`) copies the whole entry (Port, forwards, …) and the network, below the original.
- Pinned hosts appear on the [[start-page-and-favorites]] and in the [[tray]]. Activities can connect
  them.
- Connect opens a tab in the host's `SSH:<alias>` domain in the running WezTerm, or runs `ssh` in
  Windows Terminal. The choice is in Settings.
- A host can need a network (Network on the toolbar, a Network column); launching it without
  that network asks first ([[network-requirements]]). The grid has column filters
  ([[grid-search-and-filters]]). (`d6fecd6`, `10a3136`)

## How it works
- `~/.ssh/config` is the only list ([[ssh-config-is-the-one-list]]). The parser keeps the file as
  lines and rewrites only edited entries.
- WezTerm connect: [[opening-a-tab-in-the-running-wezterm]].
- The tab, start page and tray re-read the file when the window is activated, the tab is opened, or
  the tray menu opens.

## History
- 2026-10-29: design. WezTerm was added to it the same day at the user's request.
- 2026-10-30: shipped (`f04c088`).
- 2026-12-05: Copy key (`c373334`).

## Related
[[wezterm]], [[wezterm-is-the-default-ssh-client]], [[launch-item]]

## Sources
- [[commits-007ea0f-to-f1b4eb5]]
- `f04c088`, `f812e3b`, `c373334`
- `src/DevWorkspaceLauncher.Core/SshCopyId.cs`
- `docs/superpowers/specs/2026-10-29-ssh-hosts-design.md`
- `d6fecd6`, `10a3136`
