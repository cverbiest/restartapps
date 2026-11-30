---
type: solution
title: Detecting which VS Code workspaces are open
created: 2026-11-26
updated: 2026-11-26
attempts: 4
resolved: yes
sources: [ff85244, docs/superpowers/specs/2026-08-26-vscode-workspace-launcher-design.md, src/DevWorkspaceLauncher.Core/VsCode.cs]
tags: [vscode]
---

# Detecting which VS Code workspaces are open

## Problem
The [[vscode-workspaces]] tab needs two things VS Code doesn't expose: the list of recent workspaces,
and an honest "is it open right now" per workspace, including SSH, WSL and dev-container workspaces.

## Attempts
These were investigated during design (2026-08-26), not as separate commits.
1. **Recent list from `history.recentlyOpenedPathsList` in `state.vscdb`**: the key was absent on the
   development machine, even with the write-ahead log replayed. It would also have added
   `Microsoft.Data.Sqlite` plus lock and WAL handling. Rejected.
2. **Recent list from `profileAssociations.workspaces` in `storage.json`**: it knows 145 workspaces
   but has no timestamps, so it can't be ordered by recency. Rejected.
3. **Open state from window titles**: the user's `window.title` setting yields titles such as
   `develop linux`, from which no path can be derived. Rejected.
4. **Recent list from `workspaceStorage\<id>\workspace.json`, ordered by the folder's last-write
   time; open state from a lock probe on `workspaceStorage\<id>\state.vscdb`**: works. On the dev
   machine, 157 entries, and the four most recent were exactly the four open windows.

## What worked
Opening `state.vscdb` with `FileShare.None`: a sharing violation means a window has the workspace
open. Success means it is closed. Missing file or any other error is reported as closed. This was
verified against local folder, `.code-workspace`, SSH and dev-container windows. For cost control,
nothing is probed when no `Code` process runs, and only displayed rows are probed.

## Gotchas
- It depends on a VS Code implementation detail. If the lock ever goes away, everything shows closed
  but launching still works.
- Remote URIs carry percent-escaped `+` in the authority, which the .NET URI parser doesn't decode the
  way VS Code does, so they are parsed by hand (`VsCode.cs`).
- A favourite whose storage folder was pruned still launches, but shows no state.
- Two workspaces with the same folder name on different hosts looked identical. The host is now in
  the name, e.g. "develop (dev-host-01)" (`8d7d829`).

## Related
[[vscode-open-state-from-the-storage-lock]], [[vscode-workspaces]],
[[vscode-exits-when-launched-from-vscode]]

## Sources
- `ff85244`, `8d7d829`
- `docs/superpowers/specs/2026-08-26-vscode-workspace-launcher-design.md`
- `src/DevWorkspaceLauncher.Core/VsCode.cs`
