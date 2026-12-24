---
type: solution
title: The RDP window was titled with a GUID
created: 2026-11-26
updated: 2026-12-24
attempts: 2
resolved: yes
sources: [e59e4c8, 556ec72, 0ca8ac5, src/DevWorkspaceLauncher.Core/RdpLauncher.cs]
tags: [rdp, mstsc]
---

# RDP window titled with a GUID

## Problem
[[mstsc]] titles its window after the `.rdp` file name. The launcher wrote `%TEMP%\<guid>.rdp`, so
session windows showed a GUID.

## Attempts
1. **`/title` switch** (`556ec72`): an RDP+-style `/title:"text"` that the launcher keeps set on the
   window while mstsc runs (`%s` computer, `%u` user, environment variables expanded). This works, but
   only for sessions that have a title. 34 of the user's 35 RDP+ favorites did.
2. **Name the file after the connection** (`0ca8ac5`): the file goes in a **GUID folder of its own**
   and carries the connection's name, with characters Windows doesn't allow replaced by `_`.

## What worked
Both together: the default title is the connection name, and `/title` still overrides it.

## Gotchas
- The GUID folder presumably keeps two launches of the same connection from colliding (inferred from
  the design; the commit doesn't say).
- `docs/development/architecture.md` still describes `%TEMP%\<guid>.rdp` (out of date).
- This is the window title only. The full-screen bar is separate:
  [[full-screen-bar-shows-the-address-not-the-title]].

## Related
[[rdp-sessions]], [[rdp-launcher]]

## Sources
- `e59e4c8`, `556ec72`, `0ca8ac5`
- `src/DevWorkspaceLauncher.Core/RdpLauncher.cs`
