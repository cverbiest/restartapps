---
name: docs-at-release
description: Update the user guide (text, demo data, screenshots) when a release is made, not with each feature
metadata:
  type: feedback
---

The user guide in `docs/user/` (text, demo data, shot list, screenshots) is brought up to date when a
release is made, in one pass over what users can see that changed since the last release. Feature
work doesn't touch it, and doesn't offer to re-take screenshots.

**Why:** the user said so on 2026-12-05, after a feature batch (copy menus, ssh-copy-id, tab rail)
had updated the guide and asked to re-take every screenshot. Re-taking shots per feature is churn.

**How to apply:** leave `docs/user/` alone during feature work unless asked; note user-visible
changes in the commit message and `docs/superpowers/plans/todo.md` so the release pass can find
them. CLAUDE.md and `docs/user/MAINTAINING.md` say the same since 2026-12-05.
