---
type: decision
title: RDP sessions are built in the WinUI app only, for now
created: 2026-11-26
updated: 2026-11-26
status: temporary
decided: 2026-10-26
sources: [e59e4c8, docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md]
tags: [rdp, winui, winforms]
---

# RDP sessions in the WinUI app only, for now

## Decision
The [[rdp-sessions]] tab is built in the [[winui-app]] only. "WinForms follows once the design
settles." The spec calls it "a deliberate, temporary exception to 'both apps at parity'".

## Permanence
Temporary. It ends when the RDP design settles and WinForms gets the tab, or when the
[[two-front-ends-trial]] retires WinForms. Every later feature followed the same WinUI-only pattern,
so this has become the general direction rather than an exception.

## Sources
- `e59e4c8`
- `docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md`
