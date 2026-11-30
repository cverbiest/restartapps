---
type: component
title: DevWorkspaceLauncher.Core
created: 2026-11-26
updated: 2026-11-26
sources: [167d7ae, e1bd046, aab0a3c, docs/development/architecture.md, docs/development/README.md]
tags: [architecture, core]
---

# DevWorkspaceLauncher.Core

**Where:** `src/DevWorkspaceLauncher.Core` (`net10.0-windows`). Tests: `tests/DevWorkspaceLauncher.Core.Tests` (xUnit).

## Purpose
The UI-free library that holds everything the launcher *does* ([[core-holds-the-behaviour]]).

## Responsibilities (main types)
| Area | Types |
|---|---|
| Names | `AppIdentity` ([[rename-to-developer-workspace-launcher]]) |
| Configuration | `ConfigurationLocator`, `AppConfigurationStore`, `ConfigurationWatcher`, migrations ([[configuration-store]]) |
| Actions | `AppController`, `DroppedApps`, `Actions.cs` ([[app-controller]], [[actions]]) |
| Activities | `ActivityPlanner`, `ActivityRunner`, `ActivityMigration` ([[activities]]) |
| VS Code | `VsCodeUri`, `VsCodeWorkspaces`, `VsCodeLauncher`, `VsCodeWindows`, `WorkspaceController`, `WorkspaceRows` ([[vscode-workspaces]]) |
| RDP | `RdpSession`, `RdpOptions`, `RdpFile`, `RdpLauncher`, `CredentialStore`, `RdpPlusImport` ([[rdp-launcher]]) |
| SSH | `SshHosts.cs` ([[ssh-hosts]]) |
| Networks | `Networks.cs`, `HostChecks.cs` (uncommitted) ([[network-status]], [[host-checks]]) |
| Win32 | `WindowFinder`, `ShortcutResolver`, `CommandLineParser`, `UserEnvironment` (`Native.cs`) |

## Conventions
- Logging through `Action<string> log`, with complete, human-readable lines. Message texts are
  behaviour.
- Waiting operations are `async Task`.
- Core changes the in-memory configuration. The app decides when to save.
- Pure planning functions where possible (`ActivityPlanner.Plan`), so rules are tested without starting
  anything.

> [!warning] Contradiction
> `docs/development/architecture.md`'s table still lists `ProfileOperations` and `SessionOperations`,
> describes the `.rdp` file as `%TEMP%\<guid>.rdp`, and says RDP sessions in activities don't exist
> yet. All three are out of date (see [[activities-are-the-only-group]],
> [[rdp-window-title-shows-a-guid]]).

## Related
[[winui-app]], [[winforms-app]]

## Sources
- `167d7ae`, `e1bd046`, `aab0a3c`
- `docs/development/architecture.md`, `docs/development/README.md`
