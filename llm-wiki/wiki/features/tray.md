---
type: feature
title: System tray
created: 2026-11-26
updated: 2026-11-26
status: done
sources: [8d7d829, 7517a05, cd0a0e7, docs/superpowers/plans/todo.md, docs/memory/publish-before-feedback.md]
tags: [tray]
---

# System tray

The user's main daily UI ([[tray-is-the-daily-ui]]).

## What the user can do
- An **orange rocket** icon ("there are too many blue icons already").
- A single-level menu: Open launcher, the favorites (in the start page's order), window positions
  (record / restore, `cd0a0e7`), Start with Windows, Exit.
- Closing the window hides it to the tray. Exit really quits.
- The app runs as **one instance**: starting it again shows the running one.
- Problems while the window is hidden show as a balloon.

## How it works
`TrayIcon.cs` in the [[winui-app]]. The menu must take the foreground, or it doesn't close when you
click elsewhere (a code comment in `TrayIcon.cs`). The SSH hosts file is re-read when the menu opens.

## History
- 2026-10-26: the first tray build went to Debug only, and the user couldn't find it in the published
  app. This is where [[no-commit-before-feedback]]'s "publish before asking" came from.
- 2026-10-27: shipped (`8d7d829`).
- 2026-11-21: Start with Windows turns on [[start-at-logon]] as tray only (`7517a05`).

## Sources
- `8d7d829`, `7517a05`, `cd0a0e7`
- `docs/superpowers/plans/todo.md` ("system tray")
- `docs/memory/publish-before-feedback.md`
