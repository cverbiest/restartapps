---
type: component
title: DevWorkspaceLauncher.Core
created: 2026-11-26
updated: 2026-12-24
sources: [cdf4c9d, 167d7ae, e1bd046, aab0a3c, docs/development/architecture.md, docs/development/README.md]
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
| Configuration | `ConfigurationLocator`, `AppConfigurationStore`, `ConfigurationSession`, `ConfigurationWatcher`, migrations ([[configuration-store]]) |
| Actions | `AppController`, `DroppedApps`, `Actions.cs` ([[app-controller]], [[actions]]) |
| Activities | `ActivityPlanner`, `ActivityRunner`, `ActivityMigration` ([[activities]]) |
| VS Code | `VsCodeUri`, `VsCodeWorkspaces`, `VsCodeLauncher`, `VsCodeWindows`, `WorkspaceController`, `WorkspaceRows` ([[vscode-workspaces]]) |
| RDP | `RdpSession`, `RdpOptions`, `RdpFile`, `RdpLauncher`, `RdpConnection`, `CredentialStore`, `RdpPlusImport` ([[rdp-launcher]]) |
| SSH | `SshHosts.cs` ([[ssh-hosts]]) |
| Networks | `Networks.cs`, `HostChecks.cs`, `NetworkRequirements`, `NetworkGate` ([[network-status]], [[host-checks]]) |
| Win32 | `WindowFinder`, `ShortcutResolver`, `CommandLineParser`, `UserEnvironment` (`Native.cs`) |

## Conventions
- Logging through `Action<string> log`, with complete, human-readable lines. Message texts are
  behaviour.
- Waiting operations are `async Task`.
- Core changes the in-memory configuration. The app decides when to save,
  through `ConfigurationSession.Save`.
- When Core needs an answer from the user it takes a callback (`AskAboutNetwork`), so the question is
  the app's and the rule is Core's (`cdf4c9d`).
- Pure planning functions where possible (`ActivityPlanner.Plan`), so rules are tested without starting
  anything.

> [!note] Resolved 2026-12-03
> `docs/development/architecture.md` used to list `ProfileOperations` and `SessionOperations` as
> current, describe the `.rdp` file as `%TEMP%\<guid>.rdp`, and say RDP sessions in activities didn't
> exist yet. Rewritten in `025e886`: those two types are now marked "for the WinForms app only", and
> the `.rdp` file is named after the connection ([[rdp-window-title-shows-a-guid]]). Both types were
> deleted in `cdf4c9d`.

## Related
[[winui-app]], [[winforms-app]]

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- `167d7ae`, `e1bd046`, `aab0a3c`
- `docs/development/architecture.md`, `docs/development/README.md`
