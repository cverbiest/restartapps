---
type: component
title: DevWorkspaceLauncher.WinUI (the WinUI 3 app)
created: 2026-11-26
updated: 2026-12-24
sources: [cdf4c9d, 89bea3b, 96d7ee3, 041f2e7, 0c5cfb1, 8d7d829, 30dc912, c373334, 4c5fb27, docs/development/architecture.md, docs/development/README.md]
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
- `App.State` (`AppState`) is the one shared object: the `ConfigurationSession`
  ([[configuration-store]]), log, busy flag, and the runs. Pages subscribe to its events and unsubscribe when navigated away from.
- Plain code-behind pages with small `INotifyPropertyChanged` row wrappers, kept in step by
  `GridRows.Sync` ([[grid-flicker-on-every-save]]).
- Tabs (default order since `c373334`): Start, Activities, VS Code, RDP, SSH, Actions, Networks, All
  items, Log, then Settings. The rail lists only tabs (`8d7d829`); they can be moved and hidden
  ([[tab-rail]]).
- The log is typed `LogEntry` objects with a category ([[activity-log]]); `AppState.Logger(category)`
  hands Core code its log callback.
- App-wide behaviours attached once at start-up: `SelectOnTab` (tabbing into a text field selects it)
  and `CopyMenu` on every grid ([[consistent-ux-across-tabs]]).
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
- The csproj sets `PublishDir`, so `dotnet publish` writes to the live publish folder **even with
  `--artifacts-path`**. For a trial publish, also pass `-p:PublishDir=<folder>/`.
- Always publish before asking the user to try something ([[no-commit-before-feedback]]).
- `tools/Publish-App.ps1` (`3a4deeb`): stops copies running from `bin` or a copy
  target, publishes, optionally builds the single exe and copies it to targets from a git-ignored
  `publish.local.json`, then restarts the stopped copies.
- Two build warnings silenced in the csproj (`3a4deeb`): NU1603, by naming
  `Microsoft.WindowsAppSDK.InteractiveExperiences` 2.1.9; and the single-file check that wants a
  self-contained .NET (`WindowsAppSDKSingleFileVerifyConfiguration=false`), since .NET stays
  framework-dependent on purpose.

## Lessons
[[navigationview-invoke-bounce]], [[published-winui-app-crashes-at-startup]],
[[grid-flicker-on-every-save]]

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- `89bea3b`, `96d7ee3`, `041f2e7`, `0c5cfb1`, `8d7d829`, `30dc912`, `c373334`, `4c5fb27`
- `docs/development/architecture.md`, `docs/development/README.md`
