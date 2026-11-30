---
type: solution
title: Putting column filters in the grid's header row
created: 2026-11-30
updated: 2026-11-30
attempts: 3
resolved: yes
sources: [10a3136, src/DevWorkspaceLauncher.WinUI/ColumnFilters.cs, Claude Code session 2026-11-29]
tags: [grids, ux, winui]
---

# Putting column filters in the grid's header row

## Problem
The user asked to filter the Actions grid. A filter had to be visible where the user looks for it,
fit every grid ([[consistent-ux-across-tabs]]), and not break the page.

## Attempts
None of these intermediate versions were committed; the evidence is the Claude Code session of
2026-11-29, summarized here. Only the result is in `10a3136`.

1. **Drop-downs in the toolbar** (Kind and Status, between the row count and the search box). The
   user didn't see them: they looked at the header row. Also, at a normal window width the toolbar
   ran out of room and "Add to activity", "Refresh" and "Edit config file" were pushed off the edge.
2. **A funnel button in the header, written in XAML**, with fixed choices per column. It worked and
   freed the toolbar, but each column needed its own markup and code, and the user then asked for
   it on every grid and more columns.
3. **A generic funnel added from code** (`ColumnFilters<T>`), whose menu lists the values the column
   holds. The first version moved the header into a new cell **in the page constructor**:
   `header.Parent` was still null there, so every grid page threw a NullReferenceException and
   didn't open (the error showed only in the activity log). Moving the placement to the header's
   `Loaded` event fixed it.

## What worked
Attempt 3 with the placement in `Loaded`: the header button sits in a two-column cell next to a
funnel; `ColumnFilters<T>.Apply` notes each column's values and filters the rows. Pages declare
only (header, name, value) per filterable column. See [[grid-search-and-filters]].

## Gotchas
- Don't touch a XAML element's `Parent` in a page constructor; wait for `Loaded`. Moving the element
  loads it again, so the placement guards against running twice.
- A menu opened above the header by default and covered the toolbar; it now opens below
  (`BottomEdgeAlignedLeft`).
- Errors escaping event handlers are only logged (`App.UnhandledException`), so a page that "does
  nothing" when clicked may be throwing: check the activity log first.
- Synthetic mouse input could open the menu but not pick an item when testing from outside the app;
  picking a value was left for the user to try.

## Related
[[grid-search-and-filters]], [[consistent-ux-across-tabs]], [[winui-app]], [[windows-app-sdk]]

## Sources
- `10a3136`
- `src/DevWorkspaceLauncher.WinUI/ColumnFilters.cs`
- Claude Code session of 2026-11-29 (summarized)
