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

## [2026-11-30] ingest | commits d6fecd6..61e4e91
watermark: 61e4e91
- created: [[commits-d6fecd6-to-61e4e91]], [[network-requirements]], [[output-capture]], [[grid-search-and-filters]], [[column-filters-in-the-header-row]]
- updated: [[host-checks]] (done), [[network-status]], [[actions]], [[consistent-ux-across-tabs]], [[network-changes-windows-does-not-report]] (4 attempts), [[rdp-sessions]], [[ssh-hosts]], [[vscode-workspaces]], [[uncommitted-work-2026-11-26]] (landed), [[overview]], index
- read: the 4 commit messages and stats; NetworkRequirements, NetworkPromptWindow, CapturedOutput, OutputWindow, NetworkChanges, NetworkLogger, ColumnFilters
- notes: [[column-filters-in-the-header-row]] draws on the Claude Code session of 2026-11-29 that wrote the change (summarized; the intermediate attempts were never committed)
- notes: index page count corrected to the files on disk (it said 70; there were 73)

## [2026-12-03] ingest | commits c0e9ba8..025e886
watermark: 025e886
- created: [[commits-c0e9ba8-to-025e886]], [[user-guide]], [[screenshot-tooling]], [[taking-screenshots-in-a-clean-windows]], [[user-guide-kept-with-the-code]]
- updated: [[consistent-ux-across-tabs]] (toolbars wrap), [[activities]], [[rdp-sessions]], [[start-at-logon]], [[windows-app-sdk]] (3 pitfalls), [[todo-list]], [[project-memory-and-dev-docs]], [[winforms-app]], [[no-employer-specific-names]], [[overview]] (open question 4 narrowed), index
- resolved: the four dev-docs contradictions; callouts on [[core-library]], [[activities-are-the-only-group]], [[winforms-left-behind-for-now]], [[slimming-the-winui-publish]] now say "Resolved 2026-12-03"
- notes: [[taking-screenshots-in-a-clean-windows]] draws on the Claude Code sessions of 2026-11-30 to 2026-12-03 (summarized); only the final state is committed

## [2026-12-08] ingest | commits c373334..4c5fb27
watermark: 4c5fb27
- created: [[commits-c373334-to-4c5fb27]], [[activity-log]], [[tab-rail]], [[ping-blocked-but-the-host-is-reachable]]
- updated: [[host-checks]], [[network-status]], [[ssh-hosts]], [[consistent-ux-across-tabs]] (icon-only CRUD, Copy, select on tab), [[user-guide-kept-with-the-code]] (uncommitted change flagged), [[winui-app]], [[overview]] (open question 6), index
- read: both commit messages and stats; SshCopyId, NavigationLayout, SelectOnTab, the memory and todo diffs of c373334
- notes: [[ping-blocked-but-the-host-is-reachable]] draws on the Claude Code session of 2026-12-05 to 2026-12-08 (summarized)
- notes: uncommitted CLAUDE.md / MAINTAINING.md / docs-at-release.md change the user-guide rule to "per release"; flagged, not treated as decided

## [2026-12-14] schema | the wiki has priority over docs/memory
- "What this wiki is for": written by Claude for Claude, the main project knowledge; memory is the inbox. Ingest step 2: every memory changed since the watermark must land on a page.
- Matches the uncommitted parent `CLAUDE.md` change of the same day ([[wiki-before-memory]]).

## [2026-12-14] ingest | commit 9f01db1 + uncommitted work
watermark: 9f01db1
- created: [[commit-9f01db1-and-uncommitted-2026-12-14]], [[user-guide-updated-per-release]], [[wiki-before-memory]]
- updated: [[user-guide-kept-with-the-code]] (superseded), [[project-memory-lives-in-the-repo]], [[project-memory-and-dev-docs]] (9 memories), [[no-commit-before-feedback]], [[rdp-sessions]], [[rdp-launcher]], [[mstsc]], [[winui-app]], [[todo-list]], [[overview]] (open question 6 closed), index
- read: `9f01db1`; uncommitted diffs of CLAUDE.md, docs/memory, todo, dev README, Rdp*.cs, WinUI csproj; tools/Publish-App.ps1
- skipped: `1e208c9` (the previous ingest itself)
- notes: index page count corrected to the files on disk (88). [[wiki-before-memory]] draws on the Claude Code session of 2026-12-14 (summarized).

