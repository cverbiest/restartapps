---
type: decision
title: The tray is the daily UI
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-10-26
sources: [8d7d829, 7517a05, docs/memory/tray-is-daily-ui.md]
tags: [tray, ux, priorities]
---

# The tray is the daily UI

## Decision
The user's daily interface, as it was with [[remote-desktop-plus]], is the **system tray menu**, not
the main window. The [[tray]] and favorites are a near-term priority.

## Context
The RDP feature plan (a Claude Docs document) put the tray last (Phase 6), because it was ordered by
implementation cost. The user said that was wrong, and that other phase priorities there may be wrong
too (2026-10-26).

## Permanence
Permanent (a fact about how the user works). It also says: **re-check any ordering in the RDP plan
with the user** rather than trusting it.

## Consequences
- The tray, favorites and a start page landed the next day (`8d7d829`).
- Closing the window hides it to the tray. The app runs as one instance. Problems while hidden show
  as a balloon.
- "Start at logon" defaults to *tray only* ([[start-at-logon]], `7517a05`).
- The tray menu follows the favorites' order ([[start-page-and-favorites]]).

## Sources
- `8d7d829`, `7517a05`
- `docs/memory/tray-is-daily-ui.md`
