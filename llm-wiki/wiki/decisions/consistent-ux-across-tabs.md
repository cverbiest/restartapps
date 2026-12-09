---
type: decision
title: Consistent UX across the tabs
created: 2026-11-26
updated: 2026-12-08
status: permanent
decided: 2026-10-27
sources: [8d7d829, dc3bd9c, bc2469a, 10a3136, c0e9ba8, c373334, docs/memory/consistent-ux-across-tabs.md]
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
- Toolbar buttons are icon plus text label, never icon-only. **Changed 2026-12-04** for the CRUD
  buttons, see below.
- One icon per meaning: Refresh E72C, Restart E8EE, "Edit config file" E8A5.
- A row count ("12 hosts", "3 of 12 hosts" while searching) between the toolbar and the search box.
- Columns after the name are in the secondary text colour.
- The pin column header is "Pin", with one state-aware tooltip.
- Intros say "Double-click … ; pin it to put it on the start page and in the tray".
- F5 refreshes every tab that has a Refresh button (`f812e3b`).

## Conventions added 2026-11-29 (`10a3136`)
- The search box matches **every column shown**.
- Columns with a few repeated values get a **funnel filter on their header**, not drop-downs in the
  toolbar: the toolbar has no room left ([[grid-search-and-filters]], [[column-filters-in-the-header-row]]).

## Convention added 2026-12-03 (`c0e9ba8`)
- The toolbar **wraps** to a second line in a narrow window, so no button is ever cut off; labels
  stay on the buttons. The count and the search box stay at the top right. Applied to all six grids
  at once. At the guide's 1400-pixel screenshots, Actions, RDP sessions and SSH hosts take two lines.

## Conventions added 2026-12-04 (`c373334`)
- **CRUD buttons are icon-only** (Add/New/Add host check, Edit/Details, Delete), keeping their tooltip
  and `AutomationProperties.Name`, which the screenshot script clicks by ([[screenshot-tooling]]).
  Other toolbar buttons keep icon plus label. Asked for by the user.
- **Every grid has an icon-only Copy drop-down** (`CopyMenu`): one column of the selected rows, or
  whole rows tab-separated; also on right-click and Ctrl+C (scoped to the grid). The [[activity-log]]
  has its own Copy, which copies the entries shown.
- **Tabbing into a text field selects its text**, in every window and dialog (`SelectOnTab`).

> [!warning] Contradiction (resolved)
> The 2026-11-17 convention said "never icon-only"; `c373334` made the CRUD buttons icon-only at the
> user's request. `docs/memory/consistent-ux-across-tabs.md` was updated in the same commit, so memory
> and code agree; the older line holds for the other buttons only.

## Consequences
- Every grid keeps its selection when it refreshes, and rows are updated in place
  ([[grid-flicker-on-every-save]]).
- New tabs ([[ssh-hosts]]) were designed against this rule from the start.

## History
- 2026-10-27: decided. 2026-11-17: conventions settled. 2026-11-29: search on every column and
  header filters added; the filters went onto all six grids in the same change, as the rule asks.
  2026-12-03: wrapping toolbars, found while taking the [[user-guide]] screenshots. 2026-12-04:
  icon-only CRUD buttons, Copy on every grid, select on tab (`c373334`).

## Sources
- `8d7d829`, `dc3bd9c`, `bc2469a`, `f812e3b`, `10a3136`, `c0e9ba8`, `c373334`
- `docs/memory/consistent-ux-across-tabs.md`
