---
type: decision
title: WezTerm is the default SSH client; Windows Terminal is a choice
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-10-29
sources: [f04c088, docs/superpowers/specs/2026-10-29-ssh-hosts-design.md]
tags: [ssh, wezterm]
---

# WezTerm is the default SSH client

## Decision
When [[wezterm]] is installed, Connect opens the host in WezTerm. Windows Terminal stays a choice in
Settings (`"SshClient": "WezTerm" | "WindowsTerminal"`, where absent means automatic). Connect opens
a tab **in the host's `SSH:<alias>` WezTerm domain**, not a tab that runs `ssh`.

## Context
The SSH spec first planned Windows Terminal (`wt -w 0 nt ssh <alias>`) and left WezTerm for "later".
The same day, the user asked for WezTerm. Their WezTerm configuration makes an `SSH:<alias>` domain
for every host in `~/.ssh/config`, and its F6 SSH menu and clipboard-image paste only work through
those domains.

## Alternatives considered
- `ssh <alias>` in Windows Terminal: kept as the alternative.
- Plain `ssh` in a WezTerm tab: would bypass the domain features.

## Permanence
Permanent.

## Consequences
Opening a tab in an already running WezTerm took several attempts. See
[[opening-a-tab-in-the-running-wezterm]].

## Sources
- `f04c088`
- `docs/superpowers/specs/2026-10-29-ssh-hosts-design.md` ("WezTerm")
