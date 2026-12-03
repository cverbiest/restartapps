# VS Code workspaces

The **VS Code workspaces** tab lists the folders and workspaces you opened in VS Code, most recent
first. It includes local folders, `.code-workspace` files, SSH remotes, WSL and dev containers.
**Status** shows which ones are open right now.

![The VS Code workspaces tab](images/vscode-workspaces.png)

- **Double-click** a workspace to open it. If it is already open, VS Code brings its window to the
  front instead of opening it twice.
- **Open** and **Close** act on the selected rows.
- The **star** (column *Pref*) keeps a workspace on your preferred list. By default the tab shows only
  starred workspaces; **Show all recent** shows everything VS Code remembers.
- **Add to activity** lets an [activity](activities.md) open or close the workspace.
- **Network** sets the network the workspace needs. See [Networks](networks.md#items-that-need-a-network).
  A workspace on an SSH host needs that host's network unless you set one here.

The list comes from VS Code's own history in `%APPDATA%\Code\User\workspaceStorage`, so there is
nothing to set up. Only VS Code (stable) is read, not VS Code Insiders or other editors based on it.
A dev container built from a WSL folder can show as open twice, under `WSL:` and under
`Dev Container`, because VS Code keeps both entries in use.

## Closing a window

**Close** asks the VS Code window to close, the same way clicking its X does. It never kills VS Code,
so VS Code can still ask about unsaved files. A window that is still open after three seconds is
logged and left alone; it is usually showing a "save changes?" question.

The launcher can only tell windows apart by their title. So it closes a window only when **exactly
one** open window matches the workspace's name. If two match (two workspaces both called `develop`,
say), nothing is closed and the log names both. Tell them apart with a window title pattern in the
configuration file:

```json
"Workspaces": [
  { "Name": "develop (linux)", "Uri": "vscode-remote://ssh-remote%2Bdev-host-01/home/alex/develop", "WindowTitle": "develop*dev-host-01*" }
]
```

## In the configuration file

Starred workspaces are kept in `Workspaces`:

| Field | Meaning |
| --- | --- |
| `Name` | The name shown in the list. Change it to tell two workspaces with the same name apart |
| `Uri` | The workspace as VS Code knows it. This identifies it and is what gets opened |
| `WindowTitle` | Optional: which window belongs to it, with `*` and `?` wildcards. Only needed when closing finds more than one window |
| `Network` | Optional: the network it needs, by id. See [Networks](networks.md#items-that-need-a-network) |

If VS Code is not installed in one of the usual places, set `"VsCodeExecutable"` to the full path of
`Code.exe`.
