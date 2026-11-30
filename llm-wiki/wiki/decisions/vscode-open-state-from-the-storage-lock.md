---
type: decision
title: VS Code open state comes from the workspace storage lock
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-08-26
sources: [ff85244, docs/superpowers/specs/2026-08-26-vscode-workspace-launcher-design.md]
tags: [vscode]
---

# VS Code open state comes from the storage lock

## Decision
Whether a VS Code window has a workspace open is answered by opening
`workspaceStorage\<id>\state.vscdb` with `FileShare.None`: a sharing violation means it is open.
Recent workspaces are discovered from `workspaceStorage\<id>\workspace.json`, ordered by the folder's
last-write time.

## Context and alternatives
This was investigated on the development machine. See [[detecting-open-vscode-workspaces]] for the
rejected approaches (window titles, `state.vscdb`'s recent list, `storage.json`).

## Permanence
Permanent, with a known risk: it reads an implementation detail of VS Code. If a future version stops
holding the lock, every row shows "closed", but launching still works.

## Sources
- `ff85244`
- `docs/superpowers/specs/2026-08-26-vscode-workspace-launcher-design.md`
