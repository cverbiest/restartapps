# Settings

![Settings](images/settings.png)

## Configuration file

**Edit config file** opens `devworkspacelauncher.json` in the editor Windows uses for `.json` files,
or Notepad. **Open folder** shows it in Explorer. See [Configuration file](configuration.md).

## Start at logon

- **Don't start**.
- **In the tray only**: the launcher waits in the notification area. Click the rocket to open the
  window.
- **With the window open**.

This sets the launcher's entry under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, for the
copy you set it from. If Windows would start another copy (an older folder, or the single `.exe`),
Settings says so and offers to start this copy instead.

## Tabs

The tabs on the left of the window, in their order. Untick a tab to hide it, and use the arrows to
move it. **Restore the default order** puts them back as they came. Right-clicking a tab in the
window also moves or hides it. The **Start** tab is always shown. The order is saved in the
configuration file as `NavigationOrder` and `HiddenPages`.

## SSH client

**Open SSH hosts in** chooses WezTerm or Windows Terminal. See [SSH hosts](ssh-hosts.md#which-terminal).

## Window positions

A laptop that moves between desks meets different monitors: the laptop screen alone, one or two
external monitors, the lid closed. Windows does not always put your windows back when the monitors
change. The launcher can do it for you:

1. Arrange your windows for the monitors you have now.
2. Click **Record current positions**. The launcher remembers where every window is, for this set
   of monitors.
3. After you dock or undock, click **Restore**. Windows that are open go back to where they were
   recorded for the monitors connected now. Windows that are not open are skipped.

Each set of monitors gets its own entry in the list; **Delete** removes one. Recording and restoring
are also in the tray menu, and as built-in actions you can pin or add to an activity. In the example,
*Docked at the office* restores the window positions after restarting Teams and the VPN client.

Window positions belong to this PC's monitors, so they are kept in `%LOCALAPPDATA%`, not in the
configuration file.
