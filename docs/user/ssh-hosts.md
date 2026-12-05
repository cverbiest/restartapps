# SSH hosts

The **SSH hosts** tab shows the hosts in your own `~/.ssh/config`. There is no second list to keep in
step: what you add or change here is written to that file, and edits you make to the file show up
here.

![The SSH hosts tab](images/ssh-hosts.png)

- **Connect** (or double-click) opens a terminal on the host.
- **Add**, **Edit** and **Delete** change `~/.ssh/config`. They change only the host you edit; the
  rest of the file, comments included, stays as it was.
- **Copy key** does what `ssh-copy-id` does on Linux, which Windows does not have: it adds your
  public key to the host's `~/.ssh/authorized_keys`, so ssh stops asking for the password. See
  [Logging in without a password](#logging-in-without-a-password).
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

## Logging in without a password

Select one or more hosts and click **Copy key**. The launcher says which public key goes to which
host and asks first. Then, for each host, a console window opens where ssh asks for the password
once. The key is added unless the host has it already. If something goes wrong, the window stays
open with ssh's message.

The key sent is the host's identity file with `.pub` added, or, for a host without one, the first of
`~/.ssh/id_ed25519.pub`, `id_ecdsa.pub` and `id_rsa.pub`. Without a key, the launcher says so: create
one with `ssh-keygen -t ed25519` and try again. The host needs a Linux or macOS shell; Windows hosts
keep their keys elsewhere.
