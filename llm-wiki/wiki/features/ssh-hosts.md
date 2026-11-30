---
type: feature
title: SSH hosts
created: 2026-11-26
updated: 2026-11-26
status: done
sources: [f04c088, f812e3b, docs/superpowers/specs/2026-10-29-ssh-hosts-design.md]
tags: [ssh]
---

# SSH hosts

## What the user can do
- The SSH hosts tab lists every `Host` entry of `~/.ssh/config` (not wildcard ones such as
  `Host *`), with alias, host name, user and identity file.
- Connect (double-click), add, edit (alias, host name, user, identity file), delete, pin, add to
  activity, Refresh / F5 (`f812e3b`).
- Pinned hosts appear on the [[start-page-and-favorites]] and in the [[tray]]. Activities can connect
  them.
- Connect opens a tab in the host's `SSH:<alias>` domain in the running WezTerm, or runs `ssh` in
  Windows Terminal. The choice is in Settings.

## How it works
- `~/.ssh/config` is the only list ([[ssh-config-is-the-one-list]]). The parser keeps the file as
  lines and rewrites only edited entries.
- WezTerm connect: [[opening-a-tab-in-the-running-wezterm]].
- The tab, start page and tray re-read the file when the window is activated, the tab is opened, or
  the tray menu opens.

## History
- 2026-10-29: design. WezTerm was added to it the same day at the user's request.
- 2026-10-30: shipped (`f04c088`).

## Related
[[wezterm]], [[wezterm-is-the-default-ssh-client]], [[launch-item]]

## Sources
- `f04c088`, `f812e3b`
- `docs/superpowers/specs/2026-10-29-ssh-hosts-design.md`
