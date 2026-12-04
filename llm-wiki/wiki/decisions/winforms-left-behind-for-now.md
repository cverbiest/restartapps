---
type: decision
title: The WinForms app is not updated for the new configuration (for now)
created: 2026-11-26
updated: 2026-12-03
status: temporary
decided: 2026-10-27
sources: [8d7d829, docs/superpowers/plans/todo.md, docs/development/README.md]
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
Temporary. The todo item "Update it to the new configuration" is still open. It ends either when
WinForms is updated, or when the [[two-front-ends-trial]] ends with WinForms retired.

## Consequences
The rule in [[core-holds-the-behaviour]] ("different behaviour is a bug") is knowingly broken.

> [!note] Resolved 2026-12-03
> `docs/development/README.md` used to say "both stay current". Since `025e886` it says the WinForms
> app is "behind for now: it still uses app profiles and workspace sessions, and gets no new
> features", matching this decision.

## Sources
- `8d7d829`, `025e886`
- `docs/superpowers/plans/todo.md` ("WinForms app")
- `docs/development/README.md`
