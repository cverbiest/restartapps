---
type: solution
title: Launched apps miss PATH entries added after the launcher started
created: 2026-11-26
updated: 2026-11-26
attempts: 2
resolved: yes
sources: [081fe6f, 89bea3b, docs/development/architecture.md, src/DevWorkspaceLauncher.Core/Native.cs]
tags: [environment, winui, win32]
---

# Launched apps miss new PATH entries

## Problem
Apps launched from the launcher inherited the PATH from when the launcher started. Anything installed
since then (for example `claude` in `.local\bin`) was missing in VS Code terminals started from it.
Because the launcher sits in the tray for days, this mattered.

## Attempts
1. **WinForms** (`081fe6f`): listen for `WM_SETTINGCHANGE` with `lParam` "Environment" (what an
   installer broadcasts) and rebuild this process's environment from the system and user values
   (`CreateEnvironmentBlock`), like Explorer does. Variables only this process has are kept.
2. **WinUI** (`89bea3b`): WinUI does **not** surface `WM_SETTINGCHANGE`, so the same logic needed a
   window subclass (`WindowMessageHook`) on the main window's handle.

## What worked
`UserEnvironment.IsEnvironmentChange(message, lParam)` and `UserEnvironment.Refresh()` in Core. Core
takes the raw message number and `lParam` rather than a WinForms `Message`, so both front ends use it
([[core-holds-the-behaviour]]).

## Gotchas
- The subclass delegate must be held in a field, or the garbage collector frees it while Windows still
  calls it (`WindowMessageHook.cs`).
- See also [[vscode-exits-when-launched-from-vscode]]: an inherited variable can also hurt.

## Related
[[winui-app]], [[core-library]]

## Sources
- `081fe6f`, `89bea3b`
- `docs/development/architecture.md`
- `src/DevWorkspaceLauncher.Core/Native.cs`, `src/DevWorkspaceLauncher.WinUI/WindowMessageHook.cs`
