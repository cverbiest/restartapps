# Activities

An **activity** is one click for a piece of work. It can start, stop or restart applications, run
built-in actions, open or close VS Code workspaces, and connect RDP sessions and SSH hosts, all at
once. Anything an activity does not list is left alone.

![The Activities tab](images/activities.png)

Some activities from the example:

| Activity | What it does |
| --- | --- |
| *Start of day* | Starts the VPN client, Teams and the Outlook web app; opens the `contoso-portal` workspace |
| *Docked at the office* | Restarts Teams and the VPN client after docking; puts the windows back where they were |
| *Release night* | Adds the lab routes; opens `inventory-api` on the build server; connects to it over RDP and SSH |
| *Wind down* | Stops Teams and Outlook; closes the `contoso-portal` window |

## Making an activity

1. On the **Activities** tab, click **New** and give it a name.
2. On any other tab, select the items it should include and click **Add to activity**. **All items**
   lists actions, RDP sessions and SSH hosts together, so you can pick from all three at once.
3. Back on **Activities**, select the activity and click **Edit**. Here you can rename it, choose what
   it does with each item, and remove items.

![Editing an activity](images/activity-editor.png)

| Item | What the activity can do with it |
| --- | --- |
| Application | **Start** (only when it is not running), **Stop**, **Restart** |
| Built-in action | **Run** |
| VS Code workspace | **Open** (VS Code brings it to the front when it is already open), **Close** |
| RDP session | **Connect** |
| SSH host | **Connect** |

Double-click an activity, or click its tile or tray entry once you have pinned it, to run it. It runs
at once, without asking first.

## In what order things happen

1. Everything that stops or closes.
2. A one-second pause, if something was stopped, so that it can let go of its files and ports.
3. Everything that starts or opens. VS Code workspaces open a moment apart.
4. RDP sessions, then SSH hosts.
5. Built-in actions last. So *Move all windows to the main display* also moves the windows the
   activity just opened.

Within each step, items run in the order the activity lists them.

When an item cannot run, the launcher writes the reason in the activity log, skips the item and
carries on with the rest. For example, the application may be disabled, the SSH host may have been
renamed, or an application with **Stop by: None** cannot be stopped.

If an item needs a network that is not connected, the launcher asks first. See
[Networks](networks.md#items-that-need-a-network).

## In the configuration file

```jsonc
"Activities": [
  {
    "Name": "Release night",
    "Favorite": true,
    "Actions":     [ { "Name": "Add lab routes", "Action": "Start" } ],
    "Workspaces":  [ { "Uri": "vscode-remote://ssh-remote%2Bbuild01/home/alex/src/inventory-api", "Action": "Open" } ],
    "RdpSessions": [ { "Name": "Build server" } ],
    "SshHosts":    [ { "Name": "build01" } ]
  }
]
```

Items are referred to by name (actions, RDP sessions), by alias (SSH hosts) or by URI (workspaces),
case-insensitively. `Action` may be left out: it means `Start` for an application, `Run` for a built-in
action and `Open` for a workspace. When you rename an action on the Actions tab, the launcher updates
its name in every activity that uses it.
