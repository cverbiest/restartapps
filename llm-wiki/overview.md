---
type: overview
title: Developer Workspace Launcher, overview
created: 2026-11-26
updated: 2026-11-30
sources: [61e4e91, cd0a0e7, docs/superpowers/plans/todo.md]
tags: [overview]
---

# Developer Workspace Launcher, overview

A personal Windows launcher for a developer's working day. It started in January 2026 as
`RestartApps.ps1`, which restarted apps after docking. It now launches and groups **actions**
(apps, scripts, built-ins), **VS Code workspaces**, **RDP sessions** and **SSH hosts**, mostly from a
**tray menu** and a **start page** of favorites. See [[launch-item]].

## Where it stands (2026-11-30)
- **Daily app:** the [[winui-app]], living in the [[tray]] ([[tray-is-the-daily-ui]]). The
  [[winforms-app]] is behind, and the [[two-front-ends-trial]] hasn't formally ended.
- **Architecture:** all behaviour in [[core-library]], tested with xUnit
  ([[core-holds-the-behaviour]]). One configuration file per PC in `%APPDATA%`
  ([[shared-configuration-in-appdata]], [[configuration-belongs-to-one-pc]]).
- **Grouping:** [[activities]] are the only group ([[activities-are-the-only-group]]).
- **RDP:** replaces [[remote-desktop-plus]] through [[mstsc]] with explicit, signed `.rdp` files and
  credentials by reference ([[rdp-sessions]]).
- **Networks:** a Networks tab, [[host-checks]], items that need a network and ask before launching
  without it ([[network-requirements]]), and connection changes in the activity log
  ([[network-status]]).
- **Latest:** [[output-capture]] and run-as-administrator for [[actions]]; search on every column and
  header filters on every grid ([[grid-search-and-filters]]); this wiki is committed (`61e4e91`).
  [[window-positions-per-monitor-setup]] is still not tried on the laptop.
- **Next on the todo list:** [[browser-integration]] (Brave profiles), an RDP size preset chosen by
  monitor setup, activities inside activities, certificate setup from the app.

## Themes
1. **Keep the user's data safe:** migrations always keep a copy; no saving after a failed load;
   `~/.ssh/config` rewritten line by line; no passwords anywhere.
2. **Don't trust hidden state:** explicit `.rdp` files, own `TERMSRV` entries, and the environment
   refreshed and cleaned for child processes.
3. **Windows internals as signals:** a file lock for VS Code open state, window AUMIDs for PWAs, mstsc
   window visibility for connect state. Clever but fragile, and documented as risks.
4. **Consistency:** every grid and every launch item works the same way.

## Hardest-won solutions
[[opening-a-tab-in-the-running-wezterm]] (4 attempts) · [[detecting-open-vscode-workspaces]] (4) ·
[[stopping-browser-pwas]] (3) · [[keeping-the-rdp-plus-export-script-out-of-git]] (3) ·
[[navigationview-invoke-bounce]] (3) · [[network-changes-windows-does-not-report]] (4) ·
[[column-filters-in-the-header-row]] (3)

## Open questions
1. **Has WinUI won?** Should the WinForms app be retired, or updated
   ([[two-front-ends-trial]], [[winforms-left-behind-for-now]])?
2. **Should window positions restore automatically** when the monitor setup changes, or stay manual
   ([[window-positions-restored-by-hand]])?
3. **The RDP+ export script is in the pushed history** (`556ec72`). Does that matter?
   ([[keeping-the-rdp-plus-export-script-out-of-git]])
4. **The developer docs and one memory are out of date** (see
   [[project-memory-and-dev-docs]]). Should they be fixed in the repo?
5. **Real employer-specific names are still in the pushed history** (before `c237dae`). Rewrite it
   (force-push), or leave it? ([[no-employer-specific-names]])

## Sources
- [[git-history-16b301f-to-cd0a0e7]], [[specs-and-plans]], [[project-memory-and-dev-docs]],
  [[uncommitted-work-2026-11-26]], [[commit-c237dae-fictional-names]], [[commits-d6fecd6-to-61e4e91]]
