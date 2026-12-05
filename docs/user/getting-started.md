# Getting started

## Running the launcher

The launcher needs Windows 10 or 11 and the [.NET 10 desktop runtime](https://dotnet.microsoft.com/download/dotnet/10.0).
It needs no installer. There are two forms:

- **A folder.** Run `DevWorkspaceLauncher.WinUI.exe` from it. Keep the whole folder together: the
  `.exe` needs the files next to it.
- **A single `.exe`.** Put it anywhere. The first start takes a few seconds longer, because it
  unpacks itself to `%TEMP%`.

To build either one yourself, see [Build and run](../../README.md#build-and-run).

## The window and the tray

The window has a navigation rail on the left with one tab per kind of item. **Start** shows your
favorites; the other tabs are lists. Right-click a tab to move or hide it, or arrange them all in
[Settings](settings.md#tabs). The most recent message shows in a bar above the page. The full
history is on the **Activity log** tab, whose copy button copies the lines shown.

![The Activities tab](images/activities.png)

Closing the window does not quit the launcher. It keeps running in the tray, as an orange rocket
icon. Click the icon to open the window again, or right-click it for your favorites. **Exit** in that
menu really quits. Starting the launcher a second time brings up the copy that is already running.

While only the tray icon shows, a failure (an application that does not start, say) appears as a
notification, so it does not go unnoticed.

## Starting at logon

In **Settings**, **Start at logon** has three choices: don't start, start in the tray only, or start
with the window open. **Start with Windows** in the tray menu turns on the tray-only choice. See
[Settings](settings.md#start-at-logon).

## Where your settings are kept

Everything you set up is saved in one file:

```text
%APPDATA%\DevWorkspaceLauncher\devworkspacelauncher.json
```

Every copy of the launcher on this PC uses this file. **Edit config file** (on several tabs and in
Settings) opens it in your editor. When you save it, the launcher reloads it within a second. If the
file has a mistake, the launcher logs it, keeps the last good settings and does not overwrite the
file until it loads again.

A `devworkspacelauncher.json` next to the `.exe` takes precedence. That gives you a portable copy,
or a test copy with its own configuration.

Some things are deliberately not in that file:

- SSH hosts come from your own `~/.ssh/config` (see [SSH hosts](ssh-hosts.md)).
- Passwords stay in Windows Credential Manager (see [RDP sessions](rdp-sessions.md#credentials)).
- Window positions belong to this PC's monitors, so they are kept in `%LOCALAPPDATA%`.

The [configuration reference](configuration.md) lists every field. [demo/devworkspacelauncher.json](demo/devworkspacelauncher.json)
is a complete example.

## Coming from RestartApps

The launcher used to be called *RestartApps*. On its first start, if there is no configuration yet,
it copies a `restartapps.json` found next to the `.exe` or in the current folder. Older layouts
are converted once, keeping a copy of the old file; see [Older layouts](configuration.md#older-layouts).
