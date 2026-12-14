# CLAUDE.md — Developer Workspace Launcher wiki

This directory is an **LLM-maintained wiki** about the **Developer Workspace Launcher** project
(the repo one level up, `C:\development\restartapps`). It follows Karpathy's "LLM Wiki" pattern:
Claude reads the sources, writes and maintains every wiki page, and keeps the pages linked and
current. The user picks the sources, asks questions, and reads the results (in Obsidian or any
markdown viewer).

The user is new to Obsidian. Use plain conventions that also read well outside Obsidian, and when
an Obsidian feature would help (graph view, Dataview, backlinks), mention it briefly.

Write in **English**.

## What this wiki is for

The wiki is written by Claude, for Claude: it is the agent's **main knowledge of the project**,
organised the way the agent finds most useful. It takes priority over `../docs/memory/`, which is
the inbox for new facts until an ingest takes them in (see the parent `CLAUDE.md` and
[[wiki-before-memory]]).

Most of what the project knows already lives in its code, specs and plans. The wiki adds what is
hard to see from them:

1. **Hard-won solutions.** Problems that took several attempts. Record what was tried, why each
   attempt failed, and what finally worked. These are the most valuable pages, so take extra care
   with them.
2. **Decisions.** What was decided, when, why, which alternatives were rejected, and whether the
   decision is **permanent** or **temporary**. A temporary decision also records what would end it.
3. **The shape of the project.** Components, features, external tools and concepts, and how they
   connect, so a question can be answered from a few pages rather than by re-reading the repo.

## Layout

```
llm-wiki/
├── CLAUDE.md          this schema (co-evolved with the user)
├── index.md           catalog of every wiki page, by category, one line each
├── log.md             append-only timeline of ingests, queries and lint passes
├── overview.md        one-page "what is this project, where does it stand" synthesis
├── raw/               extra sources that are not in the repo (pasted notes, screenshots,
│   └── assets/        transcripts, exported chats). Immutable: read, never edit.
└── wiki/
    ├── sources/       one summary page per ingested source or batch of commits
    ├── components/    code units: projects, key classes, the tray, pages, tools
    ├── features/      user-visible capabilities (RDP launch, SSH hosts, window positions …)
    ├── decisions/     one page per decision, with status
    ├── solutions/     hard-won fixes and the attempts behind them
    ├── concepts/      domain ideas and external things (mstsc, RDP+, monitor setups, WinUI …)
    └── questions/     answers to queries worth keeping
```

Create folders only when the first page needs them.

## Sources

The main source is **the project itself, read in place**. Do not copy repo files into `raw/`.
Read them where they are, and cite them by repo-relative path.

| Source | Where | What it gives the wiki |
|---|---|---|
| Git history | `git -C .. log`, `git -C .. show <hash>` | timeline, trial-and-error sequences, reverts |
| Specs | `../docs/superpowers/specs/*.md` | designs and the decisions inside them |
| Plans and todo | `../docs/superpowers/plans/*.md` | phases, what changed along the way, done and open items |
| Project memory | `../docs/memory/*.md` | standing decisions and working agreements |
| Developer docs | `../docs/development/*.md`, `../README.md` | architecture, build and run instructions |
| Code and tests | `../src/**`, `../tests/**`, `../RestartApps.ps1` | what actually exists, as opposed to what was planned |
| Extra material | `raw/` | anything the user drops in |

