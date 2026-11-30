---
type: decision
title: The configuration belongs to one PC; monitors are what change
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-10-31
sources: [docs/memory/laptop-moves-between-monitor-setups.md, 43efc06]
tags: [configuration, monitors]
---

# The configuration belongs to one PC

## Decision
The configuration file does not travel between computers. Per-PC settings (such as
`RdpSigningCertificate`, a certificate thumbprint) may go in it. What *does* change is the
[[monitor-setup]]: the user's laptop is docked in different places with different monitors.

## Context
Claude twice argued from "the config travels between computers": once to keep window placement out
of the config (corrected 2026-10-31), and once to warn about copying the config to other PCs
(corrected 2026-11-11). Both arguments were wrong.

## Permanence
Permanent (a fact about how the user works).

## Consequences
- Anything tied to screens must expect monitors to appear and disappear between runs *and while the
  app sits in the tray*. This shaped [[window-positions-per-monitor-setup]] and the main window
  moving itself back onto a connected monitor.
- The README now says the configuration belongs to one PC (`43efc06`).

## History
- 2026-10-31: first correction. 2026-11-11: second correction.

## Sources
- `docs/memory/laptop-moves-between-monitor-setups.md`
- `43efc06`
