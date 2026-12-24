# Index

A catalog of every wiki page. Claude updates it on every ingest. 96 pages (with the overview), updated 2026-12-24.

## Overview
- [[overview]]: what the project is, where it stands, themes, open questions · updated 2026-12-24

## Decisions
- [[activities-are-the-only-group]]: profiles and sessions became activities · permanent · 2026-10-27
- [[apps-renamed-to-actions]]: apps become actions, plus built-in actions · permanent · 2026-11-03
- [[configuration-belongs-to-one-pc]]: config stays on one PC; monitors change · permanent · 2026-10-31
- [[consistent-ux-across-tabs]]: every grid works the same; search, header filters, Copy, icon-only CRUD · permanent · 2026-10-27
- [[core-holds-the-behaviour]]: UI-free Core, thin front ends; restated 2026-12-24 · permanent · 2026-10-25
- [[import-rdp-plus-favorites-from-a-listing]]: one-time import via a local decrypted listing · permanent · 2026-10-26
- [[mstsc-state-is-not-trusted]]: explicit .rdp files, never mstsc's saved state · permanent · 2026-10-13
- [[no-commit-before-feedback]]: review first; publish before asking (working agreement) · permanent · 2026-10-26
- [[no-employer-specific-names]]: placeholders and fictional names (Contoso), never real ones · permanent · 2026-11-28
- [[no-import-from-rdp-plus]]: no RDP+ import · **superseded** · 2026-10-13
- [[project-memory-lives-in-the-repo]]: memory and todo in git; per-PC steps not · permanent · 2026-10-26
- [[rdp-credentials-by-reference]]: Credential Manager by name, temporary TERMSRV · permanent · 2026-10-13
- [[rdp-winui-only-for-now]]: RDP tab in WinUI only · **temporary** · 2026-10-26
- [[rename-to-developer-workspace-launcher]]: new name, one `AppIdentity` · permanent · 2026-10-25
- [[secret-scan-before-claude-commits]]: TruffleHog hook blocks Claude's commits on findings · permanent · 2026-10-30
- [[shared-configuration-in-appdata]]: one config in %APPDATA%, portable override, migrations · permanent · 2026-10-25
- [[sign-generated-rdp-files]]: rdpsign with a trusted certificate · permanent · 2026-11-11
- [[ssh-config-is-the-one-list]]: ~/.ssh/config is the source of truth · permanent · 2026-10-29
- [[tray-is-the-daily-ui]]: the tray first; RDP plan phase order is suspect · permanent · 2026-10-26
- [[user-guide-kept-with-the-code]]: visible changes update docs/user in the same change · **superseded** · 2026-11-30
- [[user-guide-updated-per-release]]: guide, demo data and shots in one pass per release · permanent · 2026-12-05
- [[two-front-ends-trial]]: WinForms and WinUI side by side until one wins · **temporary** · 2026-10-25
- [[vscode-open-state-from-the-storage-lock]]: lock probe on state.vscdb · permanent · 2026-08-26
- [[wiki-before-memory]]: the wiki is the agent's main knowledge, memory the inbox · permanent · 2026-12-14
- [[wezterm-is-the-default-ssh-client]]: WezTerm SSH domains, WT as an option · permanent · 2026-10-29
- [[window-positions-restored-by-hand]]: manual restore · **revisit** · 2026-11-26
- [[winforms-left-behind-for-now]]: WinForms not updated for activities; ended by `cdf4c9d` · **superseded** · 2026-12-24

## Solutions
- [[opening-a-tab-in-the-running-wezterm]]: explicit WEZTERM_UNIX_SOCKET · 4 attempts
- [[detecting-open-vscode-workspaces]]: workspace.json + lock probe · 4 attempts
- [[stopping-browser-pwas]]: WM_CLOSE by window AUMID · 3 attempts
- [[keeping-the-rdp-plus-export-script-out-of-git]]: git-ignored, but still in pushed history · 3 attempts · partly resolved
- [[navigationview-invoke-bounce]]: de-dup, no IsEnabled toggling · 3 attempts
- [[network-changes-windows-does-not-report]]: events + Refresh/F5 + polling + background logger · 4 attempts · partly resolved
- [[column-filters-in-the-header-row]]: toolbar drop-downs, XAML funnels, generic funnel placed on Loaded · 3 attempts
- [[taking-screenshots-in-a-clean-windows]]: Sandbox, VM pressing Enter, VM pressing Tab; UIA gotchas · 3 attempts
- [[detecting-a-failed-rdp-connection]]: watch mstsc's windows · 2 attempts
- [[ping-blocked-but-the-host-is-reachable]]: check the TCP port you use, not ping; log the start-up state · 2 attempts
- [[grid-flicker-on-every-save]]: GridRows.Sync in place · 2 attempts
- [[launched-apps-miss-new-path-entries]]: WM_SETTINGCHANGE refresh, WinUI subclass · 2 attempts
- [[rdp-window-title-shows-a-guid]]: /title, then file named after the connection · 2 attempts
- [[full-screen-bar-shows-the-address-not-the-title]]: `<computer>.localhost` through a tunnel; TERMSRV without the port · 2 attempts · partly resolved
- [[zooming-a-session-window-in-place]]: wait until mstsc settles, set place and size, check · 2 attempts
- [[mstsc-unknown-connection-warning]]: sign the .rdp files · 1 attempt
- [[published-winui-app-crashes-at-startup]]: copy the .pri on publish · 1 attempt
- [[slimming-the-winui-publish]]: no metapackage, fewer languages, single-file · 1 attempt
- [[vscode-exits-when-launched-from-vscode]]: drop ELECTRON_RUN_AS_NODE · 1 attempt

