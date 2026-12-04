---
type: component
title: DevWorkspaceLauncher.WinForms (the Krypton app)
created: 2026-11-26
updated: 2026-12-03
sources: [83c8615, edad97e, ff85244, 167d7ae, 1f55c4d, 8d7d829, 025e886, docs/development/README.md]
tags: [winforms]
---

# The WinForms app

**Where:** `src/DevWorkspaceLauncher.WinForms` (formerly `Program.cs` at the repo root). WinForms,
themed with Krypton (`Krypton.Toolkit`, `Krypton.Navigator`), framework-dependent, ReadyToRun win-x64.

## Purpose
The original .NET version of RestartApps (`83c8615`, 2026-08-11). It had the Apps grid with
Kill/Restart ticks, profiles, drag-and-drop, and from 2026-10-10 a Workspaces tab with sessions.

## Status
- Since 2026-10-25 it calls [[core-library]] and shows activity buttons.
- Since 2026-10-27 it **no longer sees profiles and sessions**, which became activities
  ([[winforms-left-behind-for-now]]).
- It has none of RDP, SSH, tray, start page, actions rename or network status.
- Its future depends on the [[two-front-ends-trial]].
- Its user documentation, until 2026-12-03 most of `README.md`, is now one page of the
  [[user-guide]]: `docs/user/winforms-app.md` (`025e886`).

## Sources
- `83c8615`, `edad97e`, `ff85244`, `167d7ae`, `1f55c4d`, `8d7d829`, `025e886`
- `docs/development/README.md`, `docs/user/winforms-app.md`
