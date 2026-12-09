---
type: source
title: Commits c373334 and 4c5fb27, copy menus, tab rail, log types and host check methods
created: 2026-12-08
updated: 2026-12-08
sources: [c373334, 4c5fb27]
tags: [ux, ssh, network, log, winui]
---

# Commits c373334 and 4c5fb27

Two feature commits after the last ingest (`8eb641e..4c5fb27`). The first works through the user's "UX
remarks (2026-12-04)" on the todo list; the second came from a host check that stayed red while SSH
reached the host.

## `c373334` (2026-12-05): copy menus, ssh-copy-id, select-on-tab, a configurable tab rail
- **Copy on every grid:** an icon-only Copy drop-down (`CopyMenu`): one column of the selected rows,
  or whole rows tab-separated; also on right-click and Ctrl+C, scoped to the grid. The Activity log
  got a copy button. See [[consistent-ux-across-tabs]].
- **Icon-only CRUD buttons** (Add/New/Add host check, Edit/Details, Delete), with tooltip and
  `AutomationProperties.Name`, which the screenshot script clicks by ([[screenshot-tooling]]). This
  reverses the 2026-11-17 convention "never icon-only" for these buttons only.
- **Select on tab:** tabbing into any text field selects its text, in every window and dialog
  (`SelectOnTab`, one `FocusManager.GotFocus` handler). A click still places the caret.
- **Copy key on SSH hosts:** what `ssh-copy-id` does, which Windows' OpenSSH lacks (`SshCopyId`,
  tested). See [[ssh-hosts]].
- **Tab rail:** a new default order and tabs that can be moved and hidden. See [[tab-rail]].
- The [[user-guide]] pages were updated in the same commit, under the rule of the time
  ([[user-guide-kept-with-the-code]]).

## `4c5fb27` (2026-12-08): log types, filter, clear, export; host checks by ping, TCP or HTTP
- **Activity log:** every entry has a type, with a type filter, "Problems", Clear, Export and Copy of
  the entries shown. See [[activity-log]].
- **Host checks:** an explicit "Check by" choice (ping, TCP port, HTTP(S) URL), stored in the same
  field as before. See [[host-checks]] and [[ping-blocked-but-the-host-is-reachable]].
- **Network logging gaps closed:** host check edits are logged and re-checked at once, and the network
  state at start-up is logged as one line. See [[network-status]].
- The user guide was **not** touched: by then the (uncommitted) rule to update it per release was in
  place. See [[user-guide-kept-with-the-code]].

## Pages created or updated
- created: [[activity-log]], [[tab-rail]], [[ping-blocked-but-the-host-is-reachable]]
- updated: [[host-checks]], [[network-status]], [[ssh-hosts]], [[consistent-ux-across-tabs]],
  [[user-guide-kept-with-the-code]], [[winui-app]], [[overview]]

## Sources
- `c373334`, `4c5fb27`
- `docs/superpowers/plans/todo.md` ("UX remarks (2026-12-04)", "Start page", "Launcher window")
- `docs/memory/consistent-ux-across-tabs.md`, `docs/memory/docs-at-release.md` (uncommitted as of 2026-12-08)
- The Claude Code session of 2026-12-05 to 2026-12-08 that made `4c5fb27` (summarized)
