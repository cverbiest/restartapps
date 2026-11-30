---
type: decision
title: Import RDP+ favorites from a decrypted listing made outside the launcher
created: 2026-11-26
updated: 2026-11-26
status: permanent
decided: 2026-10-26
sources: [556ec72, 622451b, 5e3561e, 70c6bb2, docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md, docs/memory/no-commit-before-feedback.md]
tags: [rdp, rdp-plus, security]
---

# Import RDP+ favorites from a decrypted listing

## Decision
The RDP sessions page has an **Import RDP+** button. It reads a decrypted listing of
[[remote-desktop-plus]]'s favorites (`rdpplus.favorites.txt`, one `name | secure=... | command line`
per favorite), which a **local, git-ignored script** produces. Only sessions and options are
imported, never credential profiles. `/i:profile` becomes the session's Credential.

## Context
The user asked for it on 2026-10-26, which superseded [[no-import-from-rdp-plus]]. RDP+ favorites are
encrypted.

## Alternatives considered
Decrypting inside the launcher was rejected: the import is a one-time move, and keeping RDP+'s key out
of the launcher was preferred.

## Permanence
Permanent as a design. In practice it is a one-time migration tool.

## Consequences
- The user's 35 favorites set the priorities that followed: `/v` 35, `/title` 34, `/i` 32, `/fit` 24,
  `/w /h` 11, `/drives` 7, `/o` (gateway) 4, `/admin` 2. So `/title` and `/drives` were added in the
  same change.
- Keeping the export script out of the repo took three tries. See
  [[keeping-the-rdp-plus-export-script-out-of-git]].

## Sources
- `556ec72`, `622451b`, `5e3561e`, `70c6bb2`
- `docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md`
- `docs/memory/no-commit-before-feedback.md`
