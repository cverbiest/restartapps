---
type: solution
title: mstsc's "Caution: Unknown remote connection" dialog
created: 2026-11-26
updated: 2026-11-26
attempts: 1
resolved: yes
sources: [43efc06, docs/superpowers/plans/todo.md, src/DevWorkspaceLauncher.Core/RdpLauncher.cs]
tags: [rdp, mstsc, signing]
---

# mstsc's unknown-connection warning

## Problem
Since the **April 2026 Windows update**, [[mstsc]] shows "Caution: Unknown remote connection" for
every unsigned `.rdp` file, with **every redirection unchecked**, the clipboard too. Every launch from
the launcher writes a fresh, unsigned file ([[mstsc-state-is-not-trusted]]), so every connection hit
the dialog.

## Attempts
The todo list frames it as "Avoid mstsc's … dialog", with one sub-item, "Sign the files". Only that
approach is recorded, and it was *tested* before it was built: "tested: a trusted publisher skips the
dialog".

## What worked
- Create a certificate the machine trusts and add its thumbprint to the "trusted .rdp publishers"
  policy (one-time setup, steps in the README).
- Put the thumbprint in `"RdpSigningCertificate"`.
- Sign each generated file in place with `rdpsign`. A failure is logged, not thrown, and the session
  still connects, with the warning.
- Ask for the clipboard by default (`redirectclipboard:i:1`), unless an option or the base file says
  otherwise.

## Gotchas
- The thumbprint is per PC, which is fine ([[configuration-belongs-to-one-pc]]).
- Setting up the certificate from the app is still an open follow-up.

## Related
[[sign-generated-rdp-files]], [[rdp-sessions]], [[rdp-launcher]]

## Sources
- `43efc06`
- `docs/superpowers/plans/todo.md`
- `src/DevWorkspaceLauncher.Core/RdpLauncher.cs` (`Sign`)
