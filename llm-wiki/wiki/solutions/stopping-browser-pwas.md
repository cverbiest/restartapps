---
type: solution
title: Stopping browser-hosted PWAs without killing the browser
created: 2026-11-26
updated: 2026-11-26
attempts: 3
resolved: yes
sources: [edad97e, README.md]
tags: [actions, pwa, windows]
---

# Stopping browser-hosted PWAs

## Problem
Apps such as Outlook and Teams run as PWAs installed through Brave, Chrome or Edge. Restarting them
after docking ([[actions]]) must not take down the whole browser.

## Attempts
The README explains why the obvious approaches fail. The individual tries aren't in the git history,
because `edad97e` landed it all at once.
1. **Kill by executable name**: a PWA has no process of its own. Chromium runs one browser process
   per user-data-dir, and every profile and app window lives inside it, so this kills the entire
   browser.
2. **Kill the launcher named in the shortcut** (`chrome_proxy.exe`): it exits immediately after
   handing off, so it finds nothing.
3. **Match the AUMID to the `--app-id`** from the command line: Chromium builds the window's
   AppUserModelID from a **truncated** app-id (first 5 and last 10 characters), so they don't match.

## What worked
`StopMethod: "Window"` with a `WindowAumid` wildcard around the truncated fragment, e.g.
`*_crx_faolngohbobgegn*`. The launcher sends `WM_CLOSE` to exactly those windows, waits up to three
seconds, and logs any window that refuses. Nothing is force-killed. `*_crx_*` is what separates an
installed app window from an ordinary browser window. See [[pwa-aumid]].

## Gotchas
- "Is it running?" for such an app also means "does a window matching the AUMID exist", not "does a
  process exist" ([[activities]] planning depends on this).
- `StopMethod: None` means the app can't be stopped. Restart then behaves as Start.

## Related
[[app-controller]], [[actions]], [[pwa-aumid]]

## Sources
- `edad97e`
- `README.md` ("Stopping browser-hosted PWAs")
