---
type: decision
title: Apps are renamed to actions
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-11-03
sources: [95b8b51, docs/superpowers/plans/todo.md]
tags: [actions, configuration]
---

# Apps are renamed to actions

## Decision
An "app" becomes an **action**: either an *application* (the old apps) or a **built-in action**
provided by the launcher itself. The configuration key `"Apps"` becomes `"Actions"` (in activities
too), converted once with a `*.before-actions` backup. The Apps tab is now the Actions tab.

## Context
The launcher needed to run things that are not programs, starting with "Move all windows to the main
display" after undocking. See [[actions]].

## Permanence
Permanent.

## Consequences
- Built-in actions are always listed, but are written to the configuration only while pinned or used
  by an activity. They can't be deleted, only unpinned or taken out of activities.
- Later built-in actions: record and restore window positions
  ([[window-positions-per-monitor-setup]]).
- Script actions (`.ps1`, cmd, wscript…) are never "running", so every click runs them.

## Sources
- `95b8b51`
- `docs/superpowers/plans/todo.md` ("Actions")
