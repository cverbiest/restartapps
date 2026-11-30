---
type: decision
title: Core holds the behaviour, the apps hold the UI
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-10-25
sources: [167d7ae, e1bd046, aab0a3c, docs/development/architecture.md]
tags: [architecture]
---

# Core holds the behaviour, the apps hold the UI

## Decision
Everything the launcher *does* lives in the UI-free [[core-library]] (`DevWorkspaceLauncher.Core`).
The front ends ([[winui-app]], [[winforms-app]]) only arrange controls and call Core. Core references
no UI framework, not even `System.Windows.Forms.Message`. The apps never reference each other.

## Context
Two front ends were to run side by side from one configuration (see [[two-front-ends-trial]]).
Without a shared core they would drift apart. The rule is: "if the WinForms and WinUI apps ever
behave differently, that is a bug in one of them".

## Alternatives considered
None are recorded. Before this, all logic lived in the WinForms `Program.cs` (`edad97e` alone changed
about 970 lines of it).

## Permanence
Permanent. It is the stated architecture, repeated in `docs/development/`.

## Consequences
- A new feature goes into Core first, with tests, then into the apps.
- Logging goes through an `Action<string> log` callback, and message texts are part of the behaviour.
- In practice, newer features (RDP, SSH, tray, network status) went into the WinUI app only. Their
  logic still sits in Core, but the WinForms app no longer has parity. See
  [[winforms-left-behind-for-now]].

## History
- 2026-10-25: extraction in `167d7ae`, `e1bd046`, `aab0a3c`.

## Sources
- `167d7ae`, `e1bd046`, `aab0a3c`, `edad97e`
- `docs/development/architecture.md`, `docs/development/README.md`
