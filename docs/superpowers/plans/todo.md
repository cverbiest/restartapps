# todo's

## startable items

These include
* rdp sessions **done**: RDP sessions page, one-click items on the rail, `rdp` command line
  * RDP sessions in the configuration file, credentials by reference to Windows Credential Manager **done**
  * Credentials button on the RDP sessions page (opens Credential Manager) **done**
  * Import of Remote Desktop Plus favorites (sessions and options, not profiles) **done**
  * `/title` and `/drives`, the options the RDP+ favorites use that were missing **done**
  * RDP session editor: Credential is a dropdown of the existing `DevLauncher_*` generic credentials,
    showing the username each logs in as; any other name can still be typed **done**
  * Connecting shows a small always-on-top window that closes once the session is up; on failure it
    shows why, with Retry and Close, plus a quick fix when there is one (missing credential: Open
    Credential Manager) **done**
    (at the top left of the primary monitor)
    * Also when mstsc shows its own "can't connect" error and keeps running (computer unreachable);
      Retry and Close also close that mstsc **done**
  * Avoid mstsc's "Caution: Unknown remote connection" dialog (April 2026 update; shown for every
    unsigned .rdp file, with every redirection unchecked) **done**
    * Sign the files: sign each generated .rdp file with a certificate the machine trusts (rdpsign,
      "trusted .rdp publishers" policy); tested: a trusted publisher skips the dialog **done**
      (`RdpSigningCertificate` in the configuration; setup steps in the README)
    * Clipboard shared by default (`redirectclipboard:i:1`) **done**
  * Windows key combinations always go to the session, windowed too (`keyboardhook:i:1`) **done**
    * Later: set up the certificate from the app (create it, show the thumbprint for the policy)
* folders: a folder as a launch item, opened with Obsidian (as a vault, e.g. `llm-wiki/`)
* profiles
* vscode workspaces

can be marked as favorite = on start page and tray **done** (pin on All items, Activities and RDP sessions)

## Start page

* buttons/icons to start items, **done** (a tile per favorite)
* order of the start items **done** (drag tiles, or right-click: move first / earlier / later / last,
  unpin; the tray menu follows the same order, a new pin goes last)
