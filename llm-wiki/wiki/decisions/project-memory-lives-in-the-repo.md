---
type: decision
title: Project memory and the todo list live in the repo; per-PC steps don't
created: 2026-11-26
updated: 2026-12-14
status: permanent
decided: 2026-10-26
sources: [70c6bb2, 670807e, 40e60d9, docs/memory/todo-list.md]
tags: [process, claude-code]
---

# Project memory lives in the repo; per-PC steps don't

## Decision
Claude's project memories live in `docs/memory/`, loaded through the root `CLAUDE.md`, so they are the
same on every computer. The [[todo-list]] (`docs/superpowers/plans/todo.md`) is tracked in git.
Facts that belong to **one machine** stay in that machine's own Claude memory instead.

## Context
- 2026-10-26: memories were moved into the repo (`70c6bb2`).
- 2026-11-21: "copy the single-file build to H:\ after publishing" was added to the project memory
  (`670807e`). The next day it was reverted (`40e60d9`): it is specific to one PC.

## Permanence
Permanent.

## Consequences
This wiki reads `docs/memory/` as a source but doesn't write to it. Since 2026-12-14 the wiki takes
priority and memory is the inbox for new facts ([[wiki-before-memory]]).
- Per-PC steps go in tools with a git-ignored local file instead: `tools/Publish-App.ps1` reads its
  copy targets from `publish.local.json` (uncommitted as of 2026-12-14).

## History
- 2026-10-26: moved into the repo.
- 2026-11-22: the "per-PC facts stay out" refinement (`40e60d9` reverts `670807e`).
- 2026-12-14: the wiki gets priority over memory ([[wiki-before-memory]]).

## Sources
- `70c6bb2`, `670807e`, `40e60d9`
- `docs/memory/todo-list.md`, `CLAUDE.md` (repo root)
