# Architecture

## Core holds the behaviour, the apps hold the UI

Everything the launcher *does* lives in `DevWorkspaceLauncher.Core`. The apps arrange controls,
collect choices from the person using them, and call Core. Logic that leaks into a front end is a
bug waiting to happen: it is untested, and the other front end does not get it.

A new feature therefore goes into Core first, with tests, and then into the WinUI app. The WinForms
app has fewer screens: applications, VS Code workspaces and activity buttons. What it does offer goes
through the same Core code, so both apps behave alike on the same configuration file.

| Core type | Responsibility |
| --- | --- |
| `AppIdentity` | The app's names and configuration file names. |
| `ConfigurationLocator`, `AppConfigurationStore` | Which configuration file to use; loading, migrating, saving. |
| `ConfigurationFile` and the types in `Configuration.cs`, `Actions.cs`, `Activities.cs`, `RdpConfiguration.cs` | The configuration file's model. Enums are read with `CaseInsensitiveEnumConverter<T>`, whose error names the valid values. |
| `ActionMigration`, `ActivityMigration` | One-time conversions of older layouts: `Apps` to `Actions`; profiles and workspace sessions to activities. |
| `ConfigurationSession` | The configuration as a running app holds it: load, convert older layouts after keeping a copy, save, refuse to save what never loaded, reload. Both apps use it. |
| `ConfigurationWatcher` | Debounced, retrying reload of the configuration file, raised on the UI thread. Ignores content equal to `LastKnownJson`. |
| `BuiltInActions`, `BuiltInActionRunner` | The built-in actions: which exist, which are kept in the file, running them. |
| `AppController` | Is an application running; stop it (by process or by window AUMID); start it, elevated or with captured output. |
| `CapturedOutput`, `OutputTail` | Running a command line through a wrapper that copies its output to a file, so output can be shown even for an elevated process. |
| `DroppedApps` | Turning dropped `.exe`, `.lnk` and `.ps1` files into actions. |
| `ActivityPlanner`, `ActivityRunner`, `ActivityOperations` | Planning and running activities; keeping them in step when items are renamed or deleted. See below. |
| `FavoriteOrdering` | The order of pinned items on the start page and in the tray. |
| `ConfigFileOpener` | Edit config file: the `.json` association, falling back to Notepad. |
| `WorkspaceAddress`, `WorkspacePlace`, `WorkspaceOperations` | New, Duplicate and Edit of a workspace: its URI taken apart into place and path, and written back as VS Code spells it, since the URI is its identity. An untouched address is kept as is. |
| `VsCodeUri`, `VsCodeWorkspaces`, `VsCodeLauncher`, `VsCodeWindows`, `WorkspaceRows`, `WorkspaceController` | VS Code workspace discovery, the open-state probe, launching (batched, 400 ms apart), window matching (closing needs exactly one match), rows. |
| `RdpCommandLine`, `RdpResolver`, `RdpPresets` | The `rdp` switches; merging preset, session and command line into one `RdpSettings`. |
| `RdpLayout`, `RdpFileWriter`, `Displays` | Window size and position on a monitor; the generated `.rdp` text; the real monitors. |
| `RdpLauncher`, `CredentialStore`, `RdpCommand` | Starting mstsc with a temporary `TERMSRV/` credential; signing the file; the headless `rdp` command line. |
| `RdpConnection` | One saved session being connected: picks and opens its SSH tunnel, starts mstsc, waits for the session; retry, also through another SSH host or directly. |
| `SshTunnel`, `RdpProbe` | The `ssh -L` process behind a session; checks that Remote Desktop answers behind it before mstsc starts, and retries by address when the SSH host does not know the name. |
| `ActiveTunnels`, `SshCommand` | The SSH tunnels tab: the open tunnels, read from the running ssh processes (`-L` forwards and `-W` jumps, also those of other programs and of an earlier launcher), and ending them. |
| `SshTunnelConfig` | `~/.ssh/devworkspacelauncher.conf`, included by `~/.ssh/config`: a ProxyJump for each SSH host whose network is in SSH tunnel mode, so VS Code and other programs follow it. |
| `RdpPlusImport` | Importing Remote Desktop Plus favorites from a listing. |
| `SshConfigDocument`, `SshConfigStore`, `SshHost`, `SshLauncher` | `~/.ssh/config` read and edited line by line; connecting in WezTerm or Windows Terminal. |
| `NetworkInterfaces`, `NetworkClassifier`, `NetworkChanges` | Reading the network interfaces and Windows VPN connections; describing what changed between two readings. |
| `HostChecks`, `NetworkRequirements` | Host checks (a host that answers stands in for a network); which network an item needs and whether it is there. |
| `NetworkGate` | Checks the networks a launch needs and has the app ask about each missing one. |
| `StartupRegistration` | Start at logon, through the `Run` registry key. |
| `WindowMover`, `WindowLayoutStore`, `WindowMatcher`, `WindowPlacementStore` | Moving windows to the main display; recording and restoring window positions per monitor setup; the main window's own position. |
| `WindowFinder`, `ShortcutResolver`, `CommandLineParser`, `UserEnvironment` (`Native.cs`) | Win32 helpers. |

## How the WinUI app wires Core

- `App.State` (`AppState`) is the one shared object: the `ConfigurationSession`, the log, the busy flag, the SSH hosts, and the runs that pages, the start
  page and the tray all trigger (`RunAction`, `RunActivityAsync`, `ConnectRdp`, `ConnectSsh`, ...).
  Pages subscribe to its events (`ConfigurationChanged`, `WorkspacesChanged`, `WindowActivated`,
  `BusyChanged`, `MessageLogged`) and unsubscribe when navigated away from. `ConfigurationChanged`
  fires both after a reload from disk and after `AppState.Save`, because the watcher ignores the
  app's own write.