## [2026-12-14] ingest | commits d9a634a..d28f8dc
watermark: d28f8dc
- created: none (the content was ingested as uncommitted work earlier the same day)
- updated: [[commit-9f01db1-and-uncommitted-2026-12-14]] (committed note), [[rdp-sessions]] (zoom works, being refined), [[rdp-launcher]], [[mstsc]], [[winui-app]], [[todo-list]], [[no-commit-before-feedback]], [[project-memory-lives-in-the-repo]], [[wiki-before-memory]], [[project-memory-and-dev-docs]], index
- read: messages and stats of `3a4deeb` and `d28f8dc`; `d9a634a` is the previous ingest
- notes: "(uncommitted as of 2026-12-14)" markers replaced by commit hashes. Older "(uncommitted)" markers from 2026-11-26 remain on [[app-controller]], [[core-library]], [[start-page-and-favorites]]; left for a lint pass.

## [2026-12-17] ingest | no new commits; uncommitted window zoom
watermark: e50111f
- created: [[uncommitted-window-zoom-2026-12-17]], [[zooming-a-session-window-in-place]]
- updated: [[rdp-launcher]], [[mstsc]], [[rdp-sessions]], [[todo-list]], index (90 pages)
- read: `git log d28f8dc..HEAD` (only `e50111f`, the previous ingest itself, skipped); the working-tree diff of `src/DevWorkspaceLauncher.Core/RdpLauncher.cs`; docs, memory, specs, plans and todo unchanged
- notes: the zoom refinement is uncommitted and not treated as decided; the solution page is `resolved: partly`

## [2026-12-24] ingest | commits 007ea0f..f1b4eb5
watermark: f1b4eb5
- created: [[commits-007ea0f-to-f1b4eb5]], [[ssh-tunnels]], [[full-screen-bar-shows-the-address-not-the-title]]
- updated: [[rdp-sessions]], [[rdp-launcher]], [[mstsc]], [[credential-manager-termsrv]], [[rdp-window-title-shows-a-guid]], [[zooming-a-session-window-in-place]] (committed; resolved, confirmed by the user), [[uncommitted-window-zoom-2026-12-17]], [[ssh-hosts]], [[network-requirements]], [[network-status]], [[start-page-and-favorites]], [[ssh-config-is-the-one-list]], [[todo-list]], [[overview]], index (95 pages)
- read: the commit messages and stats; the Core diffs, SshTunnelDialog, AppState, LaunchItem, the todo diff; docs/memory unchanged
- skipped: `b4ecdf4` (the previous ingest itself)
- notes: page count corrected to the files on disk (it said 90; there were 92)
- notes: [[full-screen-bar-shows-the-address-not-the-title]] draws on the Claude Code session of 2026-12-24 (summarized)

## [2026-12-24] ingest | commit cdf4c9d (branch feature/core-owns-app-logic) + tag v1.0.0
watermark: cdf4c9d
- created: [[commit-cdf4c9d-core-owns-app-logic]]
- updated: [[core-holds-the-behaviour]], [[winforms-left-behind-for-now]] (superseded), [[two-front-ends-trial]], [[rdp-winui-only-for-now]], [[activities-are-the-only-group]], [[configuration-store]], [[core-library]], [[rdp-launcher]], [[winforms-app]], [[winui-app]], [[network-requirements]], [[ssh-tunnels]], [[configuration-live-reload]], [[activities]], [[todo-list]], [[overview]], index (96 pages)
- read: `cdf4c9d` (written in the same Claude Code session, summarized); docs/memory unchanged
- skipped: `f02cba0` (the previous ingest itself)
- notes: the commit is not merged into develop yet; if the branch is rebased or squashed, the hash and watermark change
