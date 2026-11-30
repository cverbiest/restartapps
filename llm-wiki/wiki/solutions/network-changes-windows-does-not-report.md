---
type: solution
title: Network changes that Windows doesn't report
created: 2026-11-26
updated: 2026-11-26
attempts: 3
resolved: partly
sources: [1ebde29, f812e3b, docs/superpowers/plans/todo.md, src/DevWorkspaceLauncher.WinUI/Pages/StartPage.xaml.cs]
tags: [network, start-page]
---

# Network changes Windows doesn't report

## Problem
The [[network-status]] chips on the start page update when Windows reports a network change. Some
changes raise **no event**: a renamed adapter, routes added or removed, and VPN adapters that exist
only while connected.

## Attempts
1. **Event-driven only** (`1ebde29`): missed renamed adapters.
2. **A Refresh button plus F5** (`f812e3b`): re-reads the interfaces and favorites on demand. F5 became
   the refresh shortcut on every tab with a Refresh button.
3. **Polling for host checks** (uncommitted as of 2026-11-26): a [[host-checks]] chip is checked again
   every 15 seconds, and several times in the minute after Connect, because "adding or removing a
   route raises no event".

Also, interfaces with settings stay listed while their adapter is gone, because VPN adapters exist
only while connected.

## What worked
A mix: events where Windows has them, a manual refresh, and polling for reachability.

## Gotchas
Polling every 15 s is a cost while the app sits in the tray. Keep checks cheap (ping, or one TCP
connect for `host:port`).

## Related
[[network-status]], [[host-checks]], [[start-page-and-favorites]]

## Sources
- `1ebde29`, `f812e3b`
- `docs/superpowers/plans/todo.md` ("Start page")
- `src/DevWorkspaceLauncher.WinUI/Pages/StartPage.xaml.cs` (uncommitted)
