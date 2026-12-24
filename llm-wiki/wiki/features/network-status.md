---
type: feature
title: Network status chips
created: 2026-11-26
updated: 2026-12-24
status: done
sources: [1ebde29, f812e3b, d6fecd6, 6948ed5, 4c5fb27, docs/superpowers/plans/todo.md]
tags: [network, start-page]
---

# Network status

## What the user can do
- On the start page, one **chip per network**: wired shows the network's name, Wi-Fi the SSID, a VPN
  the connection's name. "no internet" is shown when it has none. Hyper-V switches are left out.
- Developer details: the IP address on the chip; disconnected interfaces are listed too, with a green
  icon when connected.
- Click a chip for a resizable **details window** (addresses, gateway, DNS, DHCP, MAC, speed, id). All
  text can be copied. Right-click copies the IP, name or details.
- Give interfaces a display name, or hide them (saved per adapter id).
- **Connect** opens the right dialog: a Windows VPN's own connect dialog, the Wi-Fi list, or Settings.
  Or it runs a **linked action**, such as the VPN client's app. Renaming or deleting that action
  updates the link. Windows VPN connections are listed while disconnected too (from the phonebook).
- The start page shows only **connected and pinned** networks (never hidden ones), with a link to the
  **Networks tab** (`d6fecd6`): a grid of every interface, Windows VPN connection and
  [[host-checks|host check]], with pin, connect, details, add host check and delete, plus the usual
  [[grid-search-and-filters|search and column filters]].
- **Connection changes are logged** (`6948ed5`) to the activity log for the whole life of the app, also
  while only the tray shows: connected or disconnected (reachable or not for a host check), internet
  access lost or back, address changed. Since `4c5fb27` the first reading at start-up is logged as one
  line (connected networks and every host check), and so is adding, editing or deleting a host check.
  Before, a host check that was already reachable at start-up never showed in the log
  ([[ping-blocked-but-the-host-is-reachable]]). These entries have the Network type in the
  [[activity-log]].
- A network can be in **SSH tunnel mode** (Networks tab, Mode column): what needs it goes through an SSH
  host ([[ssh-tunnels]], `4d0f8f4`).
- Items can need a network; launching one without it asks first ([[network-requirements]]).

## How it works
`Networks.cs` in Core, `NetworkStatus.cs` and `NetworkDetailsWindow.cs` in WinUI. It updates on
Windows' change events, plus Refresh/F5 for changes Windows doesn't report
([[network-changes-windows-does-not-report]]). Interfaces with settings stay listed while their adapter
is gone, because VPN adapters exist only while connected.

Logging: `NetworkChanges.Describe` (Core, `NetworkChangesTests.cs`) compares two readings and words the
changes, and `NetworkChanges.Summary` words the first reading; `NetworkLogger` (WinUI) re-reads 2
seconds after the last of a burst of change events, every minute while host checks exist, and at once
when a host check changes (`NetworkLogger.ReadNow`). A reading failure is logged without the "Could not" wording,
which would raise a tray warning on every retry.

## History
The todo list shows it grew in about six rounds of requests after the first version. All of it landed
in `1ebde29` (2026-11-17), plus Refresh in `f812e3b`. The Networks tab, start-page filtering and
network requirements came in `d6fecd6` (2026-11-29), connection logging in `6948ed5`.

## Related
[[host-checks]], [[network-requirements]], [[start-page-and-favorites]], [[grid-search-and-filters]], [[activity-log]]

## Sources
- `4d0f8f4`
- `1ebde29`, `f812e3b`, `d6fecd6`, `6948ed5`, `4c5fb27`
- `src/DevWorkspaceLauncher.Core/NetworkChanges.cs`, `src/DevWorkspaceLauncher.WinUI/NetworkLogger.cs`
- `docs/superpowers/plans/todo.md` ("Start page")
