# Developer Workspace Launcher: user guide

The Developer Workspace Launcher starts your working day with one click. It starts the applications,
VS Code workspaces, remote desktops and SSH sessions that belong to a piece of work. After a VPN
change or a new docking station, it restarts the tray apps that got stuck. It lives in the system
tray, next to the clock.

![The start page with favorites and network status](images/start-page.png)

The examples and screenshots in this guide use a fictional setup. Alex, a developer at Contoso,
works on a laptop. Alex uses a VPN, a lab network reached through a script, a build server over RDP
and SSH, and a few VS Code workspaces. That configuration is in [demo/](demo/), so you can copy
from it.

## Contents

| Page | What it covers |
| --- | --- |
| [Getting started](getting-started.md) | Running the launcher, the tray, starting at logon, where your settings are kept |
| [Start page and tray](start-page-and-tray.md) | Favorites: pinning, running, ordering; the tray menu |
| [Working with the lists](lists.md) | What every tab has in common: search, column filters, sorting, pins, multi-select |
| [Activities](activities.md) | One click for a whole piece of work |
| [Actions](actions.md) | Applications, scripts and built-in actions: start, stop, restart |
| [VS Code workspaces](vscode-workspaces.md) | Recent workspaces, which are open, open and close them |
| [RDP sessions](rdp-sessions.md) | Remote desktops with saved size and credentials; the `rdp` command line |
| [SSH hosts](ssh-hosts.md) | Hosts from `~/.ssh/config`, opened in WezTerm or Windows Terminal |
| [Networks](networks.md) | Network status, host checks, and items that need a network |
| [Settings](settings.md) | Start at logon, tab order, SSH client, window positions per monitor setup |
| [Configuration file](configuration.md) | Every field of `devworkspacelauncher.json` |

This guide is about the WinUI app (`DevWorkspaceLauncher.WinUI.exe`). The older WinForms app reads
the same configuration but has fewer features; see [The WinForms app](winforms-app.md).
