---
type: feature
title: VS Code workspaces
created: 2026-11-26
updated: 2026-11-30
status: done
sources: [d6fecd6, 10a3136, eb15447, b9d7856, ff85244, 96d7ee3, 8d7d829, docs/superpowers/specs/2026-08-26-vscode-workspace-launcher-design.md]
tags: [vscode]
---

# VS Code workspaces

## What the user can do
- See the recent VS Code workspaces and folders (local, `.code-workspace`, SSH, WSL, dev containers),
  most recent first, with which ones are **open**, the remote host, and when each was last used.
- Star favourites (saved in the `"Workspaces"` config section). Double-click opens a workspace, or
  focuses it if it is already open.
- Open or Close the selected rows. Close posts `WM_CLOSE`, never kills, and only when exactly one
  window matches. An optional `WindowTitle` wildcard resolves ambiguity.
- Pin workspaces and put them in [[activities]].
- A workspace can need a network (Network on the toolbar, a Network column); launching it without
  that network asks first; on an SSH host it needs the host's network unless it
  names its own ([[network-requirements]]). The grid has column filters
  ([[grid-search-and-filters]]). (`d6fecd6`, `10a3136`)

## How it works
- Discovery reads `%APPDATA%\Code\User\workspaceStorage\<id>\workspace.json`, and open state comes from
  a lock probe ([[detecting-open-vscode-workspaces]],
  [[vscode-open-state-from-the-storage-lock]]).
- Launch: `Code.exe --folder-uri` or `--file-uri`. VS Code focuses a workspace it already has open.
  The executable is `VsCodeExecutable` from the config, else the usual install paths, else `code.cmd`
  on PATH.
- `ELECTRON_RUN_AS_NODE` is removed from the environment ([[vscode-exits-when-launched-from-vscode]]).

## History
- 2026-08-26/27: design and plan (`eb15447`, `b9d7856`). The plan is 1,923 lines, the longest doc in
  the repo.
- 2026-10-10: shipped in WinForms (Krypton navigator tab) with sessions (`ff85244`).
- 2026-10-25: WinUI Workspaces page (`96d7ee3`).
- 2026-10-27: renamed "VS Code workspaces", made like the other grids, host in the name, Last used
  column, sessions became activities (`8d7d829`).

> [!note] Spec vs today
> The spec's non-goals included "Closing or killing VS Code windows" and "Workspaces as part of
> profiles". Both happened anyway: Close Ticked shipped in `ff85244`, and workspaces are in activities.

## Sources
- `eb15447`, `b9d7856`, `ff85244`, `96d7ee3`, `8d7d829`, `0c2b155`
- `docs/superpowers/specs/2026-08-26-vscode-workspace-launcher-design.md`
- `docs/superpowers/plans/2026-08-27-vscode-workspace-launcher.md`
- `d6fecd6`, `10a3136`
