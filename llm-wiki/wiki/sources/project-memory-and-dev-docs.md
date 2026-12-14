---
type: source
title: Project memory, developer docs and README
created: 2026-11-26
updated: 2026-12-14
sources: [docs/memory/MEMORY.md, docs/development/README.md, docs/development/architecture.md, README.md, CLAUDE.md]
tags: [memory, docs]
---

# Project memory, developer docs and README

## docs/memory/ (9 memories)
Since 2026-12-14 memory is the inbox and this wiki has priority ([[wiki-before-memory]]).

| Memory | Wiki page |
|---|---|
| `rdp-launcher-plan.md` | [[rdp-credentials-by-reference]], [[mstsc-state-is-not-trusted]], [[no-import-from-rdp-plus]] |
| `app-rename-expected.md` | [[rename-to-developer-workspace-launcher]] |
| `tray-is-daily-ui.md` | [[tray-is-the-daily-ui]] |
| `no-commit-before-feedback.md`, `publish-before-feedback.md` | [[no-commit-before-feedback]] |
| `todo-list.md` | [[todo-list]] |
| `consistent-ux-across-tabs.md` | [[consistent-ux-across-tabs]] |
| `laptop-moves-between-monitor-setups.md` | [[configuration-belongs-to-one-pc]], [[monitor-setup]] |
| `docs-at-release.md` (`9f01db1`) | [[user-guide-updated-per-release]] |

`app-rename-expected.md`'s description still says the app "is being renamed". The rename is done.

## docs/development/
`README.md` (projects, build, publish (with `tools/Publish-App.ps1`, uncommitted as of 2026-12-14), config lookup, naming rules) and `architecture.md` (Core
types, how WinUI wires Core, conventions, activities, RDP). They feed [[core-library]], [[winui-app]],
[[configuration-store]], [[navigationview-invoke-bounce]] and
[[published-winui-app-crashes-at-startup]].

**They are behind the code.** These contradictions are flagged on the pages:
- "both stay current" vs WinForms left behind ([[winforms-left-behind-for-now]]);
- `ProfileOperations`/`SessionOperations`, and "RDP in activities: nothing exists yet"
  ([[activities-are-the-only-group]]);
- `%TEMP%\<guid>.rdp` ([[rdp-window-title-shows-a-guid]]);
- "publish folder about 150 MB" ([[slimming-the-winui-publish]]).

The docs' own rule is "a change that alters … a behaviour described here updates this folder in the
same commit", so these are worth fixing in the repo.

> [!note] Resolved 2026-12-03
> `025e886` brought `docs/development/README.md` and `architecture.md` up to date; all four
> contradictions above are gone, and the callouts on those pages are marked resolved.
> `app-rename-expected.md`'s description still says "is being renamed".

## README.md (user guide, 482 lines)
Only partly read: its outline, plus the "Stopping browser-hosted PWAs" section
([[stopping-browser-pwas]], [[pwa-aumid]]). A later ingest could read the configuration reference.

Since `025e886` the README is a short overview; the user content is in the [[user-guide]]
(`docs/user/`), and the WinForms part in `docs/user/winforms-app.md`.

## Sources
- `docs/memory/*.md`, `docs/development/README.md`, `docs/development/architecture.md`, `README.md`,
  `CLAUDE.md`
