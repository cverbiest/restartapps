---
type: component
title: RDP launcher engine
created: 2026-11-26
updated: 2026-12-24
sources: [cdf4c9d, e59e4c8, 556ec72, 95b8b51, 43efc06, ba273da, 0ca8ac5, docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md, src/DevWorkspaceLauncher.Core/RdpLauncher.cs]
tags: [rdp, core]
---

# RDP launcher engine

**Where:** `RdpConfiguration.cs`, `RdpOptions.cs`, `RdpFile.cs`, `RdpLauncher.cs`, `RdpConnection.cs`, `CredentialStore`,
`RdpPlusImport.cs` in [[core-library]]. UI: the RDP sessions page and `RdpConnectWindow` in the
[[winui-app]].

## Launch, step by step
1. **Resolve options**, last wins: built-in preset → the session's preset → session fields →
   command-line switches. A preset with `Variants` is resolved for the monitor the session will use:
   the first variant it matches is laid over the preset (`d28f8dc`). Compute the window from the monitor's working area (physical pixels; the
   launcher is PerMonitorV2) minus the frame.
2. **Write the `.rdp` file** in a GUID folder under `%TEMP%`, named after the connection
   ([[rdp-window-title-shows-a-guid]]): base file lines, then model settings, then `/o` pairs that
   don't clash, then forced `keyboardhook:i:1`. Never a password. `desktopscalefactor` only when
   not zoomed in a window.
3. **Sign** it with `rdpsign` if `RdpSigningCertificate` is set ([[sign-generated-rdp-files]]).
4. **Credential**: copy the named generic credential into `TERMSRV/<host>`, never with the port
   (`f1b4eb5`, [[full-screen-bar-shows-the-address-not-the-title]]), for the logon session
   only, unless one exists that the launcher didn't write ([[credential-manager-termsrv]]).
5. **Start** `mstsc.exe "<file>" [/admin]`. Keep the window title set while it runs. Through an SSH
   tunnel, `RdpConnection` opens it first and passes `<computer>.localhost:<port>` as the host
   ([[ssh-tunnels]]).
6. **Wait** for Connected, Failed or Exited ([[detecting-a-failed-rdp-connection]]).
   *Window zoom (`d28f8dc`):* with a zoom above 100% in a window, the remote
   desktop was made that much smaller; once the session window shows, `SessionWindow.ZoomAsync`
   picks the `NNN%` item in its system menu's Zoom submenu (by text, up to 5 minutes for logon
   prompts) and moves the window back to its top-left. Not offered → a log line, no zoom.
   Since `fc1f64d` it waits for the window to settle (same place and size for
   750 ms, at most 5 s) before and after the zoom, then sets the planned place and size, checks the
   result and tries up to three times ([[zooming-a-session-window-in-place]]).
7. **Clean up**: delete the file, and remove the `TERMSRV/<host>` credential when that mstsc exits.

## RdpConnection (`cdf4c9d`)
One saved session being connected: picks the tunnel, opens it, launches, waits, and can be retried
through another SSH host or directly. It looks the session up again on each attempt, so a retry uses
what is saved then. `RdpConnectWindow` only shows its progress and result. `ActivityRunner` uses it when
the app gives no connect window (the [[winforms-app]]). `RdpConnection.WhenSessionsEndAsync` completes
when every session's clean-up is done; it must not need the UI thread, which is gone by then.
The `rdp` command line still calls `RdpLauncher` directly.

## Related
[[rdp-sessions]], [[mstsc]], [[mstsc-state-is-not-trusted]], [[rdp-credentials-by-reference]]

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- [[commits-007ea0f-to-f1b4eb5]]
- `e59e4c8`, `556ec72`, `95b8b51`, `43efc06`, `ba273da`, `0ca8ac5`
- `docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md`
- `src/DevWorkspaceLauncher.Core/RdpLauncher.cs`, `RdpFile.cs`, `RdpOptions.cs`, `d28f8dc`
- [[uncommitted-window-zoom-2026-12-17]]
