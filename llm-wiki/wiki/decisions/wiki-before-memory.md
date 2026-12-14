---
type: decision
title: The wiki is the agent's main knowledge; memory is the inbox
created: 2026-12-14
updated: 2026-12-14
status: permanent
decided: 2026-12-14
sources: [CLAUDE.md, llm-wiki/CLAUDE.md]
tags: [process, claude-code, memory]
---

# The wiki is the agent's main knowledge; memory is the inbox

## Decision
This wiki is written by the agent, for the agent, and is the first place to look for project
knowledge. Its catalog (`llm-wiki/index.md`) is loaded at the start of every session. It **takes
priority over `docs/memory/`**. New facts and working agreements still go to `docs/memory/` first,
because the wiki is only edited during an ingest; they hold until the next ingest takes them in.

Precedence: the code, then the wiki, then memory. A memory written or changed after the last
ingest (`log.md` watermark) is newer than the wiki and holds until then.

## Context
On 2026-12-14 the user asked why memory wasn't kept in the wiki. The answer was that the two were set
up separately: memory moved into the repo on 2026-10-26 ([[project-memory-lives-in-the-repo]]) and
the wiki came a month later as a reader of it. The user then said reading the wiki should have
priority: memory is fine for new facts, but in general the wiki is for the agent, organised by the
agent for itself.

## Alternatives considered
- Memory as the main source, the wiki as background: how it was until 2026-12-14. Memories drift
  (e.g. `app-rename-expected.md`, `rdp-launcher-plan.md`) while the wiki flags them.
- Memories written straight into the wiki: rejected for now, because the wiki is not edited during
  normal coding work, and a new memory must count at once.

## Permanence
Permanent: the user stated it as the general rule. The `CLAUDE.md` change was uncommitted as of
2026-12-14.

## Consequences
- Every ingest must take in each memory changed since the watermark, so nothing lives only in
  memory for long ([[project-memory-and-dev-docs]] maps memories to pages).
- The wiki still never writes to `docs/memory/`; stale memories are flagged, not fixed.
- About 8 KB of index is loaded per session.

## History
- 2026-12-14: asked for by the user; `CLAUDE.md` reordered (uncommitted).

## Sources
- `CLAUDE.md` (uncommitted as of 2026-12-14), `llm-wiki/CLAUDE.md`
- Claude Code session of 2026-12-14 (summarized)
