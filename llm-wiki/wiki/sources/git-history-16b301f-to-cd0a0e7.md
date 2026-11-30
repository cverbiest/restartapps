---
type: source
title: Git history 16b301f..cd0a0e7 (2026-01-12 – 2026-11-26)
created: 2026-11-26
updated: 2026-11-26
sources: [16b301f, cd0a0e7]
tags: [git, timeline]
---

# Git history, 16b301f..cd0a0e7

53 commits on `develop`, from the PowerShell v1 to window positions per monitor setup. Grouped by
phase:

## 1. RestartApps (Jan–Aug 2026)
- `16b301f` 2026-01-12 v1: [[restartapps-ps1-prototype]].
- `83c8615`, `808e4c1` 2026-08-11: .NET WinForms version, README, MIT licence.
- `edad97e` 2026-08-25: profiles, `Disabled`, `StopMethod` ([[stopping-browser-pwas]]).

## 2. VS Code workspaces (Aug–Oct)
- `eb15447`, `b9d7856` 2026-08-27: design and plan. `ff85244` 2026-10-10: shipped
  ([[vscode-workspaces]]).

## 3. The big restructuring, 2026-10-25 (15 commits in one day)
`081fe6f` environment refresh ([[launched-apps-miss-new-path-entries]]) · `224950d`, `08b0a1f` design
and plan · `167d7ae` rename and split ([[rename-to-developer-workspace-launcher]],
[[core-holds-the-behaviour]]) · `8c88885` shared config ([[shared-configuration-in-appdata]]) ·
`e1bd046`, `aab0a3c` move to Core · `1971e75`, `1f55c4d` activities · `89bea3b`, `96d7ee3`, `041f2e7`
WinUI app ([[two-front-ends-trial]]) · `0d92c2f`, `84673bf` docs · `8e5adfa` review fixes.

## 4. RDP and the tray (Oct 26–30, branch `feature/rdp-launcher`)
`0c5cfb1` [[published-winui-app-crashes-at-startup]] · `e59e4c8`, `2082db0` [[rdp-sessions]] ·
`556ec72` / `622451b` / `5e3561e` the same RDP+ import three times
([[keeping-the-rdp-plus-export-script-out-of-git]]) · `70c6bb2` memory in the repo · `8d7d829` tray,
favorites, activities as the only group ([[activities-are-the-only-group]]) · `0c2b155`
[[vscode-exits-when-launched-from-vscode]] · `8d96716` favorite order · `f04c088` [[ssh-hosts]] ·
`82dc45f`, `fb0a829` [[secret-scan-before-claude-commits]] · merges `d20703e`, `d95454e`.

## 5. Polish and new kinds of items (Nov)
`95b8b51` actions and the RDP connect window ([[apps-renamed-to-actions]],
[[detecting-a-failed-rdp-connection]]) · `43efc06` [[sign-generated-rdp-files]] · `1ebde29`
[[network-status]] · `dc3bd9c` consistent grids · `bc2469a` [[grid-flicker-on-every-save]] ·
`f812e3b` Refresh/F5 · `30dc912` [[slimming-the-winui-publish]] · `ba273da` keyboardhook · `7517a05`
[[start-at-logon]] · `670807e` / `40e60d9` add and revert a per-PC memory
([[project-memory-lives-in-the-repo]]) · `0ca8ac5` [[rdp-window-title-shows-a-guid]] · `cd0a0e7`
[[window-positions-per-monitor-setup]].

## Patterns seen
- **Trial-and-error markers:** the triple import commit; add-then-revert (`670807e`/`40e60d9`);
  quick follow-ups to a fresh feature (`0c5cfb1` the day after the WinUI app; `fb0a829` hours after the
  secret-scan hook; `bc2469a` two days after `dc3bd9c`).
- **Commit messages explain *why*** (symptom → cause → fix), which made the solution pages possible.
- Commits co-authored with Claude start at `eb15447` (2026-08-27), together with the
  spec → plan → build workflow (`docs/superpowers/`). The pace jumped from 2026-10-25: 15 commits that
  day, and 46 from then to 2026-11-26.

## Sources
- `git log 16b301f..cd0a0e7` (all 53 commits, messages and stats)
