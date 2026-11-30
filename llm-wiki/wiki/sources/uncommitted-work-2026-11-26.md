---
type: source
title: Uncommitted work as of 2026-11-26
created: 2026-11-26
updated: 2026-11-30
sources: [git diff (working tree)]
tags: [uncommitted]
---

# Uncommitted work as of 2026-11-26

The working tree held changes on top of `cd0a0e7`, waiting for the user's review
([[no-commit-before-feedback]]):

- **Host checks**: `HostChecks.cs`, `HostChecksTests.cs`, start page and details window
  ([[host-checks]]).
- **Script actions**: dropped `.ps1` files run with pwsh. Script-host actions are never "running"
  (`DroppedApps.cs`, `AppController.cs`, `Native.cs`, `CommandLineParserTests.cs`) ([[actions]]).
- **Run as administrator** on an application (UAC; a cancelled prompt is logged) ([[app-controller]]).
- Network status tweaks (`Networks.cs`, `NetworkStatus.cs`, `NetworkDetailsWindow.cs`).
- `todo.md` marks all three as done.

These are recorded as work in progress. The next ingest should confirm them against the commit that
lands them.

**Landed 2026-11-29 in `d6fecd6`**, together with the Networks tab, network requirements and output
capture ([[commits-d6fecd6-to-61e4e91]]).

## Sources
- `git status`, `git diff` in the repo, 2026-11-26
