# Start page and tray

## Favorites

Pin anything you use often: an activity, an action, an RDP session or an SSH host. Click the pin
in its row on any tab to pin it. Pinned items are your **favorites**. They show as tiles on the
**Start** page and as entries in the tray menu, in the same order.

![The start page](images/start-page.png)

- **Click a tile** to run it. An activity runs, an RDP session or SSH host connects, and an
  application starts. If the application is already running, its window comes to the front instead.
- **Drag a tile** to move it. Or right-click it for **Move first**, **Move earlier**, **Move later**,
  **Move last** and **Unpin**. A new pin goes last.
- **Refresh** (or F5) reads everything again.

## Networks on the start page

Under the heading, a chip shows each connected network, with its address. Each pinned network and
host check also gets a chip, even while it is disconnected, so that you can connect it from here. A
chip is green while its network is connected or its host answers. Click a chip for details and
**Connect**; right-click it to copy the address, the name or all the details. See [Networks](networks.md).

In the example, the *Contoso VPN* and *Contoso lab* chips are pinned. They show while disconnected,
ready to connect.

## The tray menu

Right-click the orange rocket in the notification area:

| Entry | What it does |
| --- | --- |
| **Open launcher** | Shows the window (also: click the icon) |
| *your favorites* | Runs one, as clicking its tile does |
| **Record window positions** / **Restore window positions** | See [Settings](settings.md#window-positions) |
| **Start with Windows** | Starts the launcher in the tray when you log on |
| **Exit** | Quits the launcher |

The menu reads `~/.ssh/config` again each time it opens, so a host you just pinned or renamed is
current.
