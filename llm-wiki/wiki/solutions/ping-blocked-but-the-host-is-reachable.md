---
type: solution
title: A host check stays red although the host is reachable
created: 2026-12-08
updated: 2026-12-08
sources: [4c5fb27, d6fecd6]
tags: [network, host-checks]
attempts: 2
resolved: yes
---

# A host check stays red although the host is reachable

## Problem
A [[host-checks|host check]] for a network reached through routes a script adds stayed "Not reachable",
although `ssh` to the same host worked. `ssh -v` showed "Connection established" and only failed later,
for lack of credentials. After the check was fixed and turned green, **nothing appeared in the activity
log**, so the change could not be confirmed there.

## Attempts
1. **Ping** (the default for a bare host name or address since `d6fecd6`). It failed: the host, or
   something on the route, drops ICMP. Ping is the wrong test for "can I use this host".
2. **TCP to the port actually used**, written as `host:22`. It went green at once. This needed no code:
   TCP checks existed since `d6fecd6`, but only behind the `:port` syntax, which only a placeholder
   text mentioned.

## What worked
- Test the service you will use: a TCP connection to port 22 is what ssh's "Connection established"
  step does. It opens and closes the connection, with no login, so missing credentials don't matter.
- `4c5fb27` made the choice visible: "Check by" ping, TCP port (presets such as SSH 22, RDP 3389) or
  HTTP(S) URL. A URL counts as reachable on **any** response, including 401, 404 or a self-signed
  certificate, which is like `curl` reaching the server. Stored in the same `Host` field: `host`,
  `host:port` or a URL.
- The missing log line had two causes, both fixed in `4c5fb27`. Saving a host check logged nothing,
  and the network logger logs only *changes*, checking host checks once a minute. Also, the first
  reading after the app starts was the silent baseline, so a check that was already reachable at
  start-up never showed. Now an edit is logged and re-checked at once, and the start-up state is
  logged as one line.

## Gotchas
- An SSH-specific check (running `ssh.exe`) was considered and left out: TCP to 22 tests the same
  connection without starting a process.
- "Several checks per network, reachable if any answers" (such as ping or TCP 22) was offered and
  deferred; no real case needed it yet.
- The HTTP check accepts any certificate and follows no redirects on purpose: it tests the network,
  not the server. It goes through the system proxy, so the name may not need to resolve locally.

## Related
[[host-checks]], [[network-status]], [[activity-log]], [[network-changes-windows-does-not-report]]

## Sources
- `4c5fb27`, `d6fecd6`
- `src/DevWorkspaceLauncher.Core/HostChecks.cs`, `src/DevWorkspaceLauncher.WinUI/NetworkLogger.cs`
- The Claude Code session of 2026-12-05 to 2026-12-08 (summarized)
