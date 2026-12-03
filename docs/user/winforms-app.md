# The WinForms app

`DevWorkspaceLauncher.WinForms.exe` is the older of the two apps. It reads the same configuration
file, but it has not kept up. It has no activities, RDP sessions, SSH hosts, networks, tray or start
page, and it still works with **app profiles** and **workspace sessions**. The WinUI app turns those
into activities when it first loads them, after which the WinForms app no longer sees them. Use the
WinUI app; this page describes the WinForms app for those who still run it.

## Apps tab

One row per application in `Actions`, with two tick boxes:

| Column | Meaning |
| --- | --- |
| **Kill** | Stopped by **Kill && Start Selected**. Starts from the action's `Kill` field |
| **Restart** | Started by **Kill && Start Selected**, and restarted by **Restart Selected**. Starts from `Restart` |

- **Kill && Start Selected** stops every application ticked Kill, waits a second, then starts every
  application ticked Restart.
- **Restart Selected** stops and restarts only the applications ticked Restart.
- **Edit Config** opens the configuration file.

Ticks you change apply until the next reload; they are not saved.

**Profiles** are named sets of ticks: **Load**, **Save As...**, **Update**, **Delete**. Every profile
also gets a one-click button above the tabs, which loads it and runs Kill && Start Selected at once.
An application a profile does not mention is cleared (neither stopped nor started).

## Workspaces tab

The same VS Code workspaces as in the WinUI app, with **Pref** (preferred list), **Close** and **Open**
ticks, **Close Selected**, **Open Selected**, **Show all recent** and **Refresh**. **Sessions** are
named sets of workspaces to open together, managed like profiles, with one-click buttons too.

## In the configuration file

```json
"Profiles": [
  { "Name": "Docking", "Entries": [ { "Name": "Teams", "Kill": true, "Restart": true } ] }
],
"WorkspaceProfiles": [
  { "Name": "Portal work", "Workspaces": [ "file:///c%3A/src/contoso-portal" ] }
]
```
