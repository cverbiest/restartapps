---
type: source
title: Specs, plans and the todo list
created: 2026-11-26
updated: 2026-11-26
sources: [docs/superpowers/specs/2026-08-26-vscode-workspace-launcher-design.md, docs/superpowers/specs/2026-10-25-winui-side-by-side-design.md, docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md, docs/superpowers/specs/2026-10-29-ssh-hosts-design.md, docs/superpowers/plans/2026-08-27-vscode-workspace-launcher.md, docs/superpowers/plans/2026-10-25-winui-side-by-side.md, docs/superpowers/plans/todo.md]
tags: [specs, plans]
---

# Specs, plans and the todo list

| Document | Feeds |
|---|---|
| `specs/2026-08-26-vscode-workspace-launcher-design.md` | [[vscode-workspaces]], [[detecting-open-vscode-workspaces]], [[vscode-open-state-from-the-storage-lock]] |
| `specs/2026-10-25-winui-side-by-side-design.md` | [[rename-to-developer-workspace-launcher]], [[core-holds-the-behaviour]], [[two-front-ends-trial]], [[shared-configuration-in-appdata]], [[activities]] |
| `specs/2026-10-26-rdp-launcher-first-slice-design.md` | [[rdp-sessions]], [[rdp-launcher]], [[rdp-credentials-by-reference]], [[mstsc-state-is-not-trusted]], [[import-rdp-plus-favorites-from-a-listing]], [[rdp-winui-only-for-now]] |
| `specs/2026-10-29-ssh-hosts-design.md` | [[ssh-hosts]], [[ssh-config-is-the-one-list]], [[wezterm-is-the-default-ssh-client]], [[opening-a-tab-in-the-running-wezterm]] |
| `plans/2026-08-27-vscode-workspace-launcher.md` (1,923 lines) | task-by-task plan, skimmed only |
| `plans/2026-10-25-winui-side-by-side.md` | review focus: config survival, two apps open, renamed items in activities |
| `plans/todo.md` | [[todo-list]] and nearly every feature page |

## Key takeaways
- Specs separate **"Decided by the user"** from **"Calls made by the builder"**, which makes decisions
  easy to attribute. Builder's calls worth knowing: `authentication level` not forced to 0; the
  temporary credential removed on mstsc exit; new SSH entries placed before `Host *`.
- Specs record non-goals that later happened anyway (closing VS Code windows, RDP in activities,
  `/title`, tray). Non-goals here mean "not in this slice", not "never".
- The full RDP feature plan lives outside the repo, in a Claude Docs document. Its phase order is
  suspect ([[tray-is-the-daily-ui]]). Not ingested.

## Sources
- the seven documents listed above
