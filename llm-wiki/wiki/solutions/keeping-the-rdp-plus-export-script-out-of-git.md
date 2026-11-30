---
type: solution
title: Keeping the RDP+ export script out of git
created: 2026-11-26
updated: 2026-11-26
attempts: 3
resolved: partly
sources: [556ec72, 622451b, 5e3561e, 70c6bb2, d20703e, docs/memory/no-commit-before-feedback.md]
tags: [rdp-plus, git, security, process]
---

# Keeping the RDP+ export script out of git

## Problem
The [[import-rdp-plus-favorites-from-a-listing]] needs a script that decrypts
[[remote-desktop-plus]]'s favorites file. It uses RDP+'s own decryption, and the user did not want it
in the repository. It had already been committed before they had seen it.

## Attempts
1. **`556ec72`** (2026-10-26 07:10): the import was committed *with*
   `tools/Export-RdpPlusFavorites.ps1`, and the commit message named the script.
2. **`622451b`** (07:31, same parent `2082db0`): the commit was redone without the script, and with
   `.gitignore` entries for `rdpplus.favorites.txt` and the script. The user did this by hand ("had to
   reset and gitignore it themselves"). `70c6bb2` then also removed the script's name from the code and
   the spec ("the export script, which stays out of the repo").
3. **`5e3561e`** (same author date as `556ec72`, on `origin/develop`): a third version of the same
   commit, whose message says "a local, git-ignored script". It was merged with conflicts in
   `.gitignore` and the RDP spec (`d20703e`).

## What worked
Today, `tools/Export-*.ps1` and `rdpplus.favorites.txt` are git-ignored, and the script exists only
locally in `tools/`.

## Gotchas
> [!warning] Still in the history
> **`556ec72` is still reachable from `develop` and `origin/develop`.** `git log --full-history --all
> -- tools/Export-RdpPlusFavorites.ps1` shows it, through the merge `d20703e`. A plain `git log --
> <path>` hides it because of history simplification. So the script the user wanted kept out **was
> pushed** and is still in the repository's history. Removing it would mean rewriting published
> history. **Open question for the user:** does this matter (is the repo public or shared)?

Lesson recorded in memory: [[no-commit-before-feedback]], and be careful with anything touching
third-party crypto or private data.

## Related
[[import-rdp-plus-favorites-from-a-listing]], [[secret-scan-before-claude-commits]], [[rdp-sessions]]

## Sources
- `556ec72`, `622451b`, `5e3561e`, `70c6bb2`, `d20703e`
- `docs/memory/no-commit-before-feedback.md`
- `.gitignore` (lines 68–69)
