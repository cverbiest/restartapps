---
type: solution
title: The published WinUI app crashes at startup (0xC000027B)
created: 2026-11-26
updated: 2026-11-26
attempts: 1
resolved: yes
sources: [0c5cfb1, docs/development/README.md]
tags: [winui, publish, build]
---

# Published WinUI app crashes at startup

## Problem
The app ran fine with `dotnet run`, but the **published** app exited at startup with `0xC000027B`.

## Attempts
Only the diagnosis and fix are recorded (`0c5cfb1`, the day after the WinUI app landed):
- An **unpackaged** publish leaves out the app's own resource index, `DevWorkspaceLauncher.WinUI.pri`.
- Without it, the compiled XAML can't load.

## What worked
A build target, `CopyAppPriToPublishDir`, copies the `.pri` file into the publish folder after
publishing.

## Gotchas
- **Always start the *published* exe once after changing the build**, not just `dotnet run`
  (`docs/development/README.md`). This is the same lesson as [[no-commit-before-feedback]]'s "publish
  before asking": the published build is what the user runs.
- When the publish was slimmed later ([[slimming-the-winui-publish]]), this target had to keep working.

## Related
[[winui-app]], [[windows-app-sdk]]

## Sources
- `0c5cfb1`
- `docs/development/README.md`
