---
type: decision
title: Activities are the only kind of group
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-10-27
sources: [1971e75, 8d7d829, docs/superpowers/plans/todo.md, docs/development/architecture.md]
tags: [activities, configuration]
---

# Activities are the only kind of group

## Decision
App **profiles** and workspace **sessions** are replaced by [[activities]]. On startup they are
converted once into activities with the same names, after a copy of the configuration is kept. An
activity can hold any [[launch-item]]: actions (start / stop / restart), workspaces (open / close),
RDP sessions and SSH hosts (connect). The storage leaves room for activities inside activities
"later".

## Context
By 2026-10-25 there were three overlapping one-click groupings: profiles (which *clear* every app
they don't list), sessions (open workspaces) and the new activities (which leave unlisted items
alone). The todo item "Split the app definitions and the app profile definitions" was settled on
2026-10-27 by merging the groups instead.

## Alternatives considered
The 2026-10-25 spec kept profiles and sessions working "exactly as today" next to activities, while
already saying activities "replace the need for two separate kinds of one-click button over time".
This decision brought that forward two days later.

## Permanence
Permanent. The old structures are converted, and the [[winui-app]] no longer shows them.

## Consequences
- An Activities tab (create, rename, delete, edit items) replaced editing the JSON by hand.
- Every grid got "Add to activity".
- The [[winforms-app]] lost sight of profiles and sessions ([[winforms-left-behind-for-now]]).
- The profile rule "unlisted apps are cleared" is gone. An activity leaves unlisted items alone.

> [!warning] Contradiction
> `docs/development/architecture.md` still lists `ProfileOperations` and `SessionOperations`, and
> says "RDP sessions are expected to become a third item list on `Activity` … nothing for that exists
> yet". Since `8d7d829` activities do connect RDP sessions, and since `f04c088` SSH hosts too.

## History
- 2026-10-25: activities added next to profiles and sessions (`1971e75`).
- 2026-10-27: activities became the only group (`8d7d829`).

## Sources
- `1971e75`, `8d7d829`, `f04c088`
- `docs/superpowers/plans/todo.md` ("Activities are the only group")
- `docs/development/architecture.md`
