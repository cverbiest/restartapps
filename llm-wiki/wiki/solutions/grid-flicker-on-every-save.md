---
type: solution
title: Grids flashed and lost their scroll position on every save
created: 2026-11-26
updated: 2026-11-26
attempts: 2
resolved: yes
sources: [8d7d829, bc2469a]
tags: [winui, grids, ux]
---

# Grids flashed on every save

## Problem
Every save (a pin, an edit) and every window activation rebuilt the whole grid. It **flashed** and
could **scroll the current row out of view**.

## Attempts
1. **Keep the selection across refreshes** (`8d7d829`, "every grid keeps its selection when it
   refreshes"): the selection survived, but the grid was still rebuilt.
2. **Update rows in place** (`bc2469a`): `GridRows.Sync` matches rows by key, updates the rows that
   stay through one-way bindings, and only inserts, removes or moves rows that changed.

## What worked
`GridRows.Sync`. RDP sessions and SSH hosts got row wrapper classes for it, like the other grids.

## Gotchas
- Every grid needs a stable key per row (alias for SSH, name for RDP, URI for workspaces).
- A new grid must use row wrappers and `GridRows.Sync` from the start ([[consistent-ux-across-tabs]]).

## Related
[[winui-app]], [[consistent-ux-across-tabs]]

## Sources
- `8d7d829`, `bc2469a`
