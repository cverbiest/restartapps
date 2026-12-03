# SSH hosts

The **SSH hosts** tab shows the hosts in your own `~/.ssh/config`. There is no second list to keep in
step: what you add or change here is written to that file, and edits you make to the file show up
here.

![The SSH hosts tab](images/ssh-hosts.png)

- **Connect** (or double-click) opens a terminal on the host.
- **Add**, **Edit** and **Delete** change `~/.ssh/config`. They change only the host you edit; the
  rest of the file, comments included, stays as it was.
- **Edit config file** opens `~/.ssh/config` in your editor.
- Pin a host to put it on the start page and in the tray, or use **Add to activity**.
- **Network** sets the network a host needs. VS Code workspaces on that host need it too. See
  [Networks](networks.md#items-that-need-a-network).

The tab lists every `Host` entry with a plain name. Entries with wildcards, such as `Host *` or
`Host *.contoso.local`, are settings for other hosts and are not listed. **Also** shows an entry's other
names and any further identity files.

The example's `~/.ssh/config`:

```text
Host build01
    HostName build01.contoso.local
    User alex
    IdentityFile ~/.ssh/id_ed25519
```

## Which terminal

Choose it in [Settings](settings.md#ssh-client):

- **WezTerm** (the default) opens a tab in WezTerm's `SSH:<host>` domain. WezTerm makes such a domain
  for every host in `~/.ssh/config`. If WezTerm is running, the tab opens in it; otherwise a new
  WezTerm window opens.
- **Windows Terminal** runs `ssh <host>` in a new tab, or in a console window if Windows Terminal is
  not installed.

## In the configuration file

Pins and networks are the only things the launcher keeps about a host itself, in `SshHosts`, by alias:

```json
"SshHosts": [ { "Alias": "build01", "Network": "host:contoso-lab", "Favorite": true } ]
```
