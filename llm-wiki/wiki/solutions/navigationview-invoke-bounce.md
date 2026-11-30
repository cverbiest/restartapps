---
type: solution
title: NavigationView re-invokes rail items (and loops when they are disabled)
created: 2026-11-26
updated: 2026-11-26
attempts: 3
resolved: yes
sources: [89bea3b, docs/development/architecture.md]
tags: [winui, navigationview]
---

# NavigationView bounces rail-item invocations

## Problem
In the first [[winui-app]] shell, activities, sessions and profiles were items on the NavigationView
rail that **run** when invoked (`SelectsOnInvoked = false`) instead of navigating. Invoking one could
run it twice.

## Attempts
`docs/development/architecture.md` calls these "two traps found the hard way":
1. **Plain `ItemInvoked` handler**: NavigationView can "bounce" an invocation of a non-selecting item,
   re-invoking the previous page and then the item, so the item ran again.
2. **Disable the item (`IsEnabled = false`) while it runs**: this turned the bounce into an **endless
   loop**.
3. **Ignore a repeat of the same item within a second, show busy with a progress bar instead of
   disabling, and refuse overlapping runs** (`AppState.RunBusyAsync`): works.

## What worked
Attempt 3: de-duplicate repeats within one second, never toggle `IsEnabled` on a running rail item,
and guard concurrency with a single busy flag.

## Gotchas
- Since `8d7d829` the rail lists only tabs ("Don't list launchable items on the left"), so the original
  trigger is gone. The rule still applies to any future rail item that runs something.

## Related
[[winui-app]], [[activities]]

## Sources
- `89bea3b`, `8d7d829`
- `docs/development/architecture.md` ("How the WinUI app wires Core")
