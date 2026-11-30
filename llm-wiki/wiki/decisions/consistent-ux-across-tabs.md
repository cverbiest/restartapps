---
type: decision
title: Consistent UX across the tabs
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-10-27
sources: [8d7d829, dc3bd9c, bc2469a, docs/memory/consistent-ux-across-tabs.md]
tags: [ux, grids]
---

# Consistent UX across the tabs

## Decision
Every grid tab looks and works the same: title, intro line, toolbar, a search box on the right, a
grid with a header row, multi-select, a coloured pin or star, double-click to run or open, and
click-to-sort column headers. A tab differs only where its content makes that relevant.

## Context
The user asked for it on 2026-10-27, after noticing that the Workspaces grid looked unlike the others
and that sorting had been added to one grid only.

## Permanence
Permanent. It is a working rule: **when a feature lands on one grid, add it to the others in the same
change**, or ask when it doesn't obviously fit.

## Conventions (settled 2026-11-17, applied in `dc3bd9c`)
- Toolbar buttons are icon plus text label, never icon-only.
- One icon per meaning: Refresh E72C, Restart E8EE, "Edit config file" E8A5.
- A row count ("12 hosts", "3 of 12 hosts" while searching) between the toolbar and the search box.
- Columns after the name are in the secondary text colour.
- The pin column header is "Pin", with one state-aware tooltip.
- Intros say "Double-click … ; pin it to put it on the start page and in the tray".
- F5 refreshes every tab that has a Refresh button (`f812e3b`).

## Consequences
- Every grid keeps its selection when it refreshes, and rows are updated in place
  ([[grid-flicker-on-every-save]]).
- New tabs ([[ssh-hosts]]) were designed against this rule from the start.

## Sources
- `8d7d829`, `dc3bd9c`, `bc2469a`, `f812e3b`
- `docs/memory/consistent-ux-across-tabs.md`
