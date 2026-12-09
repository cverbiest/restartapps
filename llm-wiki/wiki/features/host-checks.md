---
type: feature
title: Host checks (pseudo networks)
created: 2026-11-26
updated: 2026-12-08
status: done
sources: [d6fecd6, 6948ed5, 4c5fb27, docs/superpowers/plans/todo.md, src/DevWorkspaceLauncher.Core/HostChecks.cs]
tags: [network, start-page]
---

# Host checks

Committed in `d6fecd6` (2026-11-29).

## What the user can do
- "Add host check..." on the start page or the Networks tab ([[network-status]]) adds a chip that is **green while a host answers**.
- **Check by** (`4c5fb27`): **ping**; a **TCP port**, with presets (SSH 22, RDP 3389, HTTPS 443, HTTP 80,
  SMB 445, WinRM 5985), connected and closed at once with no login; or an **HTTP(S) URL**, where any
  response counts (401, 404, a self-signed certificate). Before, TCP was only reachable by typing
  `host:port`, and HTTP didn't exist. Use TCP where ping is blocked
  ([[ping-blocked-but-the-host-is-reachable]]).
- **Connect** runs a linked action, such as a script that adds routes.
- Edit and delete it in its details window, like a network. Adding, editing or deleting one is
  logged and checked again at once (`4c5fb27`).

## How it works
`HostChecks.cs` (Core, with `HostChecksTests.cs`). The check is still one text, `Host`: `host` is a
ping, `host:port` a TCP connection, an `http://` or `https://` URL a request (`HostChecks.ParseTarget`,
`HostCheckTarget`), so older configurations keep working. `HostCheckEditor` (WinUI) is the shared
"Check by" editor of the add dialog and the details window. Ping and TCP time out after 2 seconds,
HTTP after 5; the HTTP check sends a HEAD request through the system proxy, follows no redirects and
accepts any certificate. It is checked again every 15 seconds, and several
times in the minute after Connect, because adding or removing a route raises no event
([[network-changes-windows-does-not-report]]). Pairs naturally with script [[actions]].
The network logger tries them again every minute, also while only the tray shows, to log when a
host becomes reachable or not (`6948ed5`).

A host check can be the network an RDP session, SSH host or workspace needs
([[network-requirements]]).

## Related
[[network-status]], [[network-requirements]], [[start-page-and-favorites]], [[ping-blocked-but-the-host-is-reachable]]

## Sources
- `d6fecd6`, `6948ed5`, `4c5fb27`
- `docs/superpowers/plans/todo.md`
- `src/DevWorkspaceLauncher.Core/HostChecks.cs`, `src/DevWorkspaceLauncher.WinUI/HostCheckEditor.cs`,
  `src/DevWorkspaceLauncher.WinUI/Pages/StartPage.xaml.cs`
