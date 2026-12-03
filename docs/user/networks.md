# Networks

The launcher shows which networks you are on and connects the ones you need. Before it opens
something that needs a network you are not on, it asks first.

## Network status

The **Networks** tab lists every network interface: wired, Wi-Fi, mobile and VPN. It also lists
Windows' own VPN connections, even while they are disconnected, and your [host checks](#host-checks).
Virtual switches and other plumbing are left out.

![The Networks tab](images/networks.png)

- **Details** (or double-click) opens a window with everything about the interface: addresses,
  gateway, DNS, DHCP, MAC address and speed. You can select and copy all of it.
- **Connect** opens the right place: a Windows VPN's own connect dialog, the list of Wi-Fi networks,
  or the network settings. Or it runs an action you choose, such as your VPN client.
- **Pin** a network to show it on the start page while it is disconnected too, ready to connect.
  The start page shows connected networks anyway.

![Details of the Contoso lab host check](images/network-details.png)

In the details window you can also give a network a name of your own, hide it from the start page,
and choose the action that **Connect with** runs.

The list follows the changes Windows reports: connected, disconnected, a new address. For other
changes, such as a renamed adapter, press **Refresh** (or F5). Every change is written to the
activity log, also while only the tray icon shows. A connection lost overnight is still there to see
in the morning.

## Host checks

Some networks have no adapter of their own. A lab network reached through routes that a script adds
is one example. A **host check** stands in for such a network: it is "connected" while a host
answers.

**Add host check** (on the Networks tab or the start page) asks for:

| Field | Meaning |
| --- | --- |
| Name | Shown on the chip and in the list; the host if you leave it empty |
| Host | `name` to ping it, or `name:port` to try a TCP connection to that port (for hosts that do not answer pings) |
| Connect with | Optional: the action that sets the network up, such as the script that adds the routes |

The example's *Contoso lab* check tries `build01.contoso.local:22`, and connects by running the *Add
lab routes* script. A host check is tried every 15 seconds. After **Connect**, it is tried more often
for a minute, because Windows does not report new routes.

## Items that need a network

An RDP session, an SSH host or a VS Code workspace can need a network. Select it, click **Network** on
its tab's toolbar and choose an interface, a Windows VPN connection or a host check. The **Network**
column then shows it. A workspace on an SSH host needs that host's network unless it names its own.

When you open such an item, from its tab, a tile, the tray or an activity, and its network is not
there, the launcher asks:

- **Connect**: runs the network's Connect and waits for the network to come up. If Connect is a
  script, it also waits for the script to end, because the network can answer before the script has
  finished.
- **Continue anyway**.
- **Cancel**: nothing is opened (this is logged).

An activity asks once per missing network, not once per item.

## In the configuration file

Networks you renamed, hid, pinned or gave a Connect action are kept in `NetworkInterfaces`, by id:

```json
"NetworkInterfaces": [
  { "Id": "vpn:contoso-vpn", "Name": "Contoso VPN", "Kind": "Vpn", "Connect": "Contoso VPN client", "Favorite": true },
  { "Id": "host:contoso-lab", "Name": "Contoso lab", "Kind": "Host", "Host": "build01.contoso.local:22", "Connect": "Add lab routes", "Favorite": true },
  { "Id": "{0F1E2D3C-...}", "Name": "Dock", "Kind": "Wired", "Interface": "Ethernet 2" }
]
```

| Field | Meaning |
| --- | --- |
| `Id` | An adapter's GUID; `vpn:<name>` for a Windows VPN connection; `host:<...>` for a host check |
| `Name` | Your name for it |
| `Hidden` | `true`: never on the start page |
| `Favorite` | `true`: pinned, on the start page also while disconnected |
| `Connect` | The action **Connect** runs, by name |
| `Host` | For a host check: `name` or `name:port` |
| `Kind`, `Interface` | Remembered from when the adapter was last seen. A VPN client's adapter, for example, only exists while connected |

Items refer to a network by its `Id`, in their `Network` field.
