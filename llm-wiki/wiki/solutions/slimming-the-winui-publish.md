---
type: solution
title: Slimming the WinUI publish folder and adding a single-file build
created: 2026-11-26
updated: 2026-12-03
attempts: 1
resolved: yes
sources: [30dc912, docs/development/README.md]
tags: [winui, publish, build]
---

# Slimming the WinUI publish

## Problem
The self-contained Windows App SDK publish was large: **334 files, 155 MB**.

## Attempts
One commit (`30dc912`), so no failed tries are recorded. The causes it found:
- Referencing the Windows App SDK **metapackage** brought in AI, ML, Search and Widgets components
  (onnxruntime, DirectML).
- WinUI's own strings were published in about 80 languages.

## What worked
- Reference only the WinUI and runtime packages of the Windows App SDK, not the metapackage.
- `PublishXamlLanguages` = en-us, en-GB.
- Result: **99 files, 91 MB**.
- New: `dotnet publish -c Release -p:SingleFile=true` builds one portable `.exe` (about 90 MB) in
  `publish-single`. It unpacks itself to `%TEMP%\.net` on first start.

## Gotchas
- `docs/development/README.md` still says "The publish folder is about 150 MB", which is out of date.
- With two builds (folder and single exe), Windows may start "another copy" at logon. Settings says
  so ([[start-at-logon]]).
- On one PC, the single exe is copied to `H:\` after publishing. That step lives in that machine's
  Claude memory ([[project-memory-lives-in-the-repo]]).

> [!note] Resolved 2026-12-03
> `docs/development/README.md` said "about 150 MB"; since `025e886` it says about 100 files and
> 91 MB, matching `30dc912`.

## Related
[[published-winui-app-crashes-at-startup]], [[windows-app-sdk]], [[winui-app]]

## Sources
- `30dc912`, `7517a05`
- `docs/development/README.md`