## Features
- [[actions]]: applications, scripts, built-ins; start/stop/restart, run as admin · done
- [[activity-log]]: typed entries, type and Problems filter, Copy, Export, Clear · done
- [[activities]]: one click for a set of items · done
- [[browser-integration]]: Brave profiles, URLs as actions · planned
- [[configuration-live-reload]]: edits to the config file show up live · done
- [[grid-search-and-filters]]: search every column, funnel filters on headers · done
- [[host-checks]]: chips green while a host answers; by ping, TCP port or HTTP(S) · done
- [[network-requirements]]: items need a network; ask before launching without it · done
- [[network-status]]: chips, Networks tab, details, Connect, connection log · done
- [[output-capture]]: an app's output in the log or a live window, elevated too · done
- [[rdp-sessions]]: RDP+ replacement, CLI, connect window; per-monitor size variants, window zoom · done
- [[ssh-hosts]]: ~/.ssh/config tab, WezTerm connect, Copy key (ssh-copy-id) · done
- [[ssh-tunnels]]: RDP sessions, SSH hosts and networks through an SSH host · done
- [[start-at-logon]]: Run key, tray only by default · done
- [[start-page-and-favorites]]: pins, tiles, ordering · done
- [[tab-rail]]: default tab order; move and hide tabs · done
- [[tray]]: orange rocket, favorites menu, single instance · done
- [[user-guide]]: docs/user, Contoso demo data, scripted screenshots · done (tray picture, GIF open)
- [[vscode-workspaces]]: recent workspaces, open state, launch/focus · done
- [[window-positions-per-monitor-setup]]: record/restore per monitor setup · done (untested on laptop)

## Components
- [[app-controller]]: is it running, start, stop, elevate
- [[configuration-store]]: file contents, location, `ConfigurationSession`, migrations, safety
- [[core-library]]: the UI-free library and its types
- [[rdp-launcher]]: the RDP launch pipeline step by step
- [[restartapps-ps1-prototype]]: the January 2026 PowerShell v1
- [[screenshot-tooling]]: tools/docs, shot list, Hyper-V screenshot VM, UIA capture
- [[winforms-app]]: the Krypton app; fewer screens, same Core logic
- [[winui-app]]: the daily app; structure, build, lessons

## Concepts
- [[credential-manager-termsrv]]: generic vs TERMSRV/ credentials
- [[launch-item]]: the kinds of things the launcher starts
- [[monitor-setup]]: docks, monitors, how a setup is keyed
- [[mstsc]]: the Remote Desktop client's quirks
- [[pwa-aumid]]: identifying PWA windows
- [[remote-desktop-plus]]: what is being replaced
- [[todo-list]]: the user's list and its open items
- [[wezterm]]: SSH domains and sockets
- [[windows-app-sdk]]: WinUI 3 and its pitfalls

## Sources
- [[git-history-16b301f-to-cd0a0e7]]: 53 commits in 5 phases · ingested 2026-11-26
- [[specs-and-plans]]: 4 specs, 2 plans, todo.md · ingested 2026-11-26
- [[project-memory-and-dev-docs]]: docs/memory, docs/development, README (partly) · ingested 2026-11-26
- [[uncommitted-work-2026-11-26]]: host checks, script actions, run as admin · ingested 2026-11-26
- [[commit-c237dae-fictional-names]]: employer-specific names replaced with fictional ones · ingested 2026-11-28
- [[commits-d6fecd6-to-61e4e91]]: networks, network logging, grid filters, wiki · ingested 2026-11-30
- [[commits-c0e9ba8-to-025e886]]: user guide and screenshot VM, four fixes they found · ingested 2026-12-03
- [[commits-c373334-to-4c5fb27]]: copy menus, tab rail, ssh-copy-id; log types, host check methods · ingested 2026-12-08
- [[commit-9f01db1-and-uncommitted-2026-12-14]]: guide per release; wiki before memory, Publish-App, RDP zoom; all committed since · ingested 2026-12-14
- [[uncommitted-window-zoom-2026-12-17]]: window zoom waits for mstsc to settle and checks the result (committed since) · ingested 2026-12-17
- [[commits-007ea0f-to-f1b4eb5]]: SSH tunnels, Duplicate, tile Edit, zoom refinement, credential without the port · ingested 2026-12-24
- [[commit-cdf4c9d-core-owns-app-logic]]: configuration, RDP connect and network check into Core; tag v1.0.0 · ingested 2026-12-24
