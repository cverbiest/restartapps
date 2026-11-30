---
type: feature
title: Output capture for applications
created: 2026-11-30
updated: 2026-11-30
status: done
sources: [d6fecd6, src/DevWorkspaceLauncher.Core/CapturedOutput.cs, src/DevWorkspaceLauncher.WinUI/OutputWindow.cs]
tags: [actions, scripts]
---

# Output capture

## What the user can do
An application (typically a script or a command-line tool) has a **Show output** option:
- **Not captured**: only its own window, as before.
- **In the activity log**: each line is logged as `name: line`, then the exit code.
- **In an output window**: non-modal, live, copyable; it stays open after the program ends.

It works for programs that [[actions|run as administrator]] too, and the program keeps its own
console, so it can still ask for input.

## How it works
The launcher cannot read the pipes of an elevated process. So `CapturedOutput` (Core,
`CapturedOutputTests.cs`) runs the command line inside a small PowerShell wrapper that runs it
through `cmd /c` exactly as written, merges error output in, and copies each line both to its console
and to a file in `%TEMP%\<code name>\output`. The launcher tails that file; the wrapper writes the
exit code to a second file. `OutputFollower` / `OutputWindow` (WinUI) show it and delete the files
afterwards. [[app-controller]] decides when to go through the wrapper.

The evidence for how this design was reached is thin: it landed in one commit.

## Related
[[actions]], [[app-controller]], [[host-checks]] (a connect script's output can be watched this way)

## Sources
- `d6fecd6`
- `src/DevWorkspaceLauncher.Core/CapturedOutput.cs`, `src/DevWorkspaceLauncher.WinUI/OutputWindow.cs`
