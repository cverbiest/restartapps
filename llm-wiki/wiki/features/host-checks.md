---
type: feature
title: Host checks (pseudo networks)
created: 2026-11-26
updated: 2026-11-26
status: partial
sources: [docs/superpowers/plans/todo.md, src/DevWorkspaceLauncher.Core/HostChecks.cs]
tags: [network, start-page, uncommitted]
---

# Host checks

*Work in progress: uncommitted as of 2026-11-26. The todo list marks it done, but it isn't committed.*

## What the user can do
- "Add host check..." on the start page adds a chip that is **green while a host answers**: ping, or a
  TCP connect when written as `host:port`.
- **Connect** runs a linked action, such as a script that adds routes.
- Edit and delete it in its details window, like a network.

## How it works
`HostChecks.cs` (Core, with `HostChecksTests.cs`). It is checked again every 15 seconds, and several
times in the minute after Connect, because adding or removing a route raises no event
([[network-changes-windows-does-not-report]]). Pairs naturally with script [[actions]] (also
uncommitted).

## Related
[[network-status]], [[start-page-and-favorites]]

## Sources
- `docs/superpowers/plans/todo.md` (uncommitted diff)
- `src/DevWorkspaceLauncher.Core/HostChecks.cs`, `src/DevWorkspaceLauncher.WinUI/Pages/StartPage.xaml.cs` (uncommitted)
