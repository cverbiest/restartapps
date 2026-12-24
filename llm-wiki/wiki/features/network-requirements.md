---
type: feature
title: Network requirements (ask before launching without the network)
created: 2026-11-30
updated: 2026-12-24
status: done
sources: [cdf4c9d, d6fecd6, src/DevWorkspaceLauncher.Core/NetworkRequirements.cs, src/DevWorkspaceLauncher.WinUI/NetworkPromptWindow.cs, docs/superpowers/plans/todo.md]
tags: [network, rdp, ssh, vscode]
---

# Network requirements

## What the user can do
- Give a [[rdp-sessions|RDP session]], an [[ssh-hosts|SSH host]] or a [[vscode-workspaces|VS Code workspace]]
  the network it needs: **Network** on the toolbar of its tab, shown in a **Network** column.
  The network can be an adapter, a Windows VPN connection or a [[host-checks|host check]].
- A workspace on an SSH host needs the host's network, unless it names one itself.
- Launching something whose network is not there, from a tab, the [[start-page-and-favorites|start page]],
  the [[tray]] or an [[activities|activity]], asks once per missing network:
  - **connect** with the network's "Connect with" action and wait for the network to come up;
  - **continue anyway**;
  - **cancel** (logged).
  Without a connect action it says so; continuing is always possible.
- What goes through an [[ssh-tunnels|SSH tunnel]] needs the SSH host's network instead of its own; a
  network in tunnel mode isn't asked for, except by VS Code workspaces (`4d0f8f4`).
- When the connect action is a script, the launch waits for the script to end too, since the network
  can answer before the script has finished setting up routes.

## How it works
- `NetworkRequirements` (Core, `NetworkRequirementsTests.cs`): which network each item or activity
  needs (closing and stopping need none), whether it is available (adapter connected, or host check
  answering), and housekeeping: a needed network keeps its settings so it stays listed while its
  adapter is gone, and those settings are removed again once nothing needs them.
- `NetworkGate` (Core since `cdf4c9d`) checks and has the app ask, once per missing network;
  `ActivityRunner.CheckNetworksAsync` does it for an activity. WinUI asks with `NetworkPromptWindow`,
  which still holds the connect-and-wait flow; the [[winforms-app]] with a plain yes/no question; `NetworkMenu` builds the Network
  toolbar menu.

## Related
[[network-status]], [[host-checks]], [[actions]] (connect actions)

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- `4d0f8f4`
- `d6fecd6`
- `src/DevWorkspaceLauncher.Core/NetworkRequirements.cs`, `src/DevWorkspaceLauncher.WinUI/NetworkPromptWindow.cs`,
  `src/DevWorkspaceLauncher.WinUI/NetworkMenu.cs`
- `docs/superpowers/plans/todo.md` ("Start page", network items)
