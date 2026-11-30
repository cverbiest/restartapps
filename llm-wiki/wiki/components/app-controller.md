---
type: component
title: AppController
created: 2026-11-26
updated: 2026-11-26
sources: [edad97e, e1bd046, docs/development/architecture.md, src/DevWorkspaceLauncher.Core/AppController.cs]
tags: [actions, core]
---

# AppController

**Where:** `src/DevWorkspaceLauncher.Core/AppController.cs`.

## Responsibilities
- **Is it running?** For `StopMethod: Window`, a window matching `WindowAumid` exists. Otherwise, a
  process with the command line's executable name exists. Script hosts (pwsh, cmd, …) are never
  "running" (`IsTracked`, uncommitted).
- **Stop**: by process, or by `WM_CLOSE` to matching windows, waiting up to three seconds and logging
  refusals ([[stopping-browser-pwas]]). Never by process for a script action.
- **Start**: the command line, or elevated through UAC when `RunAsAdministrator` (uncommitted).
- Bulk operations ("Kill && Start Selected", "Restart Selected"), used by the Actions tab and by
  [[activities]].

## Related
[[actions]], [[pwa-aumid]], [[core-library]]

## Sources
- `edad97e`, `e1bd046`
- `docs/development/architecture.md`
- `src/DevWorkspaceLauncher.Core/AppController.cs` (incl. uncommitted changes)
