---
type: source
title: Commit 9f01db1 and the uncommitted work of 2026-12-14
created: 2026-12-14
updated: 2026-12-14
sources: [9f01db1, d9a634a, 3a4deeb, d28f8dc, CLAUDE.md, docs/memory/docs-at-release.md, docs/memory/publish-before-feedback.md, tools/Publish-App.ps1, docs/development/README.md, docs/superpowers/plans/todo.md, src/DevWorkspaceLauncher.Core/RdpOptions.cs, src/DevWorkspaceLauncher.Core/RdpFile.cs, src/DevWorkspaceLauncher.Core/RdpLauncher.cs, src/DevWorkspaceLauncher.Core/RdpConfiguration.cs, src/DevWorkspaceLauncher.WinUI/DevWorkspaceLauncher.WinUI.csproj]
tags: [process, rdp, build, memory]
---

# Commit 9f01db1 and the uncommitted work of 2026-12-14

One commit after the watermark `4c5fb27` (`1e208c9` is the previous wiki ingest itself), plus the
working tree as it stood on 2026-12-14.

> [!note] Committed later the same day
> Everything under "Uncommitted" below landed on 2026-12-14: the `CLAUDE.md` / memory change with
> the wiki ingest in `d9a634a`, the publish script and csproj in `3a4deeb`, the RDP variants, window zoom,
> example config and todo in `d28f8dc`. The user reported the window zoom works, but its result is not
> yet fully as intended.

## Committed: `9f01db1` (2026-12-09), the user guide per release
`CLAUDE.md`, `docs/user/MAINTAINING.md` and a new memory `docs/memory/docs-at-release.md` make the
[[user-guide]] a release-time job: text, demo data, shot list and screenshots in one pass. Feature
work leaves `docs/user/` alone unless asked. This settles open question 6 of the [[overview]] and
supersedes [[user-guide-kept-with-the-code]] with [[user-guide-updated-per-release]].

## Uncommitted as of 2026-12-14
**Process**
- `CLAUDE.md`: the wiki section now comes first and the wiki **takes priority over `docs/memory/`**;
  memory becomes the inbox for new facts until an ingest ([[wiki-before-memory]]). The user asked
  for this in the session of 2026-12-14.
- `tools/Publish-App.ps1`: one-step WinUI publish. It stops running copies whose exe is under the
  project's `bin` (or a copy target), publishes the folder build, optionally the single exe, copies
  that to targets from `-CopyTo` or a git-ignored per-machine `publish.local.json`, and restarts what
  it stopped. A missing target warns and exits 2. Documented in `docs/development/README.md`;
  `docs/memory/publish-before-feedback.md` now says to use it ([[no-commit-before-feedback]]).
  The per-machine copy target is the refinement recorded in [[project-memory-lives-in-the-repo]]:
  the script is generic, the target stays local.
- `DevWorkspaceLauncher.WinUI.csproj`: two build warnings silenced: an explicit
  `Microsoft.WindowsAppSDK.InteractiveExperiences` 2.1.9 (NU1603), and
  `WindowsAppSDKSingleFileVerifyConfiguration=false` because .NET stays framework-dependent on
  purpose ([[winui-app]], [[slimming-the-winui-publish]]).

**RDP: size preset variants and window zoom** ([[rdp-sessions]], [[rdp-launcher]], [[mstsc]])
- A size preset can have `Variants`, chosen by the target monitor's physical `MinWidth`/`MinHeight`;
  the first match is laid over the preset. The variant cannot move the session to another monitor.
- Built-in `fit68` is now 68% at zoom 100%, and 150% on monitors from 3000 px wide
  (`RdpPresets.HighResolutionWidth`). Before, it was always 150%.
- In a window, mstsc ignores `desktopscalefactor`. The launcher now asks for a remote desktop that
  is `zoom`% smaller and, once connected, picks the matching item in the Zoom submenu of the
  session window's system menu (found by its text, not by mstsc's undocumented ids), then moves the
  window back to its top-left. mstsc only offers Zoom when Windows scales that screen; otherwise
  the log says so. The todo marks it done but "to try".
- Tests added in `tests/DevWorkspaceLauncher.Core.Tests/RdpTests.cs`.

**Todo**: new item "folders: a folder as a launch item, opened with Obsidian (as a vault, e.g.
`llm-wiki/`)" ([[todo-list]]).

## Pages created or updated
Created: [[user-guide-updated-per-release]], [[wiki-before-memory]], this page.
Updated: [[user-guide-kept-with-the-code]] (superseded), [[project-memory-lives-in-the-repo]],
[[project-memory-and-dev-docs]], [[no-commit-before-feedback]], [[rdp-sessions]], [[rdp-launcher]],
[[mstsc]], [[winui-app]], [[todo-list]], [[overview]].

## Sources
- `9f01db1`
- `CLAUDE.md`, `docs/memory/docs-at-release.md`, `docs/memory/publish-before-feedback.md`
- `tools/Publish-App.ps1`, `docs/development/README.md`, `docs/superpowers/plans/todo.md`
- `src/DevWorkspaceLauncher.Core/RdpConfiguration.cs`, `RdpOptions.cs`, `RdpFile.cs`, `RdpLauncher.cs`
- `src/DevWorkspaceLauncher.WinUI/DevWorkspaceLauncher.WinUI.csproj`
