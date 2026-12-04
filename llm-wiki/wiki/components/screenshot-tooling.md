---
type: component
title: Screenshot tooling
created: 2026-12-03
updated: 2026-12-03
sources: [025e886, docs/user/MAINTAINING.md, tools/docs/screenshots.psd1]
tags: [docs, screenshots, tools, hyper-v]
---

# Screenshot tooling

## Purpose
Makes every picture in the [[user-guide]] from the fictional demo data, in a clean, throw-away
Windows, so nothing from the developer's own PC (hosts, networks, workspaces, log) can end up in an
image. Re-taking the shots after a change is one command.

## Where it lives
| Path | Role |
|---|---|
| `tools/docs/screenshots.psd1` | The shot list: name, tab, steps (click, select, type, keys, waits), tidy-up steps, other window or element, recording flag; and the window size (1400 x 780) |
| `tools/docs/Update-Screenshots.ps1` | Publishes the app, then runs the capture in the VM or in Windows Sandbox (`-Target Auto/VM/Sandbox`); `-Only`, `-SkipPublish`, `-KeepOpen` |
| `tools/docs/sandbox/Invoke-Capture.ps1` | Runs inside the guest: installs the demo data and `DevLauncher_*` credentials, starts the app in light mode at a fixed size, walks each shot with UI Automation, saves PNGs |
| `tools/docs/vm/New-CaptureVM.ps1` | Builds the Hyper-V screenshot VM once from a Windows 11 ISO, unattended |
| `tools/docs/vm/autounattend.xml`, `Initialize-Guest.ps1`, `capture-vm.psd1` | The unattended install, the guest's first-logon setup, the VM's name, folder and account |

## How a VM run works
1. Turn the VM off and restore its *Clean* checkpoint, then start it.
2. Wait for PowerShell Direct and for an interactive desktop session (explorer in a session > 0).
3. Copy the published app and the capture kit in with PowerShell Direct.
4. Start the capture through a scheduled task that runs **interactively** in the auto-logon
   session, because PowerShell Direct itself has no desktop.
5. Wait for `done.txt`, copy the results out, and restore the checkpoint (unless `-KeepOpen`).

In the VM the capture waits 60 seconds after logon before starting the app: Windows' logon-time
environment broadcasts would otherwise show up as banners in the app.

## Collaborators
[[winui-app]] (what is captured), [[user-guide]] (where the images go), [[grid-search-and-filters]]
(the planned recording).

## Shaped by
[[taking-screenshots-in-a-clean-windows]], [[no-employer-specific-names]],
[[user-guide-kept-with-the-code]]

## Sources
- `025e886`
- `docs/user/MAINTAINING.md`, `tools/docs/screenshots.psd1`, `tools/docs/Update-Screenshots.ps1`,
  `tools/docs/sandbox/Invoke-Capture.ps1`, `tools/docs/vm/New-CaptureVM.ps1`
