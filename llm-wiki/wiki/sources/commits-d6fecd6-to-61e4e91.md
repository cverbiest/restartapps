---
type: source
title: Commits d6fecd6 to 61e4e91 (networks, network logging, grid filters, wiki)
created: 2026-11-30
updated: 2026-11-30
sources: [d6fecd6, 6948ed5, 10a3136, 61e4e91]
tags: [network, actions, grids, wiki]
---

# Commits d6fecd6 to 61e4e91

Four commits made on 2026-11-29/30, after `c237dae`. The first one lands the work that
[[uncommitted-work-2026-11-26]] recorded as in progress, plus more that grew on top of it.

## By theme

### Networks (`d6fecd6`)
- **Networks tab**: a grid of every interface, Windows VPN connection and host check, with pin,
  connect, details, add host check and delete. The start page now shows only connected and pinned
  networks, with a link to the tab ([[network-status]]).
- **Host checks** committed ([[host-checks]]): ping or `host:port`, Connect runs a linked action.
- **Network requirements**: RDP sessions, SSH hosts and VS Code workspaces can need a network;
  launching one while it is missing asks first ([[network-requirements]]).

### Actions (`d6fecd6`)
- Dropped `.ps1` scripts become actions run with pwsh; script hosts are never "running" ([[actions]]).
- **Run as administrator** and **output capture** (log or live output window) on applications
  ([[output-capture]], [[app-controller]]).

### Network logging (`6948ed5`)
- `NetworkChanges` (Core, tested) compares two readings; `NetworkLogger` (WinUI) watches for the
  whole life of the app, also in the tray, and logs connects, disconnects, internet loss and address
  changes ([[network-status]], [[network-changes-windows-does-not-report]]).

### Grids (`10a3136`)
- The search box matches every column shown; columns with a few repeated values get a funnel filter
  on their header, on every grid ([[grid-search-and-filters]], [[consistent-ux-across-tabs]]).
- How the filter ended up in the header: [[column-filters-in-the-header-row]].

### Wiki (`61e4e91`)
- This wiki is committed, with a "Project wiki" section in the repo's `CLAUDE.md`; the per-machine
  Obsidian folder `llm-wiki/.obsidian/` is git-ignored.

## Pages created or updated
- created: [[network-requirements]], [[output-capture]], [[grid-search-and-filters]],
  [[column-filters-in-the-header-row]]
- updated: [[network-status]], [[host-checks]], [[actions]], [[consistent-ux-across-tabs]],
  [[network-changes-windows-does-not-report]], [[rdp-sessions]], [[ssh-hosts]], [[vscode-workspaces]],
  [[uncommitted-work-2026-11-26]], [[overview]]

## Sources
- `d6fecd6`, `6948ed5`, `10a3136`, `61e4e91`
- `docs/superpowers/plans/todo.md` (as of `d6fecd6`)
