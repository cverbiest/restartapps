# Keeping the user guide current

This is for whoever changes the launcher. The guide is plain Markdown that GitHub renders. Images are
made by a script.

The guide is updated when a release is made, not with each feature: go through what users can see
that changed since the last release, and update it in one pass.

## For each change in the release

1. **Find the page.** There is one page per tab or feature (see the table in [README.md](README.md)).
   A new tab or a large new feature gets its own page and a row in that table.
2. **Update the text.** Describe what the user sees and does, by the
   labels on the screen. Leave out how it works inside; that belongs in `docs/development` and the
   wiki.
3. **Update the example**, if the feature has settings: add them to
   [demo/devworkspacelauncher.json](demo/devworkspacelauncher.json) (or `demo/ssh_config`,
   `demo/vscode-workspaces.json`). The demo is what the screenshots show. `UserGuideSampleTests`
   checks that it loads and that every name in it resolves.
4. **Update the screenshots.** Add or change the shot in
   [tools/docs/screenshots.psd1](../../tools/docs/screenshots.psd1), then run:

   ```powershell
   ./tools/docs/Update-Screenshots.ps1                     # all of them
   ./tools/docs/Update-Screenshots.ps1 -Only rdp-sessions  # one or a few
   ./tools/docs/Update-Screenshots.ps1 -SkipPublish -KeepOpen -Only rdp-session-editor  # debug a shot
   ```

   Look at the new images before committing: `git diff --stat docs/user/images` shows which ones
   changed.

## How the screenshots are made

`Update-Screenshots.ps1` publishes the app, then runs it in a clean, throw-away Windows: the
**screenshot VM** when it exists, else **Windows Sandbox** (`-Target VM` or `-Target Sandbox` picks
one). Inside it, `tools/docs/sandbox/Invoke-Capture.ps1`:

1. installs the demo data: the configuration, `~/.ssh/config`, VS Code's workspace history (two of
   them marked open), and the `DevLauncher_*` credentials;
2. starts the launcher at a fixed window size, in light mode;
3. for each shot, opens the tab and goes through the steps with UI Automation, then saves the window
   as a PNG at 100% scaling.

A clean Windows is used so that nothing from your own PC ends up in a picture: not your workspaces,
SSH hosts, networks or log. Don't touch its window while it works. When done it is reset (unless
`-KeepOpen`); `out\capture.log` in `%LOCALAPPDATA%\DevWorkspaceLauncher-docs` says what happened.

- **The screenshot VM** is a Hyper-V VM made once with `tools/docs/vm/New-CaptureVM.ps1` from a
  Windows 11 ISO (the free Windows 11 Enterprise evaluation will do), installed unattended: about
  30 minutes and 25 GB. Name, folder and its local account are in `tools/docs/vm/capture-vm.psd1`.
  Every run starts from its *Clean* checkpoint, copies the app and the demo kit in with PowerShell
  Direct, runs the capture in its desktop session, copies the results out and goes back to the
  checkpoint. You need to be in *Hyper-V Administrators*. When the evaluation expires, build it again
  with `-Force`.
- **Windows Sandbox** needs Windows Pro or Enterprise with the *Windows Sandbox* feature on, and
  closes by itself.

What neither can show: the tray menu (a native menu outside the window), real connections
(RDP, SSH, VPN), and running applications other than Windows' own. Describe those in words, or take
a picture by hand with the demo data, crop it, and add it to `images/` with a note in
`screenshots.psd1` that it is made by hand.

## Screen recordings

A shot with `Record = $true` becomes an animated GIF: the frames are taken inside the VM or sandbox, and
`ffmpeg` (on the host: `winget install Gyan.FFmpeg`) turns them into a GIF. GitHub shows a GIF inline,
but not a video file from the repository, so recordings are GIFs.

Use a recording only when the movement explains something a still image cannot: a sequence of steps
that changes the screen, such as searching and filtering, or dragging tiles. Keep it under about 15
seconds and give each step time (`Wait`) to be seen. Keep the steps slow enough to follow: type
with `Slowly = $true`.

## Writing style

- Short sentences, the screen's own labels in **bold**, the reader as "you".
- Fictional names only: the Contoso example (`contoso.local`, `CONTOSO\alex`, `build01`, `rds01`,
  `demo01.example.com`). Never a real host, domain, user or company. This includes images.
- Every image has alt text that says what it shows.
- A page starts with what the feature is for, then the screenshot, then how to use it, then the
  details and the configuration file fields.
