---
type: source
title: "Commit c237dae: fictional names instead of employer-specific ones"
created: 2026-11-28
updated: 2026-11-28
sources: [c237dae]
tags: [process, privacy]
---

# Commit c237dae: fictional names instead of employer-specific ones

One commit (2026-11-28, pushed to `origin/develop` the same day), 20 files, text-only: no code
logic changed.

## What changed
- Examples, docs and tests used real internal host names, domains, a VPN name, a Windows domain and
  user names from the machine the project is developed on. They now use placeholders and the
  fictional company **Contoso**: `contoso.local`, domain `CONTOSO`, `example.com`, user `alex`,
  hosts `dev-host-01`, `rds01`, `demo01`, VPN `contoso-vpn`.
- Files: `README.md`, `devworkspacelauncher.example.json`, specs and plans under
  `docs/superpowers/`, `todo.md`, comments in `src/DevWorkspaceLauncher.Core/RdpPlusImport.cs` and
  `src/DevWorkspaceLauncher.Core/VsCode.cs`, and 10 test files (all 304 Core tests still pass).
- The root `CLAUDE.md` gained a section that makes this a standing rule.
- `LICENSE` keeps the author's copyright line: it is authorship, not an example.

## Takeaways
- New decision: [[no-employer-specific-names]].
- The same rule was applied to this wiki before the commit (an internal host name replaced in
  [[detecting-open-vscode-workspaces]] and [[vscode-exits-when-launched-from-vscode]]), and the
  wiki schema got a matching rule and lint check.
- The real names are still in the earlier, already-pushed commits; removing them would mean
  rewriting history (open question in [[overview]]).
- [[secret-scan-before-claude-commits]] ran on the commit (0 findings). TruffleHog finds
  credentials, not names, so it would not have caught these.

## Pages created or updated
- created: [[no-employer-specific-names]]
- updated: [[overview]] (open question)

## Sources
- `c237dae`
