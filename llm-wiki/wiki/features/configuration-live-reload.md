---
type: feature
title: Live configuration reload
created: 2026-11-26
updated: 2026-11-26
status: done
sources: [aab0a3c, 8e5adfa, docs/development/architecture.md]
tags: [configuration]
---

# Live configuration reload

## What the user can do
Edit `devworkspacelauncher.json` by hand ("Edit config file" opens it) and the running launcher picks
up the change. With both front ends open, a save in one shows up in the other.

## How it works
`ConfigurationWatcher` (Core) reloads with a debounce, retrying while the writer still locks the
file, and raises the event on the UI thread. It ignores content equal to `LastKnownJson`, which the
app sets after its own save, so the app's own write doesn't come back as a reload. A load that fails
(a typo) keeps watching, and the app refuses to save until a load succeeds (`8e5adfa`).

## Related
[[configuration-store]], [[shared-configuration-in-appdata]], [[two-front-ends-trial]]

## Sources
- `aab0a3c`, `8e5adfa`
- `docs/development/architecture.md` ("Saving")
