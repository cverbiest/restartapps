---
type: concept
title: Launch item
created: 2026-11-26
updated: 2026-11-26
sources: [8d7d829, f04c088, docs/superpowers/specs/2026-10-29-ssh-hosts-design.md]
tags: [model]
---

# Launch item

Anything the user can start with one click. Every kind gets the same treatment: a tab with the common
grid ([[consistent-ux-across-tabs]]), a pin ([[start-page-and-favorites]], [[tray]]), a place in
[[activities]], and an entry in the **All items** tab.

| Kind | Run means | Page |
|---|---|---|
| Action (application, script, built-in) | start / stop / restart / run | [[actions]] |
| Activity | run its items | [[activities]] |
| VS Code workspace | open or focus / close | [[vscode-workspaces]] |
| RDP session | connect | [[rdp-sessions]] |
| SSH host | connect | [[ssh-hosts]] |
| URL (planned) | open in a browser profile | [[browser-integration]] |

The SSH spec states the principle: "An SSH connection is one more thing the user launches, like an
app, a VS Code workspace or an RDP session."

## Sources
- `8d7d829`, `f04c088`
- `docs/superpowers/specs/2026-10-29-ssh-hosts-design.md`
