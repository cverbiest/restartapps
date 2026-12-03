# Developer Workspace Launcher

A Windows launcher for a developer's working day. One click starts the applications, VS Code
workspaces, remote desktops and SSH sessions that belong to a piece of work. After a VPN change or a
docking-station reconnect, it restarts the tray apps that got stuck. It lives in the system tray.
(It started life as *RestartApps*.)

**[User guide](docs/user/README.md)**: how to use it, with screenshots and an example configuration.

![The start page](docs/user/images/start-page.png)

## What is in this repository

- **`src/DevWorkspaceLauncher.WinUI`**: the app, built with WinUI 3 (Windows App SDK). It has a start
  page with your favorites, a tray menu, and tabs for activities, actions, VS Code workspaces, RDP
  sessions, SSH hosts and networks.
- **`src/DevWorkspaceLauncher.WinForms`**: the older app, themed with the
  [Krypton Toolkit](https://github.com/Krypton-Suite/Standard-Toolkit). It reads the same
  configuration but is behind; see [The WinForms app](docs/user/winforms-app.md).
- **`src/DevWorkspaceLauncher.Core`**: everything both apps do, without UI.
- **`RestartApps.ps1`**: the original PowerShell prototype, kept for reference only. It reads only the
  original bare-array configuration layout.

How the code fits together: [docs/development](docs/development/README.md).

## Build and run

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download) on Windows. Nothing else: the
WinUI app's toolchain comes from its NuGet package.

```powershell
dotnet run --project src/DevWorkspaceLauncher.WinUI
dotnet run --project src/DevWorkspaceLauncher.WinForms
```

To produce a build to run day to day:

```powershell
dotnet publish src/DevWorkspaceLauncher.WinUI -c Release
```

It lands in `src\DevWorkspaceLauncher.WinUI\bin\Release\net10.0-windows10.0.26100.0\publish`. It is
unpackaged (run the `.exe` from that folder; there is no installer) and carries the Windows App SDK
runtime in the folder, so it needs only the .NET 10 desktop runtime. Copy the whole folder (about 100
files, 91 MB): the `.exe` is a small launcher, and the Windows App SDK DLLs, `Microsoft.UI.Xaml`,
`Assets` and the `.pri` file next to it are all loaded at startup. The project leaves out the parts
of the Windows App SDK the app does not use (AI, ML, Search, Widgets), and keeps WinUI's own strings
only in the languages listed in `PublishXamlLanguages` (en-us, en-GB); other languages fall back to
English. The `.pdb` files are only for debugging and may be left out.

For a single portable `.exe` instead of a folder:

```powershell
dotnet publish src/DevWorkspaceLauncher.WinUI -c Release -p:SingleFile=true
```

It lands in `publish-single` next to `publish`: one `DevWorkspaceLauncher.WinUI.exe` of about 90 MB
that runs on its own from any folder. On its first start it unpacks itself to
`%TEMP%\.net\DevWorkspaceLauncher.WinUI` (a few seconds); later starts reuse that copy and are about
as fast as the folder build. It still needs the .NET 10 desktop runtime.

The WinForms app publishes with `dotnet publish src/DevWorkspaceLauncher.WinForms -c Release` to
`src\DevWorkspaceLauncher.WinForms\bin\Release\net10.0-windows\publish`: framework-dependent and
ReadyToRun (precompiled, for a faster cold start), about 23 MB. Set
`<SelfContained>true</SelfContained>` in its project file to carry the .NET runtime along.

The PowerShell prototype:

```powershell
powershell -ExecutionPolicy Bypass -File .\RestartApps.ps1
```

## Tests

```powershell
dotnet test tests/DevWorkspaceLauncher.Core.Tests
```

Core is unit tested; the two UI layers are not.

## License

[MIT](LICENSE)
