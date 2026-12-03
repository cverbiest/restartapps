# RDP sessions

The **RDP sessions** tab keeps your remote desktops. Each one has a saved window size and monitor and
logs on automatically. Connect with a double-click, a start-page tile, the tray menu, an activity or
the [command line](#command-line).

![The RDP sessions tab](images/rdp-sessions.png)

- **Connect** (or double-click) opens the selected sessions.
- **Add**, **Edit** and **Delete** manage them. Deleting a session also removes it from activities.
- **Credentials** opens Windows Credential Manager.
- **Import RDP+** reads favorites exported from Remote Desktop Plus.
- **Network** sets the network a session needs. See [Networks](networks.md#items-that-need-a-network).

![Editing an RDP session](images/rdp-session-editor.png)

| Field | Meaning |
| --- | --- |
| Name | Shown in the list, on tiles and in the tray menu |
| Computer | `host` or `host:port` |
| Credential | The Credential Manager entry with the user name and password. See [Credentials](#credentials) |
| Username | Optional: overrides the credential's user name |
| Size | A size preset, see [Sizes](#sizes) |
| Monitor | Which monitor to open on (1, 2, ...). Empty means the main one |
| Window title | Optional. `%s` is the computer and `%u` the user |

While it connects, a small window shows the progress. If the connection fails, that window says why
and offers **Retry**, plus a quick fix where there is one (for a missing credential, it opens
Credential Manager).

The Windows key always goes to the remote session, also in a window. So do Win+R, Alt+Tab and the
other Windows shortcuts. The clipboard is shared.

## Credentials

The launcher never stores passwords. A session names a **generic credential** in Windows Credential
Manager, and the launcher reads it when connecting. The Credential field lists every credential whose
name starts with `DevLauncher_`, with its user name. To add one:

1. Click **Credentials** (or open *Credential Manager* > *Windows Credentials*).
2. **Add a generic credential**, with an internet or network address such as `DevLauncher_contoso-admin`,
   your user name (`CONTOSO\alex`) and password.
3. Pick it in the session's Credential field.

The launcher passes the password to Remote Desktop only for the moment of connecting. It never reads
or changes the passwords that Remote Desktop itself saves ("Remember me").

## Sizes

| Size | Window |
| --- | --- |
| `fit68` | A window of 68% of the screen, zoomed to 150% |
| `full` | Full screen, also what a session without a size gets |
| *your own* | Defined in the configuration file, see below |

Your own sizes go in `RdpSizes`. The example adds `half`:

```json
"RdpSizes": [ { "Name": "half", "Mode": "Fit", "Fit": 50 } ]
```

| Field | Meaning |
| --- | --- |
| `Mode` | `FullScreen`; `Max` (a window filling the screen); `Fit` (a window scaled to the screen); `Size` (an exact size) |
| `Fit` | For `Fit`: up to 100 is a percentage of the screen; above 100 is a margin in pixels on each side |
| `Width`, `Height` | For `Size`: the inside of the window, in pixels |
| `Monitor` | 1, 2, ...; empty means the main monitor |
| `Zoom` | The remote desktop's scaling, in percent |

## Without the "unknown publisher" warning

Since the April 2026 Windows update, Remote Desktop warns about every connection file that is not
signed. It also turns off the clipboard and drive sharing until you tick them again. The launcher
can sign the files it makes with a certificate that Windows trusts. You set this up once per PC:

1. Create a code-signing certificate in your user store:

   ```powershell
   New-SelfSignedCertificate -Subject "CN=Developer Workspace Launcher" -Type CodeSigningCert `
       -CertStoreLocation Cert:\CurrentUser\My -KeyExportPolicy NonExportable -NotAfter (Get-Date).AddYears(5)
   ```

2. Make Windows trust it. Export its public part (`Export-Certificate`) and import that into
   `Cert:\LocalMachine\Root`, as administrator. A certificate from a company CA that your PC already
   trusts needs nothing here.
3. Add its thumbprint to the policy *Specify SHA1 thumbprints of certificates representing trusted
   .rdp publishers*. That is a group policy, or the value `TrustedCertThumbprints` under
   `HKLM\Software\Policies\Microsoft\Windows NT\Terminal Services` (as administrator).
4. Put the thumbprint in the configuration file: `"RdpSigningCertificate": "<thumbprint>"`.

If signing fails, the reason is logged and the session still connects, with the warning.

## Command line

The same `.exe` connects without opening its window:

```powershell
DevWorkspaceLauncher.WinUI.exe rdp /session:"Build server"
DevWorkspaceLauncher.WinUI.exe rdp /v:rds01.contoso.local /cred:DevLauncher_contoso-alex /max /mon:2
DevWorkspaceLauncher.WinUI.exe rdp base.rdp /session:"Build server" /drives
```

| Switch | Meaning |
| --- | --- |
| `/session:<name>` | A saved session. Other switches override its settings |
| `/v:<host[:port]>` | The computer |
| `/cred:<name>` (or `/i:`) | The credential in Credential Manager |
| `/u:<user>`, `/domain:<domain>` | Override the user name and domain |
| `/size:<preset>` | A size preset |
| `/f`, `/max`, `/fit[:<n>]`, `/w:<px> /h:<px>` | Full screen, maximized window, fitted window (default 90%), exact size |
| `/mon:<n>`, `/zoom:<percent>` | Monitor and zoom |
| `/admin` | Connect to the console session |
| `/title:<text>` | The window title (`%s` computer, `%u` user) |
| `/drives[:<list>]` | Share local drives: all, or a list such as `c:,fixed,-d:` |
| `/o:<key:type:value,...>` | Raw `.rdp` settings; `\,` is a literal comma |
| `/wait` | Wait until the session ends |
| `<file>.rdp` | First argument: an `.rdp` file to start from |

It exits with the same codes as Remote Desktop Plus: 0 when connected, 1 for an error, 2 when the
`.rdp` file is not found, 30 when the session is not found, 87 for invalid switches.
