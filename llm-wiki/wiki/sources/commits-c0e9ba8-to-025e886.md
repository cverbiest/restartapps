---
type: source
title: Commits c0e9ba8 and 025e886, the user guide and four fixes
created: 2026-12-03
updated: 2026-12-03
sources: [c0e9ba8, 025e886]
tags: [docs, user-guide, screenshots, winui]
---

# Commits c0e9ba8 and 025e886: the user guide and four fixes

Two commits on 2026-12-03 (`61e4e91..025e886`), the result of building the user guide. Taking its
screenshots in a clean Windows showed four bugs, fixed in the first commit.

## `c0e9ba8`: four fixes found while taking the screenshots
- **Toolbars wrap.** All six grid toolbars used a horizontal `StackPanel` and cut off their last
  buttons in a narrow window; even at 1400 pixels, Actions lost **Edit config file**. They now use
  the app's existing `WrapPanel` (the one behind the start page's network chips), with the count and
  the search box aligned to the top. See [[consistent-ux-across-tabs]].
- **Activity editor width.** A WinUI `ContentDialog` is at most 548 wide by default; the editor's
  rows didn't fit and the remove buttons were cut off. `ActivityEditor.cs` sets the dialog's
  `ContentDialogMaxWidth` resource to 720. See [[activities]].
- **RDP credential lost on edit.** The editable Credential ComboBox cleared the text set before it
  loaded, so the editor showed an empty box, and **OK** then saved the session *without* its
  credential. It now selects the matching item, or sets the text on `Loaded`. See [[rdp-sessions]].
- **Settings rewrote start at logon.** `RadioButtons` raises `SelectionChanged` on load, after the
  code set the index; the handler then re-registered the Run key on every visit ("No longer starts
  with Windows" in the log) and could remove another copy's registration. It now acts only when the
  choice differs from what is registered. See [[start-at-logon]].

Settings' text about the configuration file was also outdated ("activities, sessions and
profiles") and was replaced.

The three WinUI behaviours behind these are listed on [[windows-app-sdk]].

## `025e886`: the user guide and its tooling
- `docs/user/`: a page per tab or feature, a fictional Contoso demo configuration in `docs/user/demo/`
  and 14 screenshots. See [[user-guide]].
- `docs/user/MAINTAINING.md`: how to keep it current; the rule is in the parent `CLAUDE.md`
  ([[user-guide-kept-with-the-code]]).
- `tools/docs/`: `Update-Screenshots.ps1`, `screenshots.psd1`, the in-guest `Invoke-Capture.ps1` and
  the Hyper-V screenshot VM in `tools/docs/vm/`. See [[screenshot-tooling]] and
  [[taking-screenshots-in-a-clean-windows]].
- `UserGuideSampleTests` checks that the demo configuration loads and that every name in it resolves.
- `README.md` slimmed from 482 lines to an overview; its WinForms-only content moved to
  `docs/user/winforms-app.md`. `docs/development/README.md` and `architecture.md` were brought up
  to date, which resolves the contradictions listed on [[project-memory-and-dev-docs]].

## Pages created or updated
- created: [[user-guide]], [[screenshot-tooling]], [[taking-screenshots-in-a-clean-windows]],
  [[user-guide-kept-with-the-code]]
- updated: [[consistent-ux-across-tabs]], [[activities]], [[rdp-sessions]], [[start-at-logon]],
  [[windows-app-sdk]], [[todo-list]], [[project-memory-and-dev-docs]], [[winforms-app]],
  [[no-employer-specific-names]], [[core-library]], [[activities-are-the-only-group]],
  [[winforms-left-behind-for-now]], [[slimming-the-winui-publish]], [[overview]]

## Sources
- `c0e9ba8`, `025e886`
- `docs/user/MAINTAINING.md`, `docs/user/README.md`, `tools/docs/screenshots.psd1`, `CLAUDE.md`
- The Claude Code sessions of 2026-11-30 to 2026-12-03 that made the guide and the VM (summarized)
