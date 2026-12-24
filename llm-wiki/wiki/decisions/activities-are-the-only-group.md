---
type: decision
title: Activities are the only kind of group
created: 2026-11-26
updated: 2026-12-24
status: permanent
decided: 2026-10-27
sources: [cdf4c9d, 1971e75, 8d7d829, docs/superpowers/plans/todo.md, docs/development/architecture.md]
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
- The [[winforms-app]] lost sight of profiles and sessions until `cdf4c9d` ([[winforms-left-behind-for-now]]).
- The profile rule "unlisted apps are cleared" is gone. An activity leaves unlisted items alone.

> [!note] Resolved 2026-12-03
> `docs/development/architecture.md` used to say "RDP sessions are expected to become a third item
> list on `Activity` … nothing for that exists yet", although activities connect RDP sessions since
> `8d7d829` and SSH hosts since `f04c088`. Rewritten in `025e886`; `ProfileOperations` and
> `SessionOperations` are now described as WinForms-only.

## History
- 2026-10-25: activities added next to profiles and sessions (`1971e75`).
- 2026-10-27: activities became the only group (`8d7d829`).
- 2026-12-24: also in the WinForms app; both apps convert, through `ConfigurationSession` (`cdf4c9d`).

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- `1971e75`, `8d7d829`, `f04c088`
- `docs/superpowers/plans/todo.md` ("Activities are the only group")
- `docs/development/architecture.md`