* some status info, e.g. current active networks : wired, wifi, vpn **done** (a chip per connected
  network under the heading: wired shows the network's name, Wi-Fi the SSID, VPN the connection's
  name; "no internet" when it has none; updates when Windows reports a change; Hyper-V switches left out)
  * Developer details: IP address on the chip; disconnected interfaces listed too, icon green when
    connected; click for a popup with all details (addresses, gateway, DNS, DHCP, MAC, speed, id) **done**
  * Give interfaces a display name, or hide them (saved per adapter id; hidden ones can be shown) **done**
  * All text can be copied: popup text selectable plus Copy all; right-click a chip to copy its IP
    address, name or details **done**
  * Details in a resizable window with a close button instead of a popup; Connect opens the right
    dialog (a Windows VPN's own connect dialog, the Wi-Fi list, else the Settings page); Windows VPN
    connections listed while disconnected too (from the phonebook) **done**
  * Link an interface to an action (the VPN client's app) as its Connect; interfaces with settings
    stay listed while their adapter is gone (VPN adapters only exist while connected); right-click a
    chip to connect; renaming or deleting the action updates the link **done**
  * Refresh button on the start page, for changes Windows does not report (a renamed adapter); F5
    refreshes the Start, Actions, Workspaces and SSH hosts tabs (SSH hosts got a Refresh button) **done**
  * Pseudo networks: host checks, a chip that is green while a host answers (ping, or a TCP port with
    `host:port`), with Connect running a linked action, such as a script that adds routes. Added with
    "Add host check..." on the start page; edited and deleted in their details window; checked again
    every 15 seconds and several times in the minute after Connect **done**
  * VS Code workspaces, RDP sessions and SSH hosts can need a network (Network on their toolbars, a
    Network column on their grids; a workspace on an SSH host needs the host's network unless it has
    its own). Launching one while that network is not there (from a tab, the start page, the tray or
    an activity) asks: connect with the network's "Connect with" action and wait for it, continue
    anyway, or cancel; without a connect action it says so, and continuing is always possible **done**
    * When the connect action is a script, wait for the script to end before launching (the network
      can answer before the script has set everything up) **done**
  * A Networks tab with a grid of every network (interfaces, Windows VPN connections, host checks):
    pin, connect, details, add host check, delete; the start page shows only the connected and the
    pinned networks (never the hidden ones), with a link to the tab **done**
  * Host checks: choose how to check - ping, a TCP port (presets such as SSH 22, RDP 3389) or an
    HTTP(S) URL where any response counts; stored as before (`host`, `host:port`, a URL). Ping failed
    on a routed network that SSH reached **done** (to try)
  * Log host check changes: adding, editing or deleting one is logged and re-checked at once, and the
    network state at start-up is logged as one line (a check reachable from the start never showed)
    **done** (to try)
![alt text](image.png)
## Launcher window

* Remember the main window's size and position (per computer); move it to the primary monitor when
  it is not on a connected one **done**
* An action that moves all windows to the main display: one of the built-in actions (see "Actions") **done**

* Don't list launchable items on the left (the rail); they belong on their own tabs **done**
* Add an "All items" tab **done**
* Add an Activities tab (activities were only on the rail) **done**
* All items: no visible difference between favorite and not; use colour **done** (orange pin)
* All items: apps are missing; a favorite app only starts the app, or brings it to the front when it
  is already running (it never kills) **done**
* Multi-select in every grid where it makes sense, used for: **done** (All items, Activities, Apps,
  Workspaces, RDP sessions)
  * delete **done**
  * add to activity **done**
* Quick search field on every grid **done** (also on the Activity log)
* Activity log: a type per entry (Network, Actions, Activities, Workspaces, RDP, SSH, Configuration,
  General) with a type filter, plus "Problems"; Clear; Export all or the entries shown (tab-separated,
  with dates); Copy always copies the entries shown **done** (to try)

## VS Code workspaces

* Rename the Workspaces tab to VS Code workspaces **done**
* The grid is not like the others **done** (intro line, coloured star, no per-row Launch button:
  double-click opens or focuses, as the other grids run their row)
* "develop" on Windows and on dev-host-01 look identical: show the host in the name **done**
  ("develop (dev-host-01)"; also in the activity editor)
* If possible a Last used column, and sorting by clicking a column header **done**
* Define new workspaces, for example by duplicating one: New, Edit and Duplicate on the tab **done** (to try)
* Keep the UX similar across tabs, differ only when relevant: sorting on every grid **done** (All items,
  Activities, Apps, VS Code workspaces, RDP sessions; the pin/star column sorts favorites first); every
  grid keeps its selection when it refreshes **done**

## SSH hosts

* A tab to edit the entries of `.ssh/config` **done** (SSH hosts tab: connect, add, edit, delete, pin,
  add to activity; the file stays the one list and keeps everything the tab does not edit; design in
  `docs/superpowers/specs/2026-10-29-ssh-hosts-design.md`)
* SSH hosts are launch items: All items, start page, tray, activities **done**
* Start them with WezTerm **done** (a tab in the host's `SSH:<alias>` domain in the running WezTerm, else a
  new WezTerm window; Windows Terminal stays a choice in Settings)

## Actions

* Rename apps to actions **done** (the Apps tab is now Actions; `"Apps"` in the file becomes `"Actions"`, converted once with a `.before-actions` backup)
* The current apps become the "Application" kind of action **done**
* Built-in actions, provided by the launcher itself; the first is "Move all windows to the main display" **done**
  (always listed; in the file only while pinned or used by an activity; what an activity can do with one
  depends on the action - this one has Run)
* A dropped PowerShell script (.ps1) becomes an action that runs it with pwsh (Windows PowerShell when
  pwsh is not installed); never stopped. Actions run by pwsh, powershell, cmd, wscript or cscript are
  never "running" (any terminal is the same process), so every click runs them **done**
* Run as administrator option on an application (UAC prompt) **done**
* Show output option on an application: not captured, in the activity log, or in an output window
  (non-modal, live, copyable); works elevated too, and the program's console still shows it and can
  ask for input **done**

## App definitions & profiles

* Split the app definitions and the app profile definitions — decided 2026-10-27: app profiles and
  workspace sessions become activities (see "Activities are the only group"); the Apps tab keeps only
  the app definitions **done**
* Allow dropping items on the app definitions **done** (dropping anywhere on the window adds the app)

## Activities are the only group

* Convert the app profiles and workspace sessions into activities with the same names, once, keeping a
  backup of the old file **done**
* An activity holds any item: apps (start / stop / restart), workspaces (open / close), RDP sessions
  (connect); stored so activities inside activities can come later **done**
* Activities tab: create, rename, delete; edit an activity's items and what it does with each **done**
* Apps tab: only the app definitions (add, edit, delete, drop exe/shortcut files); multi-select with
  Start / Stop / Restart instead of the Kill/Restart ticks and the Profile menu **done**
* Workspaces tab: the Session menu goes **done** (Open / Close act on the selected rows, no more ticks)
* Running "Develop workspaces" did not open the dev-host-01 workspace: when the launcher was started from
  inside VS Code, the `ELECTRON_RUN_AS_NODE` it inherited made Code.exe exit without opening anything
  **done** (no longer passed on to VS Code)
* Later: activities inside activities

## system tray
* System tray (WinUI): open launcher, Start with Windows (`/tray`),
  Exit. Closing the window hides it to the tray; the app runs as a single instance; problems while
  hidden show as a balloon **done**
* Use or create another icon: there are too many blue icons already **done** (orange rocket)
* Single-level menu: Open launcher, the favorites (= the start page items), Start with Windows and
  Exit **done**
* favorite items **done**
* Autorun at logon as an option, tray only by default **done** (Settings: Start at logon - don't
  start, in the tray only, with the window open; the tray's Start with Windows turns it on as tray
  only; Settings says when Windows starts another copy)

## profile managment

Profiles become activities (see "Activities are the only group"); these items then apply to activities.

* Tab page to edit profiles
* add/remove profiles
* add / update items on profile

# Monitor dependant size profile
probably already (partially) present

Partial: size presets exist (`RdpSizes`, built-in `fit68` and `full`) and a session can pick a monitor
(`Monitor`), but a preset is not yet chosen by which monitors are connected.

* On a high-res monitor fit68 keeps its size but zooms to 150%; make those sizes configurable
  **done** (a preset's `Variants`, by the target monitor's `MinWidth`/`MinHeight` in pixels; built-in
  fit68: 68%, zoom 100%, 150% from 3000 px wide; redefine `fit68` in `RdpSizes` to change it).
  In a window the zoom is mstsc's own window Zoom (system menu > Zoom), picked once the session is
  connected; the remote desktop is made smaller by the same factor so the zoomed window keeps its
  68% size (to try). User guide: at the next release.

* Window positions per monitor setup (laptop only, laptop + one or two 27", two 27" with the laptop
  closed): "Record current positions" stores where every open window is, once per set of connected
  monitors; Restore puts the open windows back for the monitors connected now (matched by program and
  title, then by program). In Settings (list, record, restore, delete), the tray, and as built-in
  actions to pin or use in an activity; restored by hand, not automatically **done** (to try on the laptop)

# WinForms app

* Update it to the new configuration: after app profiles and workspace sessions became activities it
  no longer sees them (accepted for now, 2026-10-27) **done** (to try, 2026-12-24): profile and session
  controls removed, activity buttons stay; loading, converting and saving the configuration, SSH
  tunnels for RDP and the network check now come from Core for both apps. User guide
  (`winforms-app.md`): at the next release

# Browser integration

start with what's feasible

* My default browser is Brave, I use multiple profiles
* add URL as Action item, a URL should be opened using a particular profile
* add "pin" as option to an URL
* if possible, add option to focus on exising / open new
* add dialog to pick from history / bookmarks
# User documentation

* User guide in `docs/user`, easy to update when features change, with a fictional sample
  configuration, screenshots, and a screen recording where it adds value: **started** 2026-11-30
  (a page per tab, Contoso demo data, screenshots taken in a clean Windows by
  `tools/docs/Update-Screenshots.ps1`: Windows Sandbox would not start on this PC, so a Hyper-V
  screenshot VM, `tools/docs/vm/New-CaptureVM.ps1`)
* Tray menu picture (the sandbox capture cannot open the native tray menu yet)
* Found while taking the screenshots, fixed: **done**
  * Toolbars cut off their last buttons in a narrow window; they wrap to a second line now
  * Edit activity dialog too narrow: the remove buttons were cut off
  * Edit RDP session showed an empty Credential box, and OK then saved the session without it
  * Opening Settings rewrote the start-at-logon entry ("No longer starts with Windows"), and removed
    another copy's entry; the outdated "sessions and profiles" text in Settings replaced
* Slim the top-level README down to an overview, now that the guide has its user content: **done**
  (WinForms-only content moved to `docs/user/winforms-app.md`; `docs/development` brought up to date)

# UX remarks (2026-12-04)

* Add a copy button where applicable **done** (to try): a Copy drop-down on every grid (a column of
  the selected rows, or Copy rows, tab-separated; also on right-click and Ctrl+C), and a copy button
  on the Activity log
  * The ask was really "duplicate an entry" (2026-12-13) **done** (to try): Duplicate button next to
    Edit on the RDP and SSH tabs; it opens the editor on a copy (" (copy)" / "-copy" name, every
    setting kept, not pinned) and adds it below the original. The SSH copy keeps the whole
    `~/.ssh/config` entry (Port, forwards …) and the network
* Make the CRUD buttons icon only with tooltips **done** (to try): Add/New/Add host check, Edit/Details,
  Delete on every grid
* When tabbing through a form, select the text on entry so typing replaces the value **done** (to try):
  every text field in every window and dialog; a click still places the cursor
* Add ssh-copy-id to SSH hosts **done** (to try): Copy key on the SSH hosts tab
* Activity bar **done** (to try)
  * Re-order: Start, Activities, VS Code (VS Code-like icon), RDP, SSH, Actions, All items, Log
    (Networks, not in the list, sits before All items)
  * Allow reordering and hiding items: right-click a tab, or Settings > Tabs
* Edit on the start page tile menu **done** (to try): opens the edit dialog of the item's own kind
  (activity, application, RDP session or SSH host); greyed out for built-in actions
* RDP over an SSH tunnel **done** (to try): an SSH tunnel field on the RDP session, and "Connect through
  SSH tunnel…" on the RDP tiles of the start page and on the RDP tab, with an SSH tunnel column there
  (offers the last used SSH host). Not yet: the `rdp`
  command line still connects directly
  * Via SSH tunnel on the connect window after a failed connection (retry through a picked host, or
    directly) **done** (to try)
  * On/off in Settings (SSH tunnels, on by default); off hides it all and connects directly, keeping
    the sessions' setting **done** (to try)
  * SSH hosts get an SSH tunnel too: ProxyJump in ~/.ssh/config, a field in the host editor (pick
    another host or type one) and an SSH tunnel column on the SSH hosts tab **done** (to try)
  * SSH tunnel as a mode of a network (Networks tab: SSH tunnel menu, Mode column): RDP sessions and
    SSH hosts that need the network go through its SSH host (RDP tunnel, `ssh -J`) and need that
    host's network instead; the network's own settings stay as they are; local again keeps the host
    **done** (to try)
  * VS Code workspaces on an SSH host follow the network's SSH tunnel mode, through a file of the
    launcher that ~/.ssh/config includes; also for git and terminals **done** (to try)
  * A workspace takes over the network of its SSH host: never worked, as VS Code writes `%2B` in the
    address **done** (to try)
  * SSH tunnels tab: the open tunnels, what uses them, and closing them (selected, or all left over)
    **done** (to try)
  * RDP window title shows the computer instead of 127.0.0.1 through a tunnel, and how it is reached
    (`(SSH tunnel via jump01)`, `(via <network>)`) **done** (to try)
  * Computer that cannot be reached through the tunnel: the connect window says so with ssh's reason,
    instead of mstsc's 0x904; a name the SSH host does not know is tried by the address this computer
    has for it **done** (to try)
