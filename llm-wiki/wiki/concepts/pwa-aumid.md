---
type: concept
title: PWA windows and their AppUserModelID
created: 2026-11-26
updated: 2026-11-26
sources: [edad97e, README.md]
tags: [pwa, windows]
---

# PWA windows and their AUMID

A PWA installed through a Chromium browser (Brave, Chrome, Edge) has no process of its own. Its
windows live in the browser process. What identifies them is the window's **AppUserModelID**, which
Chromium builds from a **truncated app-id** (the first 5 and last 10 characters) and marks with
`_crx_`. A wildcard like `*_crx_faolngohbobgegn*` matches it.

Used by `StopMethod: Window` ([[stopping-browser-pwas]]) and by "is it running" in
[[app-controller]]. Possibly relevant to [[browser-integration]].

## Sources
- `edad97e`
- `README.md` ("Stopping browser-hosted PWAs")
