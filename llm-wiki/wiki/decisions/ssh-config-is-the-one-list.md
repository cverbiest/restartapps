---
type: decision
title: ~/.ssh/config is the one list of SSH hosts
created: 2026-11-26
updated: 2026-12-24
status: permanent
decided: 2026-10-29
sources: [f04c088, docs/superpowers/specs/2026-10-29-ssh-hosts-design.md]
tags: [ssh, configuration]
---

# ~/.ssh/config is the one list of SSH hosts

## Decision
The [[ssh-hosts]] tab reads `%USERPROFILE%\.ssh\config` and writes it back. The launcher's own
configuration does **not** keep a second copy of the hosts. It only stores launcher settings
(favorite, order) keyed by alias, and only for hosts that have one. Every `Host` entry is listed,
including git-only aliases, and pinning is the filter. The tab edits only `HostName`, `User`,
`IdentityFile` and, since `4d0f8f4`, `ProxyJump` ([[ssh-tunnels]]).

## Context
VS Code Remote-SSH, WezTerm and plain ssh already read that file. A second list would drift.

## Permanence
Permanent (agreed to the playback, 2026-10-29).

## Consequences
The write side had to be careful, because losing anything the user wrote by hand was an anti-goal:
- A save changes only the lines of the entries that were edited, added or deleted. Comments, blank
  lines, indentation, keyword spelling, `Match` and `Include` lines are kept.
- The file is re-read before every save. If it changed elsewhere, the save is refused and the tab
  reloads.
- Writes go to a temporary file that replaces the original. The first save in a run keeps
  `config.<yyyyMMdd-HHmmss>.bak`.
- A new entry goes *before* any trailing `Host *` and `Match` blocks, because ssh takes the first
  value it finds.
- A renamed or removed alias stays in launcher settings and activities, shown as missing and skipped
  with a log line.

## Sources
- `4d0f8f4`
- `f04c088`
- `docs/superpowers/specs/2026-10-29-ssh-hosts-design.md`
