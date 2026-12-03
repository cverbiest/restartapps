# Configuration file

Everything you set up in the launcher is saved in one JSON file:

```text
%APPDATA%\DevWorkspaceLauncher\devworkspacelauncher.json
```

You rarely need to edit it by hand. It helps for bulk changes, for copying a setup, and for the few
settings that have no screen of their own. **Edit config file** opens it. When you save, the launcher
reloads within a second. Comments (`//`) and trailing commas are allowed. If the file has a mistake,
the launcher logs it, keeps the last good settings, and does not save over your file until it loads
again.

A `devworkspacelauncher.json` next to the launcher's `.exe` takes precedence, for a portable copy.

[demo/devworkspacelauncher.json](demo/devworkspacelauncher.json) is a complete example: the fictional
setup used for this guide's screenshots.

## Sections

| Section | What it holds | Described in |
| --- | --- | --- |
| `Actions` | Applications, scripts, and the built-in actions you pinned or use | [Actions](actions.md) |
| `Activities` | Your activities and what each does with its items | [Activities](activities.md#in-the-configuration-file) |
| `Workspaces` | Starred VS Code workspaces | [VS Code workspaces](vscode-workspaces.md#in-the-configuration-file) |
| `RdpSessions` | Remote desktop sessions | [RDP sessions](rdp-sessions.md) |
| `RdpSizes` | Your own RDP size presets | [RDP sessions](rdp-sessions.md#sizes) |
| `SshHosts` | Pins and networks of SSH hosts (the hosts are in `~/.ssh/config`) | [SSH hosts](ssh-hosts.md#in-the-configuration-file) |
| `NetworkInterfaces` | Names, pins, Connect actions, and host checks | [Networks](networks.md#in-the-configuration-file) |

Settings that apply to the whole file:

| Setting | Meaning |
| --- | --- |
| `SshClient` | `WezTerm` (default) or `WindowsTerminal` |
| `VsCodeExecutable` | Full path of `Code.exe`, if VS Code is not installed in the usual place |
| `RdpSigningCertificate` | Thumbprint of the certificate that signs RDP connection files; see [RDP sessions](rdp-sessions.md#without-the-unknown-publisher-warning) |

Names of kinds, verbs and modes (`"Kind": "application"`, `"Action": "stop"`) are not case-sensitive.

## Action fields

| Field | Meaning |
| --- | --- |
| `Kind` | `Application` (default) or `BuiltIn` |
| `Name` | Shown everywhere; activities refer to the action by it |
| `Commandline` | Application: the program and its arguments; `%VARIABLES%` are expanded |
| `BuiltIn` | Built-in action: `MoveWindowsToMainDisplay`, `RecordWindowPositions` or `RestoreWindowPositions` |
| `StopMethod` | `Process` (default), `Window` or `None` |
| `WindowAumid` | For `Window`: the AppUserModelID of the windows to close, with `*` and `?` |
| `RunAsAdministrator` | `true`: start through the UAC prompt |
| `Output` | `None` (default), `Log` or `Window` |
| `Disabled` | `true`: kept in the file, ignored everywhere else |
| `Favorite`, `FavoriteOrder` | Pinned, and its place on the start page and in the tray |

`Kill` and `Restart` are left over from RestartApps: the default ticks of the WinForms app's Kill
and Restart columns. Activities replace them in the WinUI app.

## RDP session fields

| Field | Meaning |
| --- | --- |
| `Name`, `Host` | Its name, and `host` or `host:port` |
| `Credential` | The generic credential in Windows Credential Manager |
| `Username`, `Domain` | Optional overrides of the credential's |
| `Size` | A size preset: `fit68`, `full` or one of your `RdpSizes` |
| `Mode`, `Fit`, `Width`, `Height`, `Monitor`, `Zoom` | Size settings directly on the session; see [Sizes](rdp-sessions.md#sizes) |
| `Admin` | `true`: connect to the console session |
| `RdpFile` | An `.rdp` file whose settings the launcher starts from |
| `Options` | Raw `.rdp` settings, such as `"audiomode:i:2"` |
| `Title` | Window title; `%s` is the computer, `%u` the user |
| `Drives` | Local drives to share: `*`, or a list such as `c:,fixed,-d:` |
| `Network` | The network it needs, by id |
| `Favorite`, `FavoriteOrder` | Pinned, and its place |

## Older layouts

Files from before the rename to *Developer Workspace Launcher* are still read. The WinUI app converts them once, and
keeps a copy of the file as it was next to it, with the date in its name:

- `Apps` instead of `Actions`, or a bare list of applications, becomes `Actions` (copy:
  `*.before-actions`).
- App profiles (`Profiles`) and workspace sessions (`WorkspaceProfiles`) become activities (copy:
  `*.before-activities`).
