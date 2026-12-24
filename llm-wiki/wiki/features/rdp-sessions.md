---
type: feature
title: RDP sessions
created: 2026-11-26
updated: 2026-12-24
status: done
sources: [c0e9ba8, d6fecd6, 10a3136, e59e4c8, 2082db0, 5e3561e, 8d7d829, 95b8b51, 43efc06, ba273da, 0ca8ac5, docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md, docs/memory/rdp-launcher-plan.md]
tags: [rdp]
---

# RDP sessions

The feature meant to **replace [[remote-desktop-plus]]** (unmaintained since 2018) for daily use:
connect to a named server, at a known window size, logged in automatically, with one click or one
command line.

## What the user can do
- RDP sessions tab: list, Connect, Add, Edit, Delete, pin, add to activity. A **Credentials** button
  opens Credential Manager. The editor's Credential field is a dropdown of the `DevLauncher_*`
  credentials, showing each one's username.
- **Import RDP+** favorites ([[import-rdp-plus-favorites-from-a-listing]]).
- Size presets: built-in `fit68` (68% of the working area) and `full`, or your own `RdpSizes`.
  Display modes: full screen, max, fit, absolute; target monitor; zoom.
- *(`d28f8dc`)* A preset can have **`Variants`** by the target monitor's
  physical size (`MinWidth`/`MinHeight`). `fit68` zooms to 150% only from 3000 px wide, 100% below.
  In a window the zoom is mstsc's own window Zoom, picked after connecting, with a remote desktop
  made smaller by the same factor so the window keeps its size ([[rdp-launcher]], [[mstsc]]).
- Command line: `DevWorkspaceLauncher.WinUI.exe rdp <switches>` runs without a window and exits with
  RDP+-style codes (0, 1, 2, 30, 87). Switches: `/session`, `/v`, `/cred` (or `/i`), `/u`, `/domain`,
  `/size`, `/f`, `/max`, `/fit`, `/w /h`, `/mon`, `/zoom`, `/admin`, `/o`, `/title`, `/drives`,
  `/wait`, and a base `.rdp` file.
- A connect window shows progress and, on failure, why, with Retry, Close and a quick fix
  ([[detecting-a-failed-rdp-connection]]).
- Connect through an SSH host ([[ssh-tunnels]]). **Duplicate** opens the editor on a copy, every setting
  kept but not pinned (`220036e`).
- The window title says how the computer is reached, "(SSH tunnel via jump01)" or "(via <network>)"
  (`4d0f8f4`). The full-screen bar shows only the address
  ([[full-screen-bar-shows-the-address-not-the-title]]).
- Windows key combinations always go to the session (`keyboardhook:i:1`, `ba273da`). The clipboard is
  shared by default.
- A session can need a network (Network on the toolbar, a Network column); launching it without
  that network asks first ([[network-requirements]]). The grid has column filters
  ([[grid-search-and-filters]]). (`d6fecd6`, `10a3136`)

## How it works
See [[rdp-launcher]]. Key decisions: [[rdp-credentials-by-reference]], [[mstsc-state-is-not-trusted]],
[[sign-generated-rdp-files]], [[rdp-winui-only-for-now]].

## Still open
- Choose a size preset by which monitors are connected (partial: presets, `Monitor`, and per-monitor
  `Variants` exist).
- Set up the signing certificate from the app.
- The tray's "active-session switching" mentioned in [[tray-is-the-daily-ui]] has no todo item yet.

## History
- 2026-10-13: brainstorming, plan in a Claude Docs document ("RDP Launcher – Feature Plan (RDP+
  parity)", phases 0–6).
- 2026-10-26: first slice (`e59e4c8`), Credentials button (`2082db0`), RDP+ import, `/title` and
  `/drives`.
- 2026-10-27: in activities and favorites (`8d7d829`).
- 2026-11-03: connect window (`95b8b51`).
- 2026-11-11: signed `.rdp` files (`43efc06`).
- 2026-11-21: `keyboardhook` (`ba273da`). 2026-11-22: file named after the connection (`0ca8ac5`).
- 2026-12-03: the editor showed an empty Credential box (the editable ComboBox cleared its text on
  load), and **OK then saved the session without its credential**, so editing anything else removed
  it. Fixed in `c0e9ba8` ([[windows-app-sdk]]); found while taking the [[user-guide]] screenshots.
- 2026-12-12 to 2026-12-24: SSH tunnels, Duplicate, credential without the port (`f1b4eb5`).
- 2026-12-24: the user confirmed the window zoom works ([[zooming-a-session-window-in-place]]).

## Sources
- [[commits-007ea0f-to-f1b4eb5]]
- `d28f8dc` ([[commit-9f01db1-and-uncommitted-2026-12-14]])
- [[uncommitted-window-zoom-2026-12-17]]
- `e59e4c8`, `2082db0`, `5e3561e`, `8d7d829`, `95b8b51`, `43efc06`, `ba273da`, `0ca8ac5`
- `docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md`
- `docs/memory/rdp-launcher-plan.md`, `docs/superpowers/plans/todo.md`
- `d6fecd6`, `10a3136`, `c0e9ba8`
