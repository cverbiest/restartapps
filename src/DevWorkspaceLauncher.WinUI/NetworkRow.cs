using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>A network - interface, Windows VPN connection or host check - as the Networks tab lists it.</summary>
public sealed class NetworkRow(NetworkInterfaceStatus status, NetworkInterfaceSettings? settings) : GridRow<NetworkRow>
{
    public NetworkInterfaceStatus Status { get; private set; } = status;

    public NetworkInterfaceSettings? Settings { get; private set; } = settings;

    public override string Key => Status.Id;

    protected override void CopyFrom(NetworkRow fresh)
    {
        Status = fresh.Status;
        Settings = fresh.Settings;
    }

    /// <summary>The same item the start page's chips and the details window use.</summary>
    public NetworkItem Item => new(Status, Settings);

    public string Name => Item.Name;

    public string Kind => Status.KindText;

    public string Glyph => Item.Glyph;

    public Brush IconBrush => Item.IconBrush;

    /// <summary>Connected or not (reachable for a host check), and "no internet" when it has none.</summary>
    public string StatusText => Status.Connected && Status.Internet == false ? "Connected, no internet" : Status.StatusText;

    public string Address => Status.Connected ? Status.PrimaryAddress ?? string.Empty : string.Empty;

    /// <summary>When the start page shows it.</summary>
    public string StartPage => Settings?.Favorite == true ? "Always" : Settings?.Hidden == true ? "Never" : "When connected";

    public string ConnectWith => Settings?.Connect ?? string.Empty;

    /// <summary>Local, or reached through an SSH host (SSH tunnel mode).</summary>
    public string Mode => Settings?.ActiveSshTunnel is { } tunnel ? $"SSH tunnel via {tunnel}" : "Local";

    public string ModeTooltip => Settings?.ActiveSshTunnel is { } tunnel
        ? $"RDP sessions and SSH hosts that need this network connect through an SSH tunnel via {tunnel}, without asking to connect the network here."
        : "Connected here: RDP sessions and SSH hosts that need it ask to connect it when it is not there.";

    /// <summary>The Mode column's width: none while SSH tunnels are turned off in Settings.</summary>
    public GridLength ModeWidth => App.State.Config.SshTunnelsEnabled ? new GridLength(1, GridUnitType.Star) : new GridLength(0);

    /// <summary>The adapter, the host a host check tries, or the Windows VPN connection.</summary>
    public string Source => Status.Kind == NetworkKind.Host ? $"{Status.Host} ({Status.Description.ToLowerInvariant()})" : Status.Description;

    public bool Favorite => Settings?.Favorite == true;

    public string FavoriteGlyph => LaunchItem.PinGlyph(Favorite);

    public Brush FavoriteBrush => LaunchItem.PinBrush(Favorite);

    public string FavoriteTooltip => Favorite
        ? "Pinned: always on the start page, also while disconnected. Click to unpin."
        : "Pin to show it on the start page while disconnected too.";

    /// <summary>Dimmed when it is never shown on the start page.</summary>
    public double Opacity => Settings?.Hidden == true ? 0.55 : 1.0;
}
