---
type: concept
title: Remote Desktop Plus (RDP+)
created: 2026-11-26
updated: 2026-11-26
sources: [docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md, docs/memory/tray-is-daily-ui.md, docs/memory/rdp-launcher-plan.md]
tags: [rdp, external]
---

# Remote Desktop Plus (RDP+)

A third-party wrapper around mstsc that the user relied on daily, mainly through its **tray menu**.
It has been **unmaintained since 2018**. Replacing it is the goal of [[rdp-sessions]] ("RDP+ parity").

## What the launcher took from it
- Command-line switches in RDP+ spelling (`/v`, `/i`, `/fit`, `/w /h`, `/title`, `/drives`, `/o`) and
  its exit codes (0, 1, 2, 30, 87).
- Favorites, imported once ([[import-rdp-plus-favorites-from-a-listing]]).
- The tray as the main UI ([[tray-is-the-daily-ui]]).

## What it deliberately did not take
- Credentials, or `/p` and `/pe` with the password on the command line
  ([[rdp-credentials-by-reference]]).
- Coupling to RDP+'s files or state ([[no-import-from-rdp-plus]], later relaxed).

## Sources
- `docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md`
- `docs/memory/tray-is-daily-ui.md`, `docs/memory/rdp-launcher-plan.md`
