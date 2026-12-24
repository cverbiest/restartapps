---
type: decision
title: RDP sessions reference credentials in Windows Credential Manager
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-10-13
sources: [e59e4c8, docs/memory/rdp-launcher-plan.md, docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md]
tags: [rdp, security, credentials]
---

# RDP sessions reference credentials, never store them

## Decision
An RDP session in the configuration file only **names** a *generic* credential in Windows Credential
Manager (in practice named `DevLauncher_*`). The configuration file, the command line and the
generated `.rdp` file never hold a password. At launch the username and password are copied into a
short-lived `TERMSRV/<host>` credential that mstsc reads. See [[credential-manager-termsrv]].

## Context
The aim was to replace [[remote-desktop-plus]], which keeps its own encrypted credential profiles.
The user wanted no password storage in the launcher.

## Alternatives considered
- RDP+'s `/p` and `/pe` switches, which carry the password itself, were replaced by `/cred:name`.
- Reusing RDP+'s credentials was rejected (2026-10-13).

## Permanence
Permanent. It is listed as an anti-goal ("a password in the configuration file, on the command line
or in the generated `.rdp` file").

## Consequences
- How long the temporary credential lives was a builder's call: it is removed **when mstsc exits**,
  not "after mstsc has read it", because mstsc reads it again on auto-reconnect. It is persisted for
  the logon session only, so it can't outlive a logoff.
- An existing `TERMSRV/<host>` the launcher didn't write is never touched. The launch then goes ahead
  without autologin and logs that it did.
- UI: a Credentials button opens Credential Manager (`2082db0`). The session editor's Credential field
  is a dropdown of existing `DevLauncher_*` credentials showing their usernames.
- A missing credential is one of the "quick fixes" in the RDP connect window ([[rdp-sessions]]).

## History
- 2026-10-13: decided in brainstorming (credentials by reference).
- 2026-10-26: refined to "generic credential copied into a temporary `TERMSRV/<host>`".

## Sources
- `e59e4c8`, `2082db0`
- `docs/memory/rdp-launcher-plan.md`
- `docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md`
