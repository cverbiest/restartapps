---
type: feature
title: Start at logon
created: 2026-11-26
updated: 2026-12-03
status: done
sources: [7517a05, c0e9ba8]
tags: [tray, settings]
---

# Start at logon

## What the user can do
In Settings, "Start at logon" offers: don't start, **in the tray only** (default), or with the window
open. The tray's "Start with Windows" turns it on as tray only.

## How it works
It is stored as the app's value under the current user's `Run` registry key. Settings warns when
Windows would start **another copy** of the launcher (the folder build or the single `.exe`, see
[[slimming-the-winui-publish]]), and offers to start this copy instead.

The Settings page changes the Run key **only when the chosen option differs** from what is
registered. Before `c0e9ba8` (2026-12-03), `RadioButtons` raised `SelectionChanged` on load, so every
visit to Settings re-registered the key ("No longer starts with Windows" in the log) and could remove
another copy's registration. See [[windows-app-sdk]].

## Related
[[tray]], [[tray-is-the-daily-ui]]

## Sources
- `7517a05`, `c0e9ba8`
- `src/DevWorkspaceLauncher.WinUI/Pages/SettingsPage.xaml.cs`
