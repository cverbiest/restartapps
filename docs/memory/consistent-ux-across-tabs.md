---
name: consistent-ux-across-tabs
description: Keep the tabs/grids of the launcher alike (layout, toolbar, search, multi-select, pins, sorting); differ only when relevant
metadata:
  type: feedback
---

Keep the UX similar across the launcher's tabs: same page layout (title, intro line, toolbar, search box
on the right, grid with header row), multi-select, coloured pin/star, double-click runs or opens the row,
click a column header to sort. A tab differs only where its content makes that relevant.

**Why:** the user asked for it on 2026-10-27, after noticing the Workspaces grid looked unlike the others
and after sorting was added to one grid only.

Conventions settled on 2026-11-17: toolbar buttons are icon + text label; one
icon per meaning (Refresh E72C, Restart E8EE, "Edit config file" E8A5); a row count ("12 hosts",
"3 of 12 hosts" while searching, `ItemActions.CountText`) between toolbar and search box; columns after
the name column in the secondary text colour; the pin column header is "Pin" with
`LaunchItem.PinTooltip` as tooltip; intros say "Double-click … ; pin it to put it on the start page
and in the tray".

Added 2026-11-29: the search box matches every column shown; columns with a few repeated values (Pin,
kind, status, network, credential...) get a funnel filter on their header (`ColumnFilters<T>`), not
drop-downs in the toolbar - the toolbar has no room left.

Changed 2026-12-04 at the user's request: the CRUD buttons (Add/New/Add host check, Edit/Details,
Delete) are icon-only, with their tooltip and `AutomationProperties.Name` (the screenshot script
clicks by that name). Other toolbar buttons keep icon + label. Every grid has an icon-only Copy
drop-down (`CopyMenu`: a column of the selected rows, or Copy rows tab-separated; also on
right-click and Ctrl+C). Tabbing into any text field selects its text (`SelectOnTab`, app-wide).

**How to apply:** when a feature lands on one grid, add it to the other grids in the same change, or ask
when it doesn't obviously fit there. Related: [[tray-is-daily-ui]].
