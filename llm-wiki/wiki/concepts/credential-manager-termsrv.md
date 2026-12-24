---
type: concept
title: Credential Manager and TERMSRV/<host> credentials
created: 2026-11-26
updated: 2026-12-24
sources: [e59e4c8, 2082db0, docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md]
tags: [rdp, credentials, windows]
---

# Credential Manager and TERMSRV/ credentials

- **Generic credentials** (named `DevLauncher_*` by convention) hold the username and password. The
  user creates them in Windows Credential Manager. The RDP sessions page has a Credentials button that
  opens it.
- **`TERMSRV/<host>`** is the credential [[mstsc]] looks for to log in automatically. The launcher
  writes one per launch from the generic credential, persisted for the **logon session only**, and
  removes it when that mstsc exits.
- **No port in the name.** mstsc looks up `TERMSRV/<host>` whatever the port; an entry saved as
  `TERMSRV/<host>:<port>` is ignored and mstsc asks for the password. The launcher got this wrong until
  `f1b4eb5` ([[full-screen-bar-shows-the-address-not-the-title]]).
- If the app is stopped while a session runs, its temporary entry stays until logoff.
- An existing `TERMSRV/<host>` that the launcher didn't write (for example mstsc's "Remember me") is
  never touched ([[mstsc-state-is-not-trusted]]).

See [[rdp-credentials-by-reference]].

## Sources
- `f1b4eb5`
- `e59e4c8`, `2082db0`
- `docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md`
