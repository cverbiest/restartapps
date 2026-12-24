---
type: feature
title: SSH tunnels
created: 2026-12-24
updated: 2026-12-24
status: done
sources: [cdf4c9d, 4c5a968, 73c8b21, 4d0f8f4, f1b4eb5, docs/superpowers/plans/todo.md]
tags: [rdp, ssh, network]
---

# SSH tunnels

Reach a computer that only an SSH host can reach, without the VPN on this PC.

## What the user can do
- **RDP session**: an SSH tunnel field in the editor (an alias from `~/.ssh/config`), used on every
  connect. Or once: "Connect through SSH tunnel…" on the RDP tab and on the start page's RDP tiles,
  which offers the session's own host, else the last one used (`LastSshTunnelHost`).
- **After a failed connection**: "Via SSH tunnel" on the connect window retries through a picked host,
  or directly (`4d0f8f4`).
- **SSH host**: an SSH tunnel field, which is `ProxyJump` in `~/.ssh/config`
  ([[ssh-config-is-the-one-list]]).
- **Network**: tunnel mode (Networks tab: SSH tunnel menu, Mode column). RDP sessions and SSH hosts that
  need that network go through its SSH host. Back to local keeps the host for next time.
- **Off switch** in Settings (`SshTunnels`, on when absent): hides it all and connects directly, but
  keeps what was set.

## How it works
- `SshTunnel` (Core) runs `ssh -N -L localhost:<free port>:<host>:<port>` without a window, with
  `BatchMode=yes`: **key login only**, never a password question. It waits until the port listens
  (asked of Windows, not by connecting). A failure shows ssh's message with a hint (Copy key, or accept
  the host key first).
- mstsc connects to `<computer>.localhost:<port>`, so its full-screen bar shows a readable name
  ([[full-screen-bar-shows-the-address-not-the-title]]).
- ssh is ended when the mstsc using it exits, **by the running app**. If the app is stopped first (as
  `tools/Publish-App.ps1` does), that ssh stays running. The
  WinForms app avoids this by staying alive, without a window, until its sessions have ended.
- Which host, first match wins: picked for this connection → the session's own → its network's tunnel
  mode (`ConfigurationFile.SshTunnelFor`). For SSH hosts, their own `ProxyJump` wins over the network's
  mode, which is passed as `ssh -J` (`NetworkRequirements.SshJumpFor`).
- A tunnelled item needs the **SSH host's** network instead of its own ([[network-requirements]]).
- With `ssh -J`, WezTerm runs ssh in a local tab, since its SSH domains can't be given a jump host at
  launch ([[wezterm]]).

## Not covered
- The `rdp` command line connects directly. (The [[winforms-app]] did too until `cdf4c9d`; its activities
  now use the tunnel.)
- [[vscode-workspaces]] on a network in tunnel mode still ask for that network.

## Related
[[rdp-sessions]], [[ssh-hosts]], [[network-status]], [[rdp-launcher]]

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- `4c5a968`, `73c8b21`, `4d0f8f4`, `f1b4eb5`
- `src/DevWorkspaceLauncher.Core/SshTunnel.cs`, `NetworkRequirements.cs`, `Configuration.cs`
- `docs/superpowers/plans/todo.md`
