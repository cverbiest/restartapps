---
type: solution
title: The full-screen bar shows the address, not the title
created: 2026-12-24
updated: 2026-12-24
attempts: 2
resolved: partly
sources: [4d0f8f4, f1b4eb5, src/DevWorkspaceLauncher.Core/SshTunnel.cs]
tags: [rdp, mstsc, ssh, credentials]
---

# The full-screen bar shows the address, not the title

## Problem
A full-screen RDP session through an [[ssh-tunnels|SSH tunnel]] showed `127.0.0.1` at the top. The
session's own title never shows there either, tunnel or not.

## Attempts
1. **Set the window title** (`4d0f8f4`): name, real computer and "(SSH tunnel via jump01)" on the
   session window. Correct on the taskbar, in Alt+Tab and on a windowed session, but in full screen
   the user sees [[mstsc]]'s **connection bar**, a separate window that mstsc draws itself.
2. **Give mstsc a readable address** (`f1b4eb5`): `<computer>.localhost:<port>` instead of
   `127.0.0.1:<port>`. The first version broke the login (below).

## What worked
- Windows resolves any name under `.localhost` to `::1` and `127.0.0.1`, without a hosts entry. Where
  it doesn't, or for an IPv6 target, the app falls back to `127.0.0.1`.
- ssh binds `localhost` (both loopback addresses), so mstsc isn't refused on `::1` first.
- The bar then shows `<computer>.localhost`.

**Still not possible:** the session's own title in the bar. No `.rdp` setting or switch for it is
known. For a session whose Host is an IP address, use a name instead (DNS or the hosts file).

## The login it broke: TERMSRV has no port
With the new name, mstsc asked for the password. The launcher saved `TERMSRV/<host>:<port>` for ports
other than 3389, but mstsc looks up `TERMSRV/<host>` **without the port**. Tunnels had only worked
because the user had a remembered `TERMSRV/127.0.0.1` login, used for every tunnel whatever credential
the session named. Now `RdpLauncher.CredentialTarget` leaves the port out; the user confirmed it helped.
Direct connections on another port had the same bug ([[credential-manager-termsrv]]).

## Rejected
- **`alternate full address`** in the `.rdp` file: while connecting, mstsc still showed `127.0.0.1`.
- **Drawing our own label over the bar**: the user turned it down (2026-12-24) as a messy workaround.
  Don't propose it again.
- **Hosting Microsoft's RDP control** (it has `ConnectionBarText`): means replacing mstsc.

## Gotchas
- When a login works "by itself", check that it isn't a remembered `TERMSRV/` entry doing it.
- A test `.rdp` file without `authentication level` didn't connect in a scripted probe; with
  `authentication level:i:0` it did.
- Don't hard-code a test port: Windows reserves ranges, and ssh then fails with "Permission denied".
- mstsc may show its certificate warning once more per computer, as the name is new (expected, not
  observed).

## Related
[[ssh-tunnels]], [[rdp-window-title-shows-a-guid]], [[rdp-launcher]], [[rdp-credentials-by-reference]]

## Sources
- `4d0f8f4`, `f1b4eb5`; the Claude Code session of 2026-12-24 (summarized)
- `src/DevWorkspaceLauncher.Core/SshTunnel.cs`, `RdpLauncher.cs`
