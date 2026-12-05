# Working with the lists

Every tab with a list (All items, Activities, Actions, VS Code workspaces, RDP sessions, SSH hosts,
Networks) works the same way.

![Searching and filtering the Actions tab](images/search-and-filter.gif)

- **Double-click** a row to run, open or connect it.
- **Select several rows** with Ctrl or Shift and click. The toolbar buttons act on all selected rows.
  In a narrow window the toolbar wraps: its last buttons move to a second line.
- **Pin** a row with the pin in its first column to make it a [favorite](start-page-and-tray.md).
  On the VS Code workspaces tab, the star keeps a workspace on the preferred list instead.
- **Search** (top right) shows only the rows that contain every word you type, in any column.
- **Filter** with the funnel next to a column header. It lists the values in that column; pick one to
  show only those rows. The funnel is coloured while it filters. Filters on several columns combine
  with each other and with the search. The count next to the search box then reads "3 of 12".
- **Sort** by clicking a column header; click it again to reverse the order.
- **Add**, **Edit** and **Delete** are the buttons with just a plus, a pencil and a bin; hover over
  any button for what it does.
- **Copy** (the button with two sheets) copies a column of the selected rows, such as the names or
  the host names, one per line. **Copy rows** copies every column, separated by tabs, so it pastes
  into a spreadsheet as cells. The same menu opens when you right-click a row, and **Ctrl+C** in the
  list copies the rows.
- **Add to activity** puts the selected rows into an [activity](activities.md).
- **Refresh** (or F5) reads the list again, for changes Windows or another program made.

![The Kind filter on the Actions tab](images/actions-filter.png)

Only columns with a few repeated values have a filter: pin, kind, status, network, credential and
the like.

## Typing in a form

When you move into a text field with Tab, its text is selected, so typing replaces it. A click
places the cursor instead. This works in every dialog and on every tab, the search box included.
