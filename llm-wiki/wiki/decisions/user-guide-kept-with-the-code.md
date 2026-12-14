---
type: decision
title: The user guide is updated with each change
created: 2026-12-03
updated: 2026-12-14
status: superseded
superseded-by: "[[user-guide-updated-per-release]]"
decided: 2026-11-30
sources: [025e886, 9f01db1, CLAUDE.md, docs/user/MAINTAINING.md]
tags: [docs, user-guide, process]
---

# The user guide is updated with each change

## Decision
A change users can see updates its [[user-guide]] page **in the same change**: the text, the demo
data when the feature has settings, and the shot list. Screenshots are re-taken with the script in a
clean Windows, **never on the developer's own desktop**.

> [!note] Superseded 2026-12-09
> `9f01db1` committed the change below; see [[user-guide-updated-per-release]].
>
> Earlier note (2026-12-08): the parent `CLAUDE.md`, `docs/user/MAINTAINING.md` and a new memory, `docs/memory/docs-at-release.md`,
> have uncommitted edits that replace this rule: the guide (text, demo data, shot list, screenshots) is
> updated **when a release is made**, in one pass, and feature work leaves `docs/user/` alone. The memory
> dates it 2026-12-05: re-taking every screenshot after a feature batch (`c373334`) was churn. `4c5fb27`
> already followed the new rule. Not treated as decided until committed; if it is, this page becomes
> superseded by a "guide updated per release" decision.

## Context
The user asked for a guide that is "easy to update when features change", with a fictional sample
configuration and screenshots (todo, 2026-11-30). A guide written once and left behind would repeat
what happened to `docs/development` ([[project-memory-and-dev-docs]]).

## Alternatives considered
- A long README with the user content: what existed before; it was 482 lines and partly outdated.
  It became an overview pointing to the guide.
- Screenshots taken by hand: rejected because they would show real hosts and networks
  ([[no-employer-specific-names]]) and would not be redone after changes.

## Permanence
Permanent: it is stated as a standing rule in the parent `CLAUDE.md` ("User guide" section), with
the how-to in `docs/user/MAINTAINING.md`.

## Consequences
- Feature work also touches `docs/user/`, `docs/user/demo/` and `tools/docs/screenshots.psd1`.
- Re-taking shots needs the screenshot VM or Windows Sandbox ([[screenshot-tooling]]).
- Bugs show up while taking shots: the first run found four ([[commits-c0e9ba8-to-025e886]]).

## History
- 2026-11-30: guide started. 2026-12-03: rule committed in `CLAUDE.md` with the guide (`025e886`).
- 2026-12-05: last followed in `c373334`.
- 2026-12-09: superseded by [[user-guide-updated-per-release]] (`9f01db1`).

## Sources
- `025e886`
- `CLAUDE.md`, `docs/user/MAINTAINING.md`, `docs/superpowers/plans/todo.md`
- `9f01db1`, `docs/memory/docs-at-release.md`
