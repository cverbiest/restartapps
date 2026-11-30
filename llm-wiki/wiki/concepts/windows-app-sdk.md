---
type: concept
title: Windows App SDK / WinUI 3
created: 2026-11-26
updated: 2026-11-26
sources: [89bea3b, 0c5cfb1, 30dc912, docs/development/README.md]
tags: [winui, external]
---

# Windows App SDK / WinUI 3

The UI stack of the [[winui-app]] (version 2.5.1). It is used **unpackaged** (`WindowsPackageType`
None, no MSIX) with the runtime **self-contained** in the folder. The plain .NET SDK builds it, with no
Visual Studio workload needed.

Pitfalls met in this project:
- An unpackaged publish omits the app's `.pri` ([[published-winui-app-crashes-at-startup]]).
- The metapackage pulls in AI/ML components ([[slimming-the-winui-publish]]).
- `WM_SETTINGCHANGE` isn't surfaced, so a window subclass is needed
  ([[launched-apps-miss-new-path-entries]]).
- NavigationView bounces invocations of non-selecting items ([[navigationview-invoke-bounce]]).

## Sources
- `89bea3b`, `0c5cfb1`, `30dc912`
- `docs/development/README.md`
