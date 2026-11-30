---
type: concept
title: Monitor setup
created: 2026-11-26
updated: 2026-11-26
sources: [cd0a0e7, docs/memory/laptop-moves-between-monitor-setups.md, docs/superpowers/plans/todo.md]
tags: [monitors]
---

# Monitor setup

The set of monitors connected right now. The user's laptop moves between docks: laptop only, laptop +
one or two 27", two 27" with the laptop closed. The setup changes between runs **and while the
launcher sits in the tray** ([[configuration-belongs-to-one-pc]]).

In code, a setup is identified by **the bounds of the connected monitors and which one is primary**
(`cd0a0e7`).

Where it matters:
- [[window-positions-per-monitor-setup]]
- "Move all windows to the main display" ([[actions]])
- The main window moves itself to the primary monitor when it is no longer on a connected one
  ([[winui-app]]).
- RDP size presets and `/mon` ([[rdp-sessions]]). Choosing a preset *by setup* is still open.

## Sources
- `cd0a0e7`
- `docs/memory/laptop-moves-between-monitor-setups.md`
- `docs/superpowers/plans/todo.md`
