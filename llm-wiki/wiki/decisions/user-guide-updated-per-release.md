---
type: decision
title: The user guide is updated per release, not per feature
created: 2026-12-14
updated: 2026-12-14
status: permanent
decided: 2026-12-05
sources: [9f01db1, CLAUDE.md, docs/user/MAINTAINING.md, docs/memory/docs-at-release.md]
tags: [docs, user-guide, process]
---

# The user guide is updated per release

## Decision
The [[user-guide]] (text, demo data, shot list in `tools/docs/screenshots.psd1`, screenshots) is
brought up to date **when a release is made**, in one pass over what users can see that changed.
Feature work leaves `docs/user/` alone unless the user asks, and doesn't offer to re-take shots.
Screenshots are still taken only in a clean Windows, never on the developer's desktop.

## Context
After the feature batch of `c373334` (copy menus, ssh-copy-id, tab rail) updated the guide and asked
to re-take every screenshot, the user called per-feature screenshots churn (2026-12-05).

## Alternatives considered
- Per change ([[user-guide-kept-with-the-code]]): the previous rule; too much churn.

## Permanence
Permanent: a standing rule in `CLAUDE.md` and `docs/user/MAINTAINING.md`, committed in `9f01db1`.

## Consequences
- User-visible changes are noted in the commit message and the [[todo-list]] ("User guide: at the
  next release") so the release pass can find them.
- The guide lags the app between releases.

## History
- 2026-12-05: asked for by the user; `4c5fb27` already followed it.
- 2026-12-09: committed (`9f01db1`).

## Sources
- `9f01db1`
- `CLAUDE.md`, `docs/user/MAINTAINING.md`, `docs/memory/docs-at-release.md`
