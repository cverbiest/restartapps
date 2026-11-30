---
type: decision
title: One shared configuration file in %APPDATA%, with a portable override
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-10-25
sources: [8c88885, 8e5adfa, docs/superpowers/specs/2026-10-25-winui-side-by-side-design.md, docs/development/README.md]
tags: [configuration]
---

# One shared configuration file in %APPDATA%

## Decision
The configuration file is looked up in this order:
1. `devworkspacelauncher.json` next to the executable (a portable override, also the way to run a
   development build against a test configuration);
2. `%APPDATA%\DevWorkspaceLauncher\devworkspacelauncher.json` (the shared default);
3. otherwise, migrate the first `restartapps.json` found (copy it, never delete the old one);
4. otherwise, create an empty one.

## Context
Before this, the file sat next to the exe. With two apps in two output folders
([[two-front-ends-trial]]) that would have split the configuration in two. "Losing the author's
existing configuration, or splitting it into two files that drift apart" was an anti-goal.

## Permanence
Permanent.

## Consequences
- The example configuration is no longer copied to the build output, because it would shadow the
  shared file via rule 1.
- "Convert once, keep a backup copy" became the house style for later format changes:
  `*.before-actions` ([[apps-renamed-to-actions]]), the activities conversion
  ([[activities-are-the-only-group]]), and `config.<timestamp>.bak` for `~/.ssh/config`
  ([[ssh-config-is-the-one-list]]).
- A save after a failed load is refused, so a typo in the file can't be overwritten by an empty
  configuration (`8e5adfa`). See [[configuration-store]].

## Sources
- `8c88885`, `8e5adfa`
- `docs/superpowers/specs/2026-10-25-winui-side-by-side-design.md`
- `docs/development/README.md`
