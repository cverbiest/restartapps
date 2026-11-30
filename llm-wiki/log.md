# Log

Append-only. `grep "^## \[" log.md | tail -5` shows recent activity.

## [2026-11-26] schema | CLAUDE.md created
- Wiki about the Developer Workspace Launcher (repo one level up), batch ingests, English, Obsidian-style links.
- Emphasis: hard-won solutions (attempts), decisions with permanent/temporary status.

## [2026-11-26] ingest | commits 16b301f..cd0a0e7 + specs, plans, todo, memory, dev docs, uncommitted work
watermark: cd0a0e7
- created: [[overview]], 23 decisions, 14 solutions, 13 features, 7 components, 9 concepts, 4 source pages (70 pages)
- read: all 53 commit messages and stats; 4 specs; the WinUI plan (start); todo.md; docs/memory (8); docs/development (2); README (outline + PWA section); uncommitted diff; targeted code (RdpLauncher, SshHosts, VsCode, Native)
- not read: the 1,923-line VS Code plan (skimmed via spec), most of README.md, full diffs, Claude Code session transcripts
- contradictions flagged: dev docs vs code (4), rdp-launcher-plan memory vs RDP+ import
- notable: `556ec72` (with tools/Export-RdpPlusFavorites.ps1) is reachable from origin/develop
- open questions: WinUI vs WinForms; automatic window restore; export script in history; fix stale docs

## [2026-11-28] schema | no employer- or environment-specific knowledge
- Rule added under Sources, and a matching lint check: no employer name, internal hosts, domains, IPs, network names, people; use generic placeholders.
- Applied: an internal host name replaced in [[detecting-open-vscode-workspaces]] and [[vscode-exits-when-launched-from-vscode]].

## [2026-11-28] ingest | commit c237dae
watermark: c237dae
- created: [[commit-c237dae-fictional-names]], [[no-employer-specific-names]]
- updated: [[overview]] (open question 5, sources), [[secret-scan-before-claude-commits]] (link), index
- notes: text-only commit; real names remain in earlier pushed commits (open question)
