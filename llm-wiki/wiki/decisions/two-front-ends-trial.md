---
type: decision
title: Two front ends side by side (WinForms and WinUI 3) as a trial
created: 2026-11-26
updated: 2026-12-24
status: temporary
decided: 2026-10-25
sources: [cdf4c9d, 89bea3b, 8d7d829, docs/superpowers/specs/2026-10-25-winui-side-by-side-design.md, docs/development/README.md]
tags: [architecture, winui, winforms]
---

# Two front ends side by side, as a trial

## Decision
Add a [[winui-app]] (Windows App SDK 2.5.1) next to the existing [[winforms-app]] (Krypton), with
full feature parity and both on the same configuration file. In the spec's words: "WinUI is a trial:
Microsoft promotes it, and the author will keep whichever version they prefer. Neither app may depend
on the other winning."

## Context
The WinForms/Krypton app worked. WinUI 3 is the modern Windows UI stack, and the user wanted to try
it without losing the working app.

## Alternatives considered
None are recorded. The spec left grid controls, MVVM tooling and icons to the builder.

## Permanence
**Temporary by design.** It ends when the user picks one app. The evidence points toward WinUI:
- Since 2026-10-26, every new feature has been built in WinUI only: [[rdp-sessions]], the [[tray]],
  the [[start-page-and-favorites]], [[ssh-hosts]], [[network-status]] and
  [[window-positions-per-monitor-setup]].
- From 2026-10-27 to 2026-12-24 the WinForms app did not see profiles and sessions
  ([[winforms-left-behind-for-now]]).

On 2026-12-24 the user asked whether a parallel release with the WinForms app was still feasible, and
had the shared logic moved into Core (`cdf4c9d`), which makes it so. That is no choice between them yet.

No source says the trial is over. **Open question for the user:** has WinUI won, and should
WinForms be retired?

## Consequences
- [[core-holds-the-behaviour]] made the split possible.
- The shared configuration folder ([[shared-configuration-in-appdata]]) exists because two apps in
  two output folders would otherwise each have their own file.
- [[configuration-live-reload]] keeps the two apps in step when both are open.

## History
- 2026-10-25: decided and built (`89bea3b` and following).
- 2026-10-26: the first deliberate exception to parity ([[rdp-winui-only-for-now]]).
- 2026-10-27: parity given up for profiles and sessions ([[winforms-left-behind-for-now]]).
- 2026-12-24: both apps on the same Core logic again (`cdf4c9d`); WinForms keeps fewer screens.

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- `89bea3b`, `8d7d829`
- `docs/superpowers/specs/2026-10-25-winui-side-by-side-design.md`
- `docs/development/README.md`
