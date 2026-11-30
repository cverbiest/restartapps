---
type: component
title: DevWorkspaceLauncher.WinUI (the WinUI 3 app)
created: 2026-11-26
updated: 2026-11-26
sources: [89bea3b, 96d7ee3, 041f2e7, 0c5cfb1, 8d7d829, 30dc912, docs/development/architecture.md, docs/development/README.md]
tags: [winui]
---

# The WinUI app

**Where:** `src/DevWorkspaceLauncher.WinUI`. Windows App SDK 2.5.1, unpackaged, App SDK runtime
self-contained, .NET framework-dependent. See [[windows-app-sdk]].

## Purpose
Started as a trial front end next to the [[winforms-app]] ([[two-front-ends-trial]]). It has become
the app the user runs daily, and the only one with RDP, SSH, the tray, the start page and network
status.

## Structure
- `App.State` (`AppState`) is the one shared object: configuration, watcher, log, busy flag, and the
  runs. Pages subscribe to its events and unsubscribe when navigated away from.
- Plain code-behind pages with small `INotifyPropertyChanged` row wrappers, kept in step by
  `GridRows.Sync` ([[grid-flicker-on-every-save]]).
- Tabs: Start, All items, Activities, Actions, VS Code workspaces, RDP sessions, SSH hosts, Activity
  log, Settings. The rail lists only tabs (`8d7d829`).
- `WindowMessageHook` for `WM_SETTINGCHANGE` ([[launched-apps-miss-new-path-entries]]).
- `TrayIcon` ([[tray]]), `RdpConnectWindow` ([[detecting-a-failed-rdp-connection]]),
  `NetworkDetailsWindow` ([[network-status]]).
- The headless `rdp` verb on the same exe ([[rdp-sessions]]).
- The main window remembers its size and position per computer, and moves to the primary monitor when
  it isn't on a connected one.

## Build and publish
- `dotnet publish src/DevWorkspaceLauncher.WinUI -c Release`. Add `-p:SingleFile=true` for one exe.
- `.pri` must be copied ([[published-winui-app-crashes-at-startup]]). The publish was slimmed
  ([[slimming-the-winui-publish]]).
- Always publish before asking the user to try something ([[no-commit-before-feedback]]).

## Lessons
[[navigationview-invoke-bounce]], [[published-winui-app-crashes-at-startup]],
[[grid-flicker-on-every-save]]

## Sources
- `89bea3b`, `96d7ee3`, `041f2e7`, `0c5cfb1`, `8d7d829`, `30dc912`
- `docs/development/architecture.md`, `docs/development/README.md`
