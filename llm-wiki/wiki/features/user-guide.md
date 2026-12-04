---
type: feature
title: The user guide
created: 2026-12-03
updated: 2026-12-03
status: done
sources: [025e886, docs/user/README.md, docs/user/MAINTAINING.md]
tags: [docs, user-guide]
---

# The user guide

## What it is
`docs/user/` is the guide for people who use the launcher: plain Markdown that GitHub renders, one
page per tab or feature (getting started, start page and tray, working with the lists, activities,
actions, VS Code workspaces, RDP sessions, SSH hosts, networks, settings, the configuration file,
and the WinForms app). It describes what the user sees, by the labels on the screen; how things work
inside belongs in `docs/development` and this wiki.

## The demo setup
Every example and screenshot uses one fictional setup: Alex, a developer at Contoso, with a VPN, a
lab network reached through a script, a build server over RDP and SSH, and a few VS Code workspaces.
It lives in `docs/user/demo/` (`devworkspacelauncher.json`, `ssh_config`, `vscode-workspaces.json`),
so readers can copy from it. `UserGuideSampleTests` checks that it loads and that every name in it
resolves. This follows [[no-employer-specific-names]].

## Screenshots
14 PNGs in `docs/user/images/`, made by a script in a clean Windows, never on the developer's own
desktop ([[screenshot-tooling]]). One recording (`search-and-filter.gif`, for [[grid-search-and-filters]])
is listed in `tools/docs/screenshots.psd1` but not made yet: it needs `ffmpeg` on the host.

Not shown by a picture: the tray menu (a native menu the capture can't open), real RDP/SSH/VPN
connections, and running applications other than Windows' own.

## Status
Done as a first version (started 2026-11-30, committed `025e886`). Open: the tray menu picture and
the recording. Kept current by the rule in [[user-guide-kept-with-the-code]].

## History
- 2026-11-30: started, with Windows Sandbox for the screenshots.
- 2026-12-03: screenshots taken in a Hyper-V VM instead ([[taking-screenshots-in-a-clean-windows]]);
  the four bugs they showed fixed in `c0e9ba8`; committed in `025e886`.

## Related
[[screenshot-tooling]], [[user-guide-kept-with-the-code]], [[commits-c0e9ba8-to-025e886]]

## Sources
- `025e886`
- `docs/user/README.md`, `docs/user/MAINTAINING.md`, `docs/superpowers/plans/todo.md`
