---
type: feature
title: Host checks (pseudo networks)
created: 2026-11-26
updated: 2026-11-30
status: done
sources: [d6fecd6, 6948ed5, docs/superpowers/plans/todo.md, src/DevWorkspaceLauncher.Core/HostChecks.cs]
tags: [network, start-page]
---

# Host checks

Committed in `d6fecd6` (2026-11-29).

## What the user can do
- "Add host check..." on the start page or the Networks tab ([[network-status]]) adds a chip that is **green while a host answers**: ping, or a
  TCP connect when written as `host:port`.
- **Connect** runs a linked action, such as a script that adds routes.
- Edit and delete it in its details window, like a network.

## How it works
`HostChecks.cs` (Core, with `HostChecksTests.cs`). It is checked again every 15 seconds, and several
times in the minute after Connect, because adding or removing a route raises no event
([[network-changes-windows-does-not-report]]). Pairs naturally with script [[actions]].
The network logger tries them again every minute, also while only the tray shows, to log when a
host becomes reachable or not (`6948ed5`).

A host check can be the network an RDP session, SSH host or workspace needs
([[network-requirements]]).

## Related
[[network-status]], [[network-requirements]], [[start-page-and-favorites]]

## Sources
- `d6fecd6`, `6948ed5`
- `docs/superpowers/plans/todo.md`
- `src/DevWorkspaceLauncher.Core/HostChecks.cs`, `src/DevWorkspaceLauncher.WinUI/Pages/StartPage.xaml.cs`
