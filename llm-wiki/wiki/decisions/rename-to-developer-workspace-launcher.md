---
type: decision
title: Rename RestartApps to Developer Workspace Launcher
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-10-25
sources: [167d7ae, 224950d, docs/memory/app-rename-expected.md, docs/superpowers/specs/2026-10-25-winui-side-by-side-design.md]
tags: [naming, configuration]
---

# Rename RestartApps to Developer Workspace Launcher

## Decision
The app is called **Developer Workspace Launcher** (display name). In code, namespaces, projects and
files it is **`DevWorkspaceLauncher`**. All names come from one class, `AppIdentity` in [[core-library]].

## Context
"RestartApps" described the first job, restarting a set of desktop apps after docking. Once the tool
also launched [[vscode-workspaces]] and, as planned, [[rdp-sessions]], the old name no longer fit.
The placeholder idea on 2026-10-13 was "SessionAppLauncher". The final name was chosen during the
brainstorming for the WinUI app on 2026-10-25.

## Alternatives considered
- *SessionAppLauncher*: a placeholder (2026-10-13), dropped.
- Renaming the repo folder and git remote too: explicitly a non-goal. They stay `restartapps`.

## Permanence
Permanent for now, but built to be changed again cheaply. The project memory says to keep the app
name out of persisted identifiers (Credential Manager targets, `%APPDATA%` folders, config keys, URI
schemes), so a later rename is a change to `AppIdentity` plus a migration step.

## Consequences
- No spaces in any file or folder name. The spaced name is display text only.
- The configuration moved to `devworkspacelauncher.json` with a one-time migration from
  `restartapps.json`. See [[shared-configuration-in-appdata]].
- [[restartapps-ps1-prototype]] keeps its old name as a historical reference.

## History
- 2026-10-13: placeholder "SessionAppLauncher".
- 2026-10-25: name chosen and rename landed (`167d7ae`).

## Sources
- `167d7ae`, `224950d`
- `docs/memory/app-rename-expected.md`
- `docs/superpowers/specs/2026-10-25-winui-side-by-side-design.md`