Optional, **only when the user asks for it**: Claude Code session transcripts for this project
(under the user's `~/.claude/projects/` folder). They are the richest record of trial and error,
but they are long and private. Summarize them and never quote large chunks.

Rules:
- **Never modify the project** (anything outside `llm-wiki/`) or anything in `raw/`. The wiki
  is the only thing Claude writes here.
- `../docs/memory/` is the project's own memory and is maintained under the parent `CLAUDE.md`.
  The wiki **reads** it as a source but does not write to it. When the two disagree, flag it on
  the wiki page and tell the user, but don't "fix" the memory from here.
- Uncommitted changes in the repo are work in progress. You may mention them, but mark them as
  such (`(uncommitted as of YYYY-MM-DD)`) and don't treat them as decided.
- **No employer- or environment-specific knowledge.** The wiki is about the tool, not about the
  place it is used. Don't write the employer's name, its internal host or server names, domains,
  IP addresses, network or VPN names, share paths, user names, colleagues, customers or internal
  tools, even when a source (a commit message, a config file, a transcript) contains them. Use a
  generic placeholder instead (`dev-host-01`, `a remote SSH workspace`, `the office network`).
  Public tools and products (mstsc, RDP+, WezTerm, VS Code) are fine.

## Page conventions

### File names and links

- File names are lowercase kebab-case, unique across the **whole** wiki (Obsidian resolves links
  by file name), e.g. `wiki/features/window-positions-per-monitor-setup.md`.
- Link between pages with Obsidian wikilinks: `[[window-positions-per-monitor-setup]]`, or
  `[[window-positions-per-monitor-setup|window positions]]` for custom text. Link generously: every
  component, feature, decision or concept mentioned on a page should link to its page if it has
  one.
- Cite sources inline, in a form the user can follow:
  - commits: `` `cd0a0e7` ``
  - files: `` `src/DevWorkspaceLauncher.Core/Networks.cs` `` (repo-relative)
  - docs: `` `docs/superpowers/specs/2026-10-29-ssh-hosts-design.md` ``
  - raw material: `[[raw/filename]]`
- Each page ends with a `## Sources` list of everything it draws on.

### Frontmatter (every wiki page)

```yaml
---
type: source | component | feature | decision | solution | concept | question
title: Human readable title
created: 2026-11-26
updated: 2026-11-26
sources: [cd0a0e7, docs/superpowers/specs/2026-10-29-ssh-hosts-design.md]
tags: [rdp, tray]
---
```

Dataview can later turn these fields into tables, such as "all temporary decisions".

### Decision pages (`wiki/decisions/`)

Extra frontmatter:

```yaml
status: permanent | temporary | superseded | revisit
decided: 2026-10-25          # best known date; use the first commit/doc that shows it
superseded-by: "[[other-decision]]"   # only when status is superseded
```

Body sections:
- **Decision**: one or two sentences.
- **Context**: the problem or pressure behind it.
- **Alternatives considered**: and why each was rejected, if known.
- **Permanence**: why it is permanent, or, if temporary, **what would end it** (a trigger, a
  phase, a date) and what is expected to replace it.
- **Consequences**: what it constrains elsewhere (link the affected pages).
- **History**: dated changes in status.

If a source doesn't say whether a decision is permanent or temporary, don't guess. Set
`status: revisit` and add the question to the "Open questions" list in `overview.md`.

### Solution pages (`wiki/solutions/`)

Extra frontmatter: `attempts: <number>`, `resolved: yes | partly | no`.

Body sections:
- **Problem**: the symptom, as the user experienced it.
- **Attempts**: a numbered list, each with what was tried, the evidence (commit or file), and
  why it failed or was dropped.
- **What worked**: the final approach and *why* it works.
- **Gotchas**: what to watch out for if this area is touched again.
- **Related**: the components, features and decisions involved.

How to spot trial and error in the sources:
- several commits touching the same files or feature within a short span
- reverts, or commits whose messages say "fix", "again", "really", "instead", "back to"
- todo or plan items that were reworded, re-opened or replaced
- a spec saying one thing and the code doing another

When the evidence for a solution is thin, say so on the page instead of inventing attempts.

### Other page types

- **Component**: purpose, where it lives (paths), responsibilities, collaborators (links), and the
  decisions and solutions that shaped it.
- **Feature**: what the user can do, how it works (links to components), status (planned,
  partial, done), and its history.
- **Concept**: what it is, why it matters to this project, and where it appears.
- **Source summary**: what the source is, key takeaways, and the pages created or updated from it.
  For a commit batch, list the commit range and group the commits by theme.
- **Question**: the question as asked, the answer, and links to the pages it relied on.

## Workflows

### Ingest (batch by default)

The user prefers **batch ingestion with little supervision**. When asked to ingest or update:

1. **Find what's new.** Read the last `ingest` entries in `log.md` to get the last ingested commit
   (`watermark: <hash>`). New commits are `git -C .. log --reverse <hash>..HEAD`. On the first run,
   take the whole history. Also check for new or changed docs and new files in `raw/`.
2. **Read** the new material: commit messages and diffs (skim large diffs, and read closely where
   the same area changed more than once), plus changed specs, plans, memory and raw files. Every
   memory added or changed since the watermark must end up on a wiki page, since the wiki takes
   priority over memory.
3. **Write or update pages**: a source summary for the batch, then the affected component, feature,
   concept, decision and solution pages. A batch typically touches many pages. Update existing
   pages rather than creating near-duplicates.
4. **Flag contradictions** on the affected pages with a callout:
   `> [!warning] Contradiction` … naming both sources. Do this when a newer source overrides an
   older claim, or a doc disagrees with the code. Update the decision's status if needed.
5. **Update `index.md`** and, if the big picture moved, `overview.md`.
6. **Append to `log.md`**, including the new watermark.
7. **Report** to the user in a few lines: the pages created and updated, any new decisions or
   solutions, and any open questions. Ask only about things the sources can't settle, such as
   whether a decision is permanent.

### Query

1. Read `index.md` first, then the relevant pages. Go back to the repo only to fill gaps or check
   a claim, and update the wiki if you find something it was missing.
2. Answer with links to wiki pages and source citations.
3. If the answer has lasting value (a comparison, an analysis, a timeline), offer to file it as a
   `wiki/questions/` page, or file it straight away if the user has said to. Log the query.

### Lint

When asked to health-check, look for and report or fix:
- contradictions between pages, or between a page and the current code
- stale claims that newer commits superseded
- decisions still `temporary` whose end trigger has happened, and decisions with `status: revisit`
- orphan pages (no inbound links) and mentioned things that lack a page
- missing `## Sources`, missing frontmatter fields, broken wikilinks
- `index.md` entries that don't match the files on disk
- employer- or environment-specific details (host names, domains, IPs, network names, people):
  replace them with generic placeholders (see the rules under Sources)

Fix the mechanical issues. List the judgment calls for the user. Log the pass.

## index.md format

Group pages under headings in this order: Overview, Decisions, Solutions, Features, Components,
Concepts, Questions, Sources. One line per page:

```
- [[page-name]] — one-line summary · status/attempts where relevant · updated 2026-11-26
```

For decisions, show the status (e.g. `temporary`), and for solutions the number of attempts, so
the index alone shows what matters.

## log.md format

Append only. Never rewrite past entries. Each entry starts with a parseable header:

```
## [2026-11-26] ingest | commits 16b301f..cd0a0e7 + specs
watermark: cd0a0e7
- created: [[...]], [[...]]
- updated: [[...]]
- notes: …

## [2026-11-27] query | Why does the tray start minimized?
## [2026-11-30] lint | 3 orphans fixed, 2 decisions to revisit
```

`grep "^## \[" log.md | tail -5` shows the recent activity.

## Git

This directory is inside the project repo. Follow the parent `CLAUDE.md`: **don't commit wiki
changes until the user has reviewed them** and given the go-ahead.

## Evolving this schema

This file is meant to change. When a convention isn't working, or the user corrects how the wiki
should be kept, propose a change to this file, apply it once agreed, and note it in `log.md` as
`## [date] schema | what changed`.
