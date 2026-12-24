---
type: decision
title: The WinForms app is not updated for the new configuration (for now)
created: 2026-11-26
updated: 2026-12-24
status: superseded
decided: 2026-10-27
superseded-by: "[[core-holds-the-behaviour]]"
sources: [cdf4c9d, 8d7d829, docs/superpowers/plans/todo.md, docs/development/README.md]
tags: [winforms]
---

# The WinForms app is left behind, for now

## Decision
After app profiles and workspace sessions became activities ([[activities-are-the-only-group]]),
the [[winforms-app]] was not updated. It no longer sees profiles and sessions. The todo list says
"accepted for now, 2026-10-27".

## Context
The tray, favorites and activity editor were built in the [[winui-app]], which had become the daily
UI ([[tray-is-the-daily-ui]]).

## Permanence
**Ended 2026-12-24** by its first trigger: WinForms was updated to the new configuration (`cdf4c9d`).
It was to end then, or when the [[two-front-ends-trial]] retired WinForms.

## Consequences
The rule in [[core-holds-the-behaviour]] ("different behaviour is a bug") was knowingly broken
meanwhile. WinForms still has fewer screens, but what it has behaves like WinUI.

## History
- 2026-10-27: accepted.
- 2026-12-24: ended (`cdf4c9d`).

> [!note] Resolved 2026-12-03
> `docs/development/README.md` used to say "both stay current". Since `025e886` it says the WinForms
> app is "behind for now: it still uses app profiles and workspace sessions, and gets no new
> features", matching this decision.

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- `8d7d829`, `025e886`
- `docs/superpowers/plans/todo.md` ("WinForms app")
- `docs/development/README.md`