- Pages are plain code-behind with small `INotifyPropertyChanged` row wrappers (`ActionItem`,
  `WorkspaceItem`, `RdpSessionItem`, `SshHostItem`, `NetworkRow`, `LaunchItem`) around Core's types.
  Lists are `ListView`s with a header `Grid` whose column widths match the item template. `GridRows.Sync`
  updates rows in place, so a save does not make the grid flicker. `ColumnSort` and `ColumnFilters`
  give every grid sorting and funnel filters on its headers; `ItemActions` holds what the grids
  share (search, pin, delete, add to activity, the row count).
- `MainWindow` holds the `NavigationView` rail, which lists only tabs. When rail items ran things
  (before activities were the only group), two traps were found the hard way. NavigationView can
  bounce an invocation of a non-selecting item: it re-invokes the previous page, then the item. And
  toggling `IsEnabled` on such an item while it runs turned that bounce into an endless loop. So busy
  is shown with a progress bar, and `AppState.RunBusyAsync` refuses overlapping runs. Keep that in
  mind if a rail item ever runs something again.
- `TrayIcon` and `TrayMenu` are the tray icon and its native menu; `App` keeps the app to one instance
  (`AppInstance.FindOrRegisterForKey`) and starts in the tray with `/tray`.
- `NetworkStatus`, `NetworkDetailsWindow`, `NetworkMenu`, `NetworkPromptWindow` (the question for `NetworkGate`)
  and `NetworkLogger` are the network chips, the details window, the Network toolbar menu, the
  "network needed" question, and the connection log.
- `OutputFollower` and `OutputWindow` show captured output; `RdpConnectWindow` shows an
  `RdpConnection`'s progress and why it failed.
- `WindowMessageHook` subclasses the window to see `WM_SETTINGCHANGE`, which WinUI does not surface,
  for `UserEnvironment.Refresh`.
- The latest log line shows in an `InfoBar`; the Activity log page shows them all.

## Conventions

- **Logging.** Core never owns a log view. Operations that report progress take an
  `Action<string> log` and call it with complete, human-readable lines; the app routes it to its log
  (adding the timestamp). Message texts are part of the behaviour. A line starting with `Failed`,
  `Error` or `Could not` raises a tray warning while the window is hidden, so retried readings must
  not use that wording.
- **Async.** Operations that wait (closing windows, the pause between stop and start, a network
  coming up) are `async Task`. The app awaits them on the UI thread and shows busy meanwhile.
- **Saving.** Core changes the in-memory `ConfigurationFile`; the app decides when to call
  `ConfigurationSession.Save`, which also sets its watcher's `LastKnownJson` to the JSON written, so
  the app's own save does not come back as a reload. Another process saving the same file
  does reload. After a load fails (a typo in the file), the session refuses to save until a load
  succeeds, so it never overwrites the user's file with stale settings.
- **Names in other lists.** Activities and networks refer to actions, sessions and hosts by name.
  `ActivityOperations` renames and removes those references when an item is renamed or deleted.

## Activities

An activity run is split in two so the rules can be tested without starting anything:

- `ActivityPlanner.Plan(activity, config, isRunning, sshAliases)` is pure. It resolves each item
  (actions and RDP sessions by name, SSH hosts by alias, case-insensitive; workspaces by URI, with
  name and window title from the preferred list when present), applies the rules (Start only when
  not running, `StopMethod: None` cannot be stopped, unknown or disabled items skipped, a verb the
  action does not have skipped) and returns ordered `ActivityStep`s plus `Notes` to log.
  Order: stops, closes, a wait (only if something was stopped), starts, opens, RDP connections, SSH
  connections, built-in actions. Built-in actions come last so that moving windows also moves the
  ones the activity opened.
- `ActivityRunner.RunAsync` plans with `AppController.IsRunning`, logs the notes and carries the
  steps out. Workspace opens go in one `OpenAsync` batch so VS Code gets its pause between windows.
  Before running, the app calls `ActivityRunner.CheckNetworksAsync`, which asks once per missing
  network (`NetworkRequirements`, `NetworkGate`). Without a `connectRdp` callback it connects RDP
  sessions itself, through `RdpConnection`.

## RDP sessions

Design: `docs/superpowers/specs/2026-10-26-rdp-launcher-first-slice-design.md`. The launcher never
reimplements RDP: it resolves settings (built-in or file preset, then session, then command line;
last wins), writes an explicit `.rdp` file named after the connection in a new folder under `%TEMP%`
(so mstsc's title bar shows the name), signs it with `rdpsign` when `RdpSigningCertificate` is set,
and starts `mstsc.exe` on it. A session names a *generic* credential in Windows Credential Manager. At
launch, its username and password are copied into a `TERMSRV/<host>` credential persisted for the
logon session only, and removed when that mstsc exits. An existing `TERMSRV/<host>` entry is never
touched. The configuration file never holds a password.

`DevWorkspaceLauncher.WinUI.exe rdp <switches>` runs without a window and exits with an RDP+-style
exit code (0, 1, 2, 30, 87). Only the WinUI app has an RDP tab; the WinForms app
connects sessions that are part of an activity, and stays running without a window after it is closed
until they end, to close their SSH tunnel and remove their temporary credential.
