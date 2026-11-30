---
type: decision
title: mstsc stays the client, but none of its saved state is trusted
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-10-13
sources: [e59e4c8, docs/memory/rdp-launcher-plan.md, docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md]
tags: [rdp, mstsc]
---

# mstsc stays the client, but its saved state is not trusted

## Decision
The launcher never reimplements RDP. It starts [[mstsc]], but every launch writes an **explicit
`.rdp` file**, and it never reads, writes or deletes mstsc's own "Remember me" `TERMSRV/*` entries.

## Context
mstsc keeps defaults and remembered credentials of its own. Relying on them would make launches
depend on hidden state.

## Permanence
Permanent.

## Consequences
- Option resolution is "last wins": built-in preset → session's preset → session fields →
  command-line switches → (later) forced settings such as `keyboardhook:i:1`.
- The generated file always sets the address, screen mode, size, `winposstr`, prompt settings and
  username, but never the password.
- Each generated file could later be **signed** ([[sign-generated-rdp-files]]) and **named after the
  connection** ([[rdp-window-title-shows-a-guid]]).
- `authentication level` is *not* forced to 0, although the RDP plan suggested it, because that
  would hide server-certificate warnings (a builder's call).

## Sources
- `e59e4c8`, `ba273da`
- `docs/memory/rdp-launcher-plan.md`
- `docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md`
