---
type: decision
title: No commit before the user's feedback; publish before asking for it
created: 2026-11-26
updated: 2026-12-14
status: permanent
decided: 2026-10-26
sources: [20dda55, docs/memory/no-commit-before-feedback.md, docs/memory/publish-before-feedback.md]
tags: [working-agreement, process]
---

# No commit before feedback; publish before asking

A working agreement between the user and Claude, not a product decision.

## Decision
1. **Don't commit** as soon as a change builds and the tests pass. Report it, let the user review and
   test, and commit only on their go-ahead.
2. Before asking for that review, **publish** the app the user actually runs. If a running copy
   locks the publish folder, stop it yourself, publish, and start it again. Since 2026-12-14
   (uncommitted) `tools/Publish-App.ps1` does all three in one step, and the memory says to use it.

## Context
- 2026-10-26: the RDP+ export script was committed before the user had seen it. The user did not want
  it in the repo and had to reset and git-ignore it themselves
  ([[keeping-the-rdp-plus-export-script-out-of-git]]).
- 2026-10-26: the new tray icon was built only to Debug. The user restarted the published app several
  times and could not find the tray.
- 2026-10-29: the user asked for running copies to be stopped automatically rather than being asked
  to close them (`20dda55`).

## Permanence
Permanent.

## Consequences
- Be careful about adding anything to the repo that touches third-party crypto or private data.
- The todo list ([[todo-list]]) is updated in the same, uncommitted, change.
- A secret scan now guards Claude's commits ([[secret-scan-before-claude-commits]]).

## Sources
- `20dda55`, `tools/Publish-App.ps1` (uncommitted as of 2026-12-14)
- `docs/memory/no-commit-before-feedback.md`, `docs/memory/publish-before-feedback.md`
