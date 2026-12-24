---
type: component
title: DevWorkspaceLauncher.WinForms (the Krypton app)
created: 2026-11-26
updated: 2026-12-24
sources: [cdf4c9d, 83c8615, edad97e, ff85244, 167d7ae, 1f55c4d, 8d7d829, 025e886, docs/development/README.md]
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
- From 2026-10-27 to 2026-12-24 it no longer saw profiles and sessions, which had become activities
  ([[winforms-left-behind-for-now]]).
- Since `cdf4c9d` it uses the same Core code as the [[winui-app]] for the configuration, RDP connects
  and network checks. The profile and session controls are gone; activity buttons remain (activities are
  made in WinUI or in the JSON).
- It has fewer screens: Workspaces, Apps and activity buttons. No RDP, SSH or network tabs, tray or start page.
- A missing network gets a plain "Continue anyway?", without WinUI's option to connect it first.
- Closed while RDP sessions it started are open, it **stays running without a window** until they end, to
  close their SSH tunnels and remove their temporary credentials. It then locks its exe.
- Its future depends on the [[two-front-ends-trial]].
- Its user documentation, until 2026-12-03 most of `README.md`, is now one page of the
  [[user-guide]]: `docs/user/winforms-app.md` (`025e886`).

## Gotchas
- A `TableLayoutPanel` doesn't show controls placed past its `ColumnCount`: Open Selected and Refresh on
  the Workspaces tab were invisible until `cdf4c9d` (also in `v1.0.0`).
- To try it safely, put a `devworkspacelauncher.json` next to its exe: it wins over the shared file
  ([[shared-configuration-in-appdata]]).
- Krypton buttons expose no text to UI Automation or `WM_GETTEXT`; check them with a picture of the window.

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- `83c8615`, `edad97e`, `ff85244`, `167d7ae`, `1f55c4d`, `8d7d829`, `025e886`
- `docs/development/README.md`, `docs/user/winforms-app.md`
