---
type: decision
title: Scan for secrets before Claude commits
created: 2026-11-26
updated: 2026-11-28
status: permanent
decided: 2026-10-30
sources: [82dc45f, fb0a829]
tags: [security, process, claude-code]
---

# Scan for secrets before Claude commits

## Decision
A Claude Code **PreToolUse hook** runs TruffleHog over what a commit would contain (staged content,
plus changed and untracked files not staged yet) before any `git commit` Claude runs in this repo. It
blocks the commit on findings. Without `trufflehog` on PATH it also blocks, and prints how to install
it. Since `fb0a829` it reports "0 findings in N file(s)" on clean commits too, without git's
line-ending warnings.

## Context
Not stated in the commit. It came four days after the RDP+ export-script episode
([[keeping-the-rdp-plus-export-script-out-of-git]]) and in a project that handles credentials
([[rdp-credentials-by-reference]]). That link is an inference, not a documented reason.

## Permanence
Permanent (no end trigger is mentioned).

## Consequences
It fails closed: a machine without TruffleHog can't have Claude commit at all.
TruffleHog finds credentials, not names: employer-specific names are covered by a separate rule,
[[no-employer-specific-names]].

## Sources
- `82dc45f`, `fb0a829`
