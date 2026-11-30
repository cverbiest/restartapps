---
type: feature
title: Actions (applications, scripts and built-in actions)
created: 2026-11-26
updated: 2026-11-30
status: done
sources: [16b301f, 83c8615, edad97e, 041f2e7, 95b8b51, cd0a0e7, d6fecd6, 10a3136, README.md, docs/superpowers/plans/todo.md]
tags: [actions]
---

# Actions

An **action** is something the launcher can run: an application, a script, or a built-in action. It
is the oldest feature (RestartApps restarted apps after docking) and was called "apps" until
2026-11-03 ([[apps-renamed-to-actions]]).

## What the user can do
- **Applications**: start (only if not running, it never kills), stop, restart, with multi-select on
  the Actions tab. Stopping uses a `StopMethod`: `Process` (by exe name), `Window` (close windows
  matching a `WindowAumid`, for browser PWAs, see [[stopping-browser-pwas]]), or `None`. An
  application can be `Disabled`.
- **Drag and drop**: dropping an `.exe` or `.lnk` anywhere on the window adds an application.
- **Run as administrator** (UAC prompt; a cancelled prompt is logged).
- **Show output** in the activity log or a live output window, elevated too ([[output-capture]]).
- **Scripts**: a dropped `.ps1` becomes an action run with `pwsh` (Windows PowerShell if pwsh isn't
  installed), `-NoProfile -ExecutionPolicy Bypass`. Actions run by pwsh, powershell, cmd, wscript or
  cscript are never "running", because any terminal is the same process, so every click runs them and
  they are never stopped by process.
- **Built-in actions**: "Move all windows to the main display" (after undocking, `95b8b51`), and
  "Record / Restore window positions" ([[window-positions-per-monitor-setup]], `cd0a0e7`). They are
  always listed, written to the configuration only while pinned or used in an activity, and can't be
  deleted.
- Filter the Actions grid by pin, kind, stop method or status ([[grid-search-and-filters]]).
- Pin an action to the [[start-page-and-favorites]] and [[tray]], or add it to [[activities]].
- An action can be the **Connect** of a network interface or host check ([[network-status]],
  [[host-checks]]).

## How it works
[[app-controller]] in Core decides "is it running" and does start, stop and restart. Dropped files are
turned into actions by `DroppedApps`. [[activities]] plan and run actions in bulk.

## History
- 2026-01-12: `RestartApps.ps1` ([[restartapps-ps1-prototype]]).
- 2026-08-11: .NET WinForms version (`83c8615`).
- 2026-08-25: profiles, `Disabled`, `StopMethod` (`edad97e`).
- 2026-10-25: WinUI Apps page and drag-and-drop (`041f2e7`).
- 2026-10-27: the Apps tab keeps only definitions; profiles became activities (`8d7d829`).
- 2026-11-03: renamed to actions, plus built-in actions (`95b8b51`).
- 2026-11-26: window-position built-ins (`cd0a0e7`).
- 2026-11-29: scripts, run as administrator and output capture (`d6fecd6`); column filters (`10a3136`).

## Sources
- `16b301f`, `83c8615`, `edad97e`, `041f2e7`, `8d7d829`, `95b8b51`, `cd0a0e7`
- `README.md`, `docs/superpowers/plans/todo.md` ("Actions")
- `d6fecd6`, `10a3136`: `src/DevWorkspaceLauncher.Core/AppController.cs`, `DroppedApps.cs`, `Actions.cs`, `CapturedOutput.cs`
