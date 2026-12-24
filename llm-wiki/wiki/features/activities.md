---
type: feature
title: Activities
created: 2026-11-26
updated: 2026-12-24
status: done
sources: [cdf4c9d, c0e9ba8, 1971e75, 1f55c4d, 8d7d829, f04c088, docs/development/architecture.md, docs/superpowers/specs/2026-10-25-winui-side-by-side-design.md]
tags: [activities]
---

# Activities

An **activity** is one click that starts (and stops) everything linked to a piece of work, such as
"Docking", "Wind down" or "Develop workspaces". Since 2026-10-27 it is the only kind of group
([[activities-are-the-only-group]]).

## What the user can do
- Create, rename, delete and edit activities on the Activities tab. Use "Add to activity" from any
  grid.
- Items and what the activity does with each:
  - actions: Start (only if not running), Stop, Restart;
  - VS Code workspaces: Open (focus if open), Close (strict title match);
  - RDP sessions: Connect;
  - SSH hosts: Connect;
  - built-in actions: whatever that action supports (e.g. Run).
- Anything an activity doesn't list is left alone. This is the big difference from the old profiles,
  which cleared every unlisted app.
- Pin an activity to the [[start-page-and-favorites]] and the [[tray]].

## How it works
- `ActivityPlanner.Plan(activity, config, isRunning)` is a **pure function**: it resolves the items,
  applies the rules (unknown or disabled items are skipped and noted, `StopMethod: None` can't be
  stopped, Restart of an unstoppable app becomes Start), and returns ordered steps plus notes. Order:
  stops and closes, a one-second wait only if something was stopped, then starts and opens.
- `ActivityRunner.RunAsync` runs the plan through [[app-controller]] and the workspace controller.
  Workspace opens go in one batch, 400 ms apart, so VS Code gets a pause between windows.
- Hand-written JSON is forgiving: lower-case actions, a missing `Action`, and `null` lists all load
  with defaults (`8e5adfa`).
- Missing items (a renamed SSH alias, a deleted session) are logged and skipped. The rest of the run
  goes on.

## History
- 2026-10-25: added next to profiles and sessions, edited in JSON only (`1971e75`, `1f55c4d`).
- 2026-10-27: the only group, with an editor, RDP sessions and Add to activity (`8d7d829`).
- 2026-10-30: SSH hosts (`f04c088`).
- 2026-12-03: the editor dialog widened to 720; at WinUI's default 548 the remove buttons were cut
  off (`c0e9ba8`, see [[windows-app-sdk]]).
- 2026-12-24: the WinForms app converts old profiles and sessions too, and its activities use SSH
  tunnels and ask about networks (`cdf4c9d`).
- Later (todo): activities inside activities.

## Related
[[navigationview-invoke-bounce]], [[vscode-exits-when-launched-from-vscode]], [[launch-item]]

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- `1971e75`, `1f55c4d`, `8e5adfa`, `8d7d829`, `f04c088`, `c0e9ba8`
- `docs/development/architecture.md` ("Activities")
- `docs/superpowers/specs/2026-10-25-winui-side-by-side-design.md`
