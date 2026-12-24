---
type: source
title: Commit cdf4c9d (configuration, RDP connect and network check move into Core)
created: 2026-12-24
updated: 2026-12-24
sources: [cdf4c9d, v1.0.0]
tags: [architecture, configuration, rdp, network, winforms]
---

# Commit cdf4c9d (2026-12-24)

On branch `feature/core-owns-app-logic`, not merged into `develop` as of 2026-12-24. The commit before
it on `develop`, `f02cba0`, is tagged **`v1.0.0`**, the first release tag: the last version in which each
app had its own copy of this logic.

## Why
The user asked whether a parallel release with the previous UI (WinForms) was still feasible, and
objected that a clash over the configuration should not exist: how it is read, processed and saved
does not belong in a UI. Reading and writing were in Core, but *when* to convert, back up, save and
reload was in each app ([[core-holds-the-behaviour]]).

## What changed
- `ConfigurationSession` (Core): load, convert with a copy, save, reload ([[configuration-store]]).
- `RdpConnection` (Core): tunnel, start, wait, retry; also used by activities that run without a
  connect window ([[rdp-launcher]], [[ssh-tunnels]]).
- `NetworkGate` moved to Core; the app supplies the question ([[network-requirements]]).
- [[winforms-app]]: profile and session controls removed, network question added, two hidden buttons
  visible again. `ProfileOperations` and `SessionOperations` deleted with their tests.
- 17 new tests: `ConfigurationSessionTests`, `NetworkGateTests`, `RdpConnectionTests`.

## Verified, and not
Tests pass (397). WinForms was run on a throwaway configuration. WinUI was published and started. No
real RDP or tunnel connection had been made with it as of 2026-12-24.

## Not done
- The "Connect with" flow (run the action, wait for the script and the network) is still in WinUI's
  `NetworkPromptWindow`.
- The `rdp` command line still ignores SSH tunnels.
- `tools/Publish-App.ps1` publishes only the WinUI app.
- The [[user-guide]] was not updated for `v1.0.0`; its WinForms page still describes profiles and sessions.

## Sources
- `cdf4c9d`, tag `v1.0.0`
- Claude Code session of 2026-12-24 (summarized)
