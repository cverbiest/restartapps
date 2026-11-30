---
type: decision
title: Sign generated .rdp files to avoid mstsc's unknown-connection warning
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-11-11
sources: [43efc06, docs/superpowers/plans/todo.md]
tags: [rdp, mstsc, security]
---

# Sign generated .rdp files

## Decision
With `"RdpSigningCertificate"` (a certificate thumbprint) in the configuration, each generated `.rdp`
file is signed with `rdpsign`. A file from a trusted publisher connects without mstsc's "Caution:
Unknown remote connection" dialog, and with the redirections it asks for. A signing failure is logged
and the session still connects.

## Context
See [[mstsc-unknown-connection-warning]]. Since the April 2026 Windows update, every unsigned `.rdp`
file gets the dialog, with every redirection (the clipboard too) unchecked.

## Alternatives considered
Not recorded in the sources beyond "sign the files". The todo item was tested: "a trusted publisher
skips the dialog".

## Permanence
Permanent. A follow-up is open: "set up the certificate from the app (create it, show the thumbprint
for the policy)". Until then, the one-time certificate setup is a manual README procedure.

## Consequences
- The setting is per PC, which is fine ([[configuration-belongs-to-one-pc]]).
- Generated files now ask for the clipboard by default (`redirectclipboard:i:1`).

## Sources
- `43efc06`
- `docs/superpowers/plans/todo.md`
