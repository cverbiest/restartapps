---
type: overview
title: Developer Workspace Launcher, overview
created: 2026-11-26
updated: 2026-12-24
sources: [cdf4c9d, 9f01db1, 4c5fb27, c373334, 025e886, c0e9ba8, 61e4e91, cd0a0e7, docs/superpowers/plans/todo.md]
tags: [overview]
---

# Developer Workspace Launcher, overview

A personal Windows launcher for a developer's working day. It started in January 2026 as
`RestartApps.ps1`, which restarted apps after docking. It now launches and groups **actions**
(apps, scripts, built-ins), **VS Code workspaces**, **RDP sessions** and **SSH hosts**, mostly from a
**tray menu** and a **start page** of favorites. See [[launch-item]].

## Where it stands (2026-12-24)
- **Daily app:** the [[winui-app]], living in the [[tray]] ([[tray-is-the-daily-ui]]). The
  [[winforms-app]] has fewer screens on the same Core logic, and the [[two-front-ends-trial]] hasn't
  formally ended.
- **Releases:** `v1.0.0` (2026-12-24, `f02cba0`) is the first tag.
- **Architecture:** all behaviour in [[core-library]], tested with xUnit
  ([[core-holds-the-behaviour]]). One configuration file per PC in `%APPDATA%`
  ([[shared-configuration-in-appdata]], [[configuration-belongs-to-one-pc]]).
- **Grouping:** [[activities]] are the only group ([[activities-are-the-only-group]]).
- **RDP:** replaces [[remote-desktop-plus]] through [[mstsc]] with explicit, signed `.rdp` files and
  credentials by reference ([[rdp-sessions]]).
- **SSH tunnels:** RDP sessions, SSH hosts and whole networks can go through an SSH host
  ([[ssh-tunnels]]).
- **Networks:** a Networks tab, [[host-checks]], items that need a network and ask before launching
  without it ([[network-requirements]]), and connection changes in the activity log
  ([[network-status]]).
- **Docs:** a [[user-guide]] in `docs/user` with fictional Contoso demo data and screenshots made by a
  script in a Hyper-V screenshot VM ([[screenshot-tooling]], [[taking-screenshots-in-a-clean-windows]]),
  updated once per release ([[user-guide-updated-per-release]]). The README is now an overview,
  and `docs/development` matches the code again.
- **Latest (2026-12-24):** the configuration's life cycle, RDP connects and network checks moved from
  the apps into Core, on branch `feature/core-owns-app-logic`
  ([[commit-cdf4c9d-core-owns-app-logic]]).
- **Before that (2026-12-24):** SSH tunnels, Duplicate on the RDP and SSH tabs, Edit on start page tiles
  ([[commits-007ea0f-to-f1b4eb5]]).
- **Earlier (2026-12-08):** the [[activity-log]] got types, a type filter, Problems, Clear and Export;
  [[host-checks]] can check by ping, TCP port or HTTP(S) URL, after ping failed on a routed network
  that SSH reached ([[ping-blocked-but-the-host-is-reachable]]) (`4c5fb27`). Before that (`c373334`):
  Copy on every grid, icon-only CRUD buttons, select on tab, Copy key (ssh-copy-id) on
  [[ssh-hosts]], and a [[tab-rail]] whose tabs can be moved and hidden. Earlier: the
  [[user-guide]] (`025e886`) and the four bugs its screenshots showed (`c0e9ba8`).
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
[[column-filters-in-the-header-row]] (3) · [[taking-screenshots-in-a-clean-windows]] (3)

## Open questions
1. **Has WinUI won?** Should the WinForms app be retired, or released next to it? Since
   `cdf4c9d` both are possible ([[two-front-ends-trial]]).
2. **Should window positions restore automatically** when the monitor setup changes, or stay manual
   ([[window-positions-restored-by-hand]])?
3. **The RDP+ export script is in the pushed history** (`556ec72`). Does that matter?
   ([[keeping-the-rdp-plus-export-script-out-of-git]])
4. **One memory is out of date:** `docs/memory/app-rename-expected.md` still says the app "is being
   renamed". The developer docs were fixed in `025e886` ([[project-memory-and-dev-docs]]).
5. **Real employer-specific names are still in the pushed history** (before `c237dae`). Rewrite it
   (force-push), or leave it? ([[no-employer-specific-names]])
6. ~~Is the user guide now updated per release?~~ Yes, committed in `9f01db1`
   ([[user-guide-updated-per-release]]).

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- [[git-history-16b301f-to-cd0a0e7]], [[specs-and-plans]], [[project-memory-and-dev-docs]],
  [[uncommitted-work-2026-11-26]], [[commit-c237dae-fictional-names]], [[commits-d6fecd6-to-61e4e91]],
  [[commits-c0e9ba8-to-025e886]], [[commits-c373334-to-4c5fb27]],
  [[commit-9f01db1-and-uncommitted-2026-12-14]], [[commits-007ea0f-to-f1b4eb5]]
