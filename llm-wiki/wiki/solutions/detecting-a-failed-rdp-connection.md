---
type: solution
title: Knowing whether an RDP connection succeeded
created: 2026-11-26
updated: 2026-11-26
attempts: 2
resolved: yes
sources: [95b8b51, docs/superpowers/plans/todo.md, src/DevWorkspaceLauncher.Core/RdpLauncher.cs]
tags: [rdp, mstsc, ux]
---

# Knowing whether an RDP connection succeeded

## Problem
After clicking Connect, nothing said whether the session came up. A missing credential or an
unreachable host left the user guessing.

## Attempts
The todo list shows the fix grew in two steps, both in `95b8b51`:
1. **A small always-on-top connect window** that closes once the session is up. On failure it shows
   why, with Retry, Close and a quick fix (missing credential: open Credential Manager).
2. **Also catch mstsc's own error**: when the computer can't be reached, mstsc shows its own
   "can't connect" dialog and **keeps running**, so "mstsc exited" was not a reliable failure signal.
   Retry and Close now also close that mstsc.

## What worked
`RdpLauncher.WaitForConnectionAsync` polls every 250 ms:
- mstsc keeps its session window **hidden until connected** (only its progress, credential and error
  dialogs show), so a visible session window means **Connected**;
- an mstsc error dialog (window class `#32770`) means **Failed**;
- mstsc exiting means **Exited** (for example, the user cancelled).

`Dismiss` kills an mstsc that is still showing its error and has no session window.

## Gotchas
- This relies on how mstsc shows its windows, an implementation detail like
  [[detecting-open-vscode-workspaces]].
- The window sits at the top left of the primary monitor.

## Related
[[rdp-sessions]], [[rdp-launcher]], [[mstsc]]

## Sources
- `95b8b51`
- `docs/superpowers/plans/todo.md` ("rdp sessions")
- `src/DevWorkspaceLauncher.Core/RdpLauncher.cs` (`WaitForConnectionAsync`, `Dismiss`)
