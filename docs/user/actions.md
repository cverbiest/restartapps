# Actions

An **action** is something the launcher can run. It is one of these:

- **An application**: a program the launcher starts, stops and restarts.
- **A script**: an application whose command line runs PowerShell, `cmd` or Windows Script Host. It
  runs each time you click it and is never stopped.
- **A built-in action**: something the launcher does itself, such as moving every window to the main
  display.

![The Actions tab](images/actions.png)

Select one or more actions and use **Start**, **Stop** or **Restart**. Double-click one to start it.
**Status** shows whether each application is running.

## Adding an application

- **Drop** an `.exe`, a shortcut (`.lnk`) or a PowerShell script (`.ps1`) anywhere on the window. A
  shortcut becomes its target and arguments. A script runs with PowerShell 7 (`pwsh`) if it is
  installed, otherwise with Windows PowerShell. A file whose name is already an action is skipped.
- Or click **Add** and fill in the fields.

| Field | Meaning |
| --- | --- |
| Name | Shown everywhere; activities refer to the action by this name |
| Command line | The program and its arguments. Quote a path with spaces. `%VARIABLES%` are expanded |
| Stop by | **Process**: stop every process of that program, with its child processes. **Window**: close only the windows that match the AppUserModelID below (see [browser apps](#stopping-browser-apps)). **None**: never stop it |
| Window AppUserModelID | For **Stop by Window**: which windows to close. `*` and `?` are wildcards |
| Show output | For scripts and command-line programs: **not captured**, **in the activity log** (line by line, then the exit code) or **in an output window** (live, can be copied, stays open after the program ends) |
| Run as administrator | Asks through the Windows UAC prompt. If you cancel the prompt, that is logged |
| Disabled | Keeps the action in the file but hides it everywhere else |

**Edit** changes the selected action. **Delete** removes it, and also removes it from the activities
that use it.

> [!NOTE]
> Stopping by **Process** stops *every* copy of that program, including copies you started yourself.

## Built-in actions

| Built-in action | What it does |
| --- | --- |
| Move all windows to the main display | Moves every window on another monitor to the main one. Each window keeps its size, its place relative to the corner of the screen, and whether it is maximized. Handy after undocking |
| Record window positions | Remembers where the open windows are, for the monitors connected now. See [Settings](settings.md#window-positions) |
| Restore window positions | Puts the open windows back where they were recorded for these monitors |

Built-in actions are always listed and cannot be deleted. You can pin them or add them to an
activity. Windows of programs that run as administrator can only be moved when the launcher also
runs as administrator.

## Stopping browser apps

A web app installed from Chrome, Edge or Brave (a PWA, such as Outlook on the web) has no process of
its own. It is a window of the browser. Stopping it by process would close the whole browser, so
use **Stop by: Window** with the window's AppUserModelID instead:

```json
{
  "Name": "Outlook (web app)",
  "Commandline": "\"C:\\Program Files\\BraveSoftware\\Brave-Browser\\Application\\chrome_proxy.exe\" --profile-directory=\"Profile 1\" --app-id=faolnafnngnfdaknnbpnkhgohbobgegn",
  "StopMethod": "Window",
  "WindowAumid": "*_crx_faolngohbobgegn*"
}
```

The AppUserModelID does not contain the full `--app-id`. It has only its first 5 and last 10
characters, after `_crx_`. Put a `*` on both sides of that fragment, as above. The launcher asks
matching windows to close and never kills the browser. A window that is still open after three
seconds is logged and left alone.

## Scripts as actions

A script does its work and ends, so the launcher never considers it running. Each click runs it
again. Typical uses: a script that adds routes to a lab network, or one that resets a dev database.
Combine it with **Show output** to watch what it does, and with **Run as administrator** if it needs
to change the network. The example's *Add lab routes* is such a script. It is also the **Connect** of
the *Contoso lab* [host check](networks.md#host-checks).
