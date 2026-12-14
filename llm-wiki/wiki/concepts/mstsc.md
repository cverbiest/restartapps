---
type: concept
title: mstsc (Windows Remote Desktop client)
created: 2026-11-26
updated: 2026-12-14
sources: [e59e4c8, 43efc06, 0ca8ac5, 95b8b51]
tags: [rdp, external]
---

# mstsc

The built-in Windows Remote Desktop client. The launcher drives it and never reimplements RDP
([[mstsc-state-is-not-trusted]]).

## Behaviours that mattered
- It titles its window after the `.rdp` file name ([[rdp-window-title-shows-a-guid]]).
- It reads `TERMSRV/<host>` credentials from Credential Manager, and **again on auto-reconnect**
  ([[credential-manager-termsrv]]).
- It keeps the session window hidden until connected. On an unreachable host it shows its own error
  dialog **and keeps running** ([[detecting-a-failed-rdp-connection]]).
- Since April 2026 it warns about every unsigned `.rdp` file and unchecks all redirections
  ([[mstsc-unknown-connection-warning]]).
- Win key combinations go to the session in windowed mode only with `keyboardhook:i:1`.
- `desktopscalefactor` (the remote DPI) only works full screen; **a window ignores it**. A window has
  its own Zoom submenu in the system menu, which enlarges the window, and mstsc shows it only when
  Windows scales that screen. The command ids are undocumented; the item text (`150%`) is the same in
  every language ([[rdp-launcher]], uncommitted as of 2026-12-14).

## Sources
- `e59e4c8`, `43efc06`, `0ca8ac5`, `95b8b51`, `ba273da`
- `src/DevWorkspaceLauncher.Core/RdpLauncher.cs` (uncommitted as of 2026-12-14)
