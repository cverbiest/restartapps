---
type: solution
title: VS Code exits silently when the launcher was started from inside VS Code
created: 2026-11-26
updated: 2026-11-26
attempts: 1
resolved: yes
sources: [0c2b155, docs/superpowers/plans/todo.md, src/DevWorkspaceLauncher.Core/VsCode.cs]
tags: [vscode, environment]
---

# VS Code exits when launched from a launcher started inside VS Code

## Problem
Running the "Develop workspaces" activity did not open a remote (SSH) workspace. Nothing was logged
as failing: the activity "silently skipped" its workspaces.

## Attempts
The sources record only the diagnosis and the fix, so the evidence for the debugging path is thin:
- The launcher had been started from inside VS Code (a terminal or a debug session), so it inherited
  `ELECTRON_RUN_AS_NODE=1`.
- `Code.exe` then runs as plain Node, rejects `--file-uri`, and exits without opening a window.

## What worked
Remove `ELECTRON_RUN_AS_NODE` from the environment of every VS Code process the launcher starts
(`VsCode.cs`).

## Gotchas
- This only happens in development runs (`dotnet run` from a VS Code terminal), not in the published
  app started from the tray, which makes it easy to misread as a bug in the activity.
- It is a cousin of [[launched-apps-miss-new-path-entries]]: both are about the environment the
  launcher hands down to what it starts.

## Related
[[vscode-workspaces]], [[activities]]

## Sources
- `0c2b155`
- `docs/superpowers/plans/todo.md` ("Activities are the only group")
- `src/DevWorkspaceLauncher.Core/VsCode.cs`
