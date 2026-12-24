---
type: component
title: Configuration store, locator, migrations and watcher
created: 2026-11-26
updated: 2026-12-24
sources: [cdf4c9d, 8c88885, 8e5adfa, 8d7d829, 95b8b51, docs/development/README.md, docs/development/architecture.md]
tags: [configuration, core]
---

# Configuration store

**Where:** `ConfigurationLocator`, `AppConfigurationStore`, `Configuration.cs`, `ConfigurationSession`,
`ConfigurationWatcher`, `ActivityMigration`, `ActionMigration` in [[core-library]].

## One owner while an app runs
`ConfigurationSession` (`cdf4c9d`) holds the configuration for a running app, the same way in both
apps: `Open` loads, converts and starts watching; `Save` writes; `Changed` fires after a save and after
a reload. `Config` is a **new object after each reload**, so don't keep a reference to it. Before
`cdf4c9d` each app had its own version of this, and only WinUI converted.

## What's in the file (`devworkspacelauncher.json`)
`Actions` (formerly `Apps`), `Activities`, `Workspaces`, `RdpSessions`, `RdpSizes`, `SshHosts` (pins
only), `SshClient`, `VsCodeExecutable`, `RdpSigningCertificate`, network interface names and links,
host checks. Each launch item carries `Favorite` and `FavoriteOrder`. Enums are read
case-insensitively, and errors name the valid values.

**Not** in it: passwords ([[rdp-credentials-by-reference]]), SSH host definitions
([[ssh-config-is-the-one-list]]), the main window position and recorded window positions
(`%LOCALAPPDATA%`).

## Location
See [[shared-configuration-in-appdata]]. It belongs to one PC
([[configuration-belongs-to-one-pc]]).

## Migrations (each one-time, each keeping a copy)
1. `restartapps.json` → `%APPDATA%\DevWorkspaceLauncher\devworkspacelauncher.json` (`8c88885`).
2. Profiles and sessions → activities (`8d7d829`).
3. `Apps` → `Actions`, with `*.before-actions` (`95b8b51`).

## Safety
- No conversion without a copy of the file: when the copy fails, nothing is converted.
- Settings the reading version doesn't know are **dropped on save**. An older exe that saves the shared
  file erases newer settings, so release both apps from the same commit.
- No save until a load has succeeded ([[configuration-live-reload]], `8e5adfa`).
- The app's own write is not reloaded (`LastKnownJson`).

## Sources
- [[commit-cdf4c9d-core-owns-app-logic]]
- `8c88885`, `8e5adfa`, `8d7d829`, `95b8b51`, `43efc06`
- `docs/development/README.md`, `docs/development/architecture.md`
