namespace DevWorkspaceLauncher.WinUI;

/// <summary>An <see cref="RdpSession"/> as the RDP sessions list shows it.</summary>
public sealed class RdpSessionItem(RdpSession session) : GridRow<RdpSessionItem>
{
    public RdpSession Session { get; private set; } = session;

    public override string Key => Session.Name;

    public string Name => Session.Name;
    public string Host => Session.Host ?? string.Empty;
    public string SizeText => Session.SizeText;
    public string Credential => Session.Credential ?? string.Empty;

    /// <summary>The SSH host it connects through; empty for a direct connection.</summary>
    public string SshTunnel => Session.SshTunnel ?? string.Empty;

    /// <summary>The SSH tunnel column's width: none while SSH tunnels are turned off in Settings.</summary>
    public Microsoft.UI.Xaml.GridLength TunnelWidth => App.State.Config.SshTunnelsEnabled
        ? new Microsoft.UI.Xaml.GridLength(1, Microsoft.UI.Xaml.GridUnitType.Star)
        : new Microsoft.UI.Xaml.GridLength(0);

    /// <summary>The network it needs, by name; empty for none.</summary>
    public string Network => NetworkMenu.Text(Session.Network);

    public string NetworkTooltip => Network.Length == 0
        ? "Needs no particular network. Use Network on the toolbar to set one."
        : $"Needs {Network}: launching it while that is not there offers to connect it first.";

    public string FavoriteGlyph => LaunchItem.PinGlyph(Session.Favorite);

    public Microsoft.UI.Xaml.Media.Brush FavoriteBrush => LaunchItem.PinBrush(Session.Favorite);

    public string FavoriteTooltip => LaunchItem.PinTooltip(Session.Favorite);

    protected override void CopyFrom(RdpSessionItem fresh) => Session = fresh.Session;
}
