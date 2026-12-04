---
type: concept
title: Windows App SDK / WinUI 3
created: 2026-11-26
updated: 2026-12-03
sources: [89bea3b, 0c5cfb1, 30dc912, c0e9ba8, docs/development/README.md]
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

Three more, found while taking the [[user-guide]] screenshots and fixed in `c0e9ba8` (2026-12-03):
- A `ContentDialog` is at most **548** wide by default. Raise it per dialog with
  `dialog.Resources["ContentDialogMaxWidth"]` ([[activities]] editor).
- An **editable `ComboBox` clears `Text`** set before it loads when no item is selected. Select the
  matching item, or set the text on `Loaded` ([[rdp-sessions]] credential).
- **`RadioButtons` raises `SelectionChanged` on load**, after code has set `SelectedIndex`. A handler
  with side effects must check whether anything really changed ([[start-at-logon]]).

UI Automation quirks met while driving the app from a script are on
[[taking-screenshots-in-a-clean-windows]].

## Sources
- `89bea3b`, `0c5cfb1`, `30dc912`, `c0e9ba8`
- `docs/development/README.md`
