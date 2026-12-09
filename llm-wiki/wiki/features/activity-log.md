---
type: feature
title: Activity log
created: 2026-12-08
updated: 2026-12-08
status: done
sources: [4c5fb27, c373334, 6948ed5]
tags: [log, winui]
---

# Activity log

## What the user can do
- The **Log** tab lists everything the app did this session, newest at the bottom; the status banner
  shows only the latest entry. The log is kept in memory, not in a file.
- Each entry has a **type**, shown on its line: General, Network, Actions, Activities, Workspaces,
  RDP, SSH, Configuration (`4c5fb27`).
- A **type filter** shows one type, or **Problems** only. With the search box ([[grid-search-and-filters]])
  it narrows what is shown; the heading then says "(N of M)".
- **Copy** copies exactly the entries shown (button added in `c373334`; limited to what is shown in
  `4c5fb27`).
- **Export** saves the entries shown, or all of them, to a `.txt` or `.tsv` file: a header line, then
  date and time, type and message, tab-separated.
- **Clear** empties the whole log, not only what is shown, after asking.

## How it works
- `ActivityLog.cs` in Core: `LogCategory`, `LogEntry` (time, type, message, `IsProblem`), `LogFilter`
  and `LogExport`, tested in `ActivityLogTests.cs` ([[core-holds-the-behaviour]]).
- `AppState.Log` is an `ObservableCollection<LogEntry>`; `LogMessage(category, message)` adds one, and
  `Logger(category)` gives the `Action<string>` callback that Core code takes. A call without a type is
  General.
- The type comes **from where the message is logged** (the tab or window), not from its wording. So
  generic messages such as "Nothing selected." and tray or start-up lines are General.
- **A problem** is a message that starts with "Failed", "Error" or "Could not". That one test
  (`LogEntry.IsProblem`) decides the banner's colour, the tray's warning balloon while the window is
  hidden, and the Problems filter. Before `4c5fb27`, the tray and the banner each had a copy of it.
  Messages that must not pop up from the tray on every retry are worded differently on purpose
  ("Network status not read: …").

## History
- The log page and its search came early ([[consistent-ux-across-tabs]]); network changes were logged
  from `6948ed5` ([[network-status]]); copy in `c373334`.
- 2026-12-08 (`4c5fb27`): types, filter, Problems, Clear, Export. The user asked for it after a host
  check edit left no trace in the log ([[ping-blocked-but-the-host-is-reachable]]).

## Related
[[network-status]], [[output-capture]], [[tray]], [[winui-app]]

## Sources
- `4c5fb27`, `c373334`, `6948ed5`
- `src/DevWorkspaceLauncher.Core/ActivityLog.cs`, `src/DevWorkspaceLauncher.WinUI/Pages/LogPage.xaml.cs`,
  `src/DevWorkspaceLauncher.WinUI/AppState.cs`
