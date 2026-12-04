---
type: decision
title: No employer- or environment-specific names in the repo
created: 2026-11-28
updated: 2026-12-03
status: permanent
decided: 2026-11-28
sources: [c237dae, CLAUDE.md]
tags: [process, privacy, claude-code]
---

# No employer- or environment-specific names in the repo

## Decision
Code, tests, docs, examples and this wiki use placeholders or fictional names, never real ones from
the machine the project is developed on. The fictional set: company Contoso (`contoso.local`,
domain `CONTOSO`), `example.com`, user `alex`, hosts like `dev-host-01`, `rds01`, `demo01`, VPN
`contoso-vpn`.

## Context
Test data and examples had been written from the developer's real environment: internal host
names, domains, a VPN name, a Windows domain and user names. The project is about the tool, not
the place it is used, and the repo is pushed to GitHub. The user asked for the wiki to hold no
employer-specific knowledge and then for placeholders or fictional names everywhere (2026-11-28).

## Alternatives considered
- Scrubbing only the wiki: rejected; the user extended it to the whole repo.
- Rewriting git history to remove the names from old commits: not done; it needs a force-push and
  only happens if the user asks.

## Permanence
Permanent: stated as a standing rule in the root `CLAUDE.md`, with no end trigger.

## Consequences
- The `LICENSE` copyright line is authorship, not an example, and stays.
- The wiki schema (`llm-wiki/CLAUDE.md`) has the same rule for wiki pages, and lint checks for it.
- Real names from configs, commit messages or transcripts must be replaced when they are quoted.
- Complements [[secret-scan-before-claude-commits]], which looks for credentials, not names.
- The [[user-guide]] uses one fictional setup (Contoso, user `alex`) in `docs/user/demo/`, and its
  screenshots are made only in a clean Windows, never on the developer's desktop
  ([[screenshot-tooling]]), so images can't leak names either.

## History
- 2026-11-28: decided; applied to the wiki, then to the repo in `c237dae`.
- 2026-12-03: extended to images by the user guide's screenshot rule (`025e886`).

## Sources
- `c237dae`, `025e886`
- `CLAUDE.md` (repo root), section "No employer- or environment-specific names"
- [[commit-c237dae-fictional-names]]
