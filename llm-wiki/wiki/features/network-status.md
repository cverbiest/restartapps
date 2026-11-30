---
type: feature
title: Network status chips
created: 2026-11-26
updated: 2026-11-26
status: done
sources: [1ebde29, f812e3b, docs/superpowers/plans/todo.md]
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

## How it works
`Networks.cs` in Core, `NetworkStatus.cs` and `NetworkDetailsWindow.cs` in WinUI. It updates on
Windows' change events, plus Refresh/F5 for changes Windows doesn't report
([[network-changes-windows-does-not-report]]). Interfaces with settings stay listed while their adapter
is gone, because VPN adapters exist only while connected.

## History
The todo list shows it grew in about six rounds of requests after the first version. All of it landed
in `1ebde29` (2026-11-17), plus Refresh in `f812e3b`.

## Related
[[host-checks]], [[start-page-and-favorites]]

## Sources
- `1ebde29`, `f812e3b`
- `docs/superpowers/plans/todo.md` ("Start page")
