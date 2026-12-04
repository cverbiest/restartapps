---
type: decision
title: The user guide is updated with each change
created: 2026-12-03
updated: 2026-12-03
status: permanent
decided: 2026-11-30
sources: [025e886, CLAUDE.md, docs/user/MAINTAINING.md]
tags: [docs, user-guide, process]
---

# The user guide is updated with each change

## Decision
A change users can see updates its [[user-guide]] page **in the same change**: the text, the demo
data when the feature has settings, and the shot list. Screenshots are re-taken with the script in a
clean Windows, **never on the developer's own desktop**.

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

## Sources
- `025e886`
- `CLAUDE.md`, `docs/user/MAINTAINING.md`, `docs/superpowers/plans/todo.md`
