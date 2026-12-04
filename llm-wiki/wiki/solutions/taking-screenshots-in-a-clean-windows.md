---
type: solution
title: Taking screenshots in a clean Windows
created: 2026-12-03
updated: 2026-12-03
attempts: 3
resolved: yes
sources: [025e886, tools/docs/vm/New-CaptureVM.ps1, tools/docs/sandbox/Invoke-Capture.ps1]
tags: [screenshots, hyper-v, ui-automation, winui]
---

# Taking screenshots in a clean Windows

## Problem
The [[user-guide]] needs screenshots that show only the fictional demo data. The developer's own
desktop shows real hosts, networks and workspaces, so the shots must come from a clean Windows,
driven by a script, and repeatable after every change.

The evidence for the attempts is the Claude Code sessions of 2026-11-30 to 2026-12-03 (summarized);
only the final state is committed (`025e886`).

## Attempts
1. **Windows Sandbox.** The first design: a `.wsb` file maps the app and the kit in, the capture runs
   at logon and the sandbox shuts down. The sandbox would not start on this PC; the user's
   explanation is that full Hyper-V is in use (the PC already runs other VMs). Kept as an option
   (`-Target Sandbox`) for PCs where it works.
2. **A Hyper-V VM, installed unattended, pressing Enter at boot.** An install ISO plus a second ISO
   with `autounattend.xml`. A Gen2 VM shows "Press any key to boot from CD or DVD" for a few
   seconds, so the script kept pressing Enter (`Msvm_Keyboard`). Once Setup was up, those Enters hit
   **Cancel**, and the install stalled at "Are you sure you want to quit?".
3. **Same, pressing Tab instead.** Tab passes the boot prompt and does nothing harmful in Setup. The
   install finishes unattended in about 30 minutes; a *Clean* checkpoint is taken at the end.

## What worked
A Hyper-V Gen2 VM (`tools/docs/vm/New-CaptureVM.ps1`): unattended install with auto-logon and a
first-logon script that turns off sleep, the lock screen, updates and tips. Each run restores the
checkpoint, copies the app in with PowerShell Direct and runs the capture as an **interactive
scheduled task** in the logged-on desktop session. See [[screenshot-tooling]].

## Gotchas
Found while getting the 14 shots right:
- **PowerShell Direct has no desktop.** UI Automation and window capture need the interactive
  session, hence the scheduled task.
- **Logon broadcasts.** Right after logon Windows sends environment changes (`WM_SETTINGCHANGE`),
  which the app shows as banners ([[launched-apps-miss-new-path-entries]]). The capture waits
  60 seconds in the VM and closes any banner below the title bar.
- **Focus tooltips.** Invoking a button with UI Automation puts WinUI in keyboard mode, and a focused
  button shows its tooltip in the picture. A real mouse click on the title bar returns it to pointer
  mode. The pointer is parked at the screen's edge before each grab.
- **Automation names differ in case** from the labels ("Filter on kind." vs "Kind"): the capture
  matches names case-insensitively.
- **PowerShell variables are case-insensitive**: a local `$scope` silently overwrote the `$Scope`
  parameter.
- **Wait for layout.** A page that still animates (the Networks intro) or a window not yet drawn
  (network details) produces a garbled or empty shot; steps carry explicit waits.
- **A menu on the last column** opens past the window's edge; the filter shot uses a middle column.
- **VM thumbnails** (`GetVirtualSystemThumbnailImage`, used only to watch the install) are RGB565 with
  a buffer a few bytes larger than width x height x 2; copying it in one go crashed PowerShell. Copy
  row by row.
- The VM uses a Windows evaluation that expires; rebuild it with `-Force`. It needs about 25 GB.

## Related
[[screenshot-tooling]], [[user-guide]], [[windows-app-sdk]], [[no-employer-specific-names]]

## Sources
- `025e886`
- `tools/docs/vm/New-CaptureVM.ps1`, `tools/docs/sandbox/Invoke-Capture.ps1`,
  `tools/docs/Update-Screenshots.ps1`, `docs/user/MAINTAINING.md`
- The Claude Code sessions of 2026-11-30 to 2026-12-03 (summarized)
