---
type: decision
title: Window positions are restored by hand, not automatically
created: 2026-11-26
updated: 2026-11-26
status: revisit
decided: 2026-11-26
sources: [cd0a0e7, docs/superpowers/plans/todo.md]
tags: [monitors, windows]
---

# Window positions are restored by hand

## Decision
[[window-positions-per-monitor-setup]] records positions per monitor setup, but restoring them is a
deliberate action (Settings, the tray, or a built-in action in an activity). It does **not** happen
automatically when the monitors change.

## Context
The todo list says "restored by hand, not automatically **done** (to try on the laptop)". No reason is
given.

## Permanence
**Unknown, so marked `revisit`.** The sources don't say whether automatic restore was rejected or just
left for later. Automatic restore would fit [[configuration-belongs-to-one-pc]], which says monitors
change "while the app is in the tray". **Open question for the user.**

## Sources
- `cd0a0e7`
- `docs/superpowers/plans/todo.md` ("Monitor dependant size profile")
