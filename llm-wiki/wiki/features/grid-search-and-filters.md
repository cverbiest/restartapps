---
type: feature
title: Grid search and column filters
created: 2026-11-30
updated: 2026-11-30
status: done
sources: [10a3136, src/DevWorkspaceLauncher.WinUI/ColumnFilters.cs, docs/memory/consistent-ux-across-tabs.md]
tags: [grids, ux]
---

# Grid search and column filters

## What the user can do
On every grid tab (All items/Activities, Actions, RDP sessions, SSH hosts, VS Code workspaces,
Networks):
- **Search** (top right): words separated by spaces must all appear, in any column shown.
- **Column filters**: a funnel next to the header of each column with a few repeated values. Its
  menu lists "All" plus the values the column holds right now; picking one shows only those rows.
  The funnel takes the accent colour while it filters. Filters on several columns combine, and
  combine with the search and with sorting. The row count says "3 of 12".

| Grid | Filterable columns |
|---|---|
| All items / Activities | Pin, Type |
| Actions | Pin, Kind, Stops by, Status (running / not running / disabled) |
| RDP sessions | Pin, Size, Credential, Network |
| SSH hosts | Pin, User, Identity file, Network |
| VS Code workspaces | Pref, Status (open / closed), Network |
| Networks | Pin, Kind, Status, Start page, Connect with |

Names, hosts, command lines, paths and dates get no funnel: nearly every value differs.

## How it works
`ColumnFilters<T>` (WinUI) takes the header buttons already used by `ColumnSort<T>` and, once each
header has loaded, puts it in a two-column cell with the funnel. A page lists its columns as
(header, name, value of a row); `Apply` notes the values for the menus and filters the rows before
sorting. `ItemActions.Matches` does the search.

## History
- Search and sorting on every grid since the [[consistent-ux-across-tabs]] rule (2026-10-27).
- 2026-11-29 (`10a3136`): search covers every column; column filters on every grid. How the filter
  UI got to the header: [[column-filters-in-the-header-row]].

## Sources
- `10a3136`
- `src/DevWorkspaceLauncher.WinUI/ColumnFilters.cs`, `src/DevWorkspaceLauncher.WinUI/ItemActions.cs`
- `docs/memory/consistent-ux-across-tabs.md`
