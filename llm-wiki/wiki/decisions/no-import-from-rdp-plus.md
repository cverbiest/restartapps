---
type: decision
title: No import from Remote Desktop Plus
created: 2026-11-26
updated: 2026-11-26
status: superseded
decided: 2026-10-13
superseded-by: "[[import-rdp-plus-favorites-from-a-listing]]"
sources: [docs/memory/rdp-launcher-plan.md, docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md]
tags: [rdp, rdp-plus]
---

# No import from Remote Desktop Plus (superseded)

## Decision
"There's no import/export from RDP+ unless asked. The app has its own credentials and doesn't reuse
RDP+ ones." (brainstorming, 2026-10-13)

## Context
The user wanted to replace [[remote-desktop-plus]] without being coupled to it.

## Permanence
**Superseded** on 2026-10-26: the user asked for an import of sessions and options. The credential
half still holds: RDP+ credential profiles are never imported. See
[[import-rdp-plus-favorites-from-a-listing]].

> [!warning] Contradiction
> `docs/memory/rdp-launcher-plan.md` and the "Decided by the user" list of the RDP spec still say
> "No import from RDP+". The same spec has a later section, "Import from Remote Desktop Plus (added
> 2026-10-26, asked for by the user)". The memory file was not updated.

## History
- 2026-10-13: decided.
- 2026-10-26: superseded by the import (`556ec72` / `622451b` / `5e3561e`).

## Sources
- `docs/memory/rdp-launcher-plan.md`
- `docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md`
