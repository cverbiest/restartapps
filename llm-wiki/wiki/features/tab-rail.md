---
type: feature
title: Tab rail order and hidden tabs
created: 2026-12-08
updated: 2026-12-08
status: done
sources: [c373334, 8d7d829]
tags: [winui, navigation, settings]
---

# Tab rail

## What the user can do
- The main window's rail lists the tabs in this default order (`c373334`): Start, Activities, VS Code
  (with a VS Code-like icon), RDP, SSH, Actions, Networks, All items, Log. Settings stays at the
  bottom.
- **Move or hide a tab** by right-clicking it, or in **Settings > Tabs**. A hidden tab is logged
  ("Hid the … tab; show it again in Settings").
- The Start tab cannot be hidden: the window opens on it.

## How it works
- `NavigationLayout` (Core, `NavigationLayoutTests.cs`) arranges the page ids: the saved order first,
  then any page it doesn't know (one added in a later version) at its default place, after the page
  that comes before it by default.
- Saved in the configuration as `NavigationOrder` and `HiddenPages`. `NavPages` (WinUI) maps the ids to
  labels and icons.
- The rail lists only tabs, never launchable items (`8d7d829`).

## History
- 2026-12-04: asked for in the todo list's "UX remarks" ("Activity bar"). 2026-12-05: shipped in `c373334`.

## Related
[[winui-app]], [[consistent-ux-across-tabs]], [[configuration-store]]

## Sources
- `c373334`, `8d7d829`
- `src/DevWorkspaceLauncher.Core/NavigationLayout.cs`, `src/DevWorkspaceLauncher.WinUI/NavPages.cs`
- `docs/superpowers/plans/todo.md` ("UX remarks (2026-12-04)")
