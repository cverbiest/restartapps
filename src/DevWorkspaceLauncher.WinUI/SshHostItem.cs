namespace DevWorkspaceLauncher.WinUI;

/// <summary>An <see cref="SshHost"/> as the SSH hosts list shows it.</summary>
public sealed class SshHostItem(SshHost host) : GridRow<SshHostItem>
{
    public SshHost Host { get; private set; } = host;

    public override string Key => Host.Alias;

    public string Alias => Host.Alias;
    public string HostName => Host.HostName;
    public string User => Host.User;
    public string IdentityFile => Host.IdentityFile;
    public string Also => Host.Also;

    /// <summary>The SSH host it connects through (ProxyJump); empty for a direct connection.</summary>
    public string SshTunnel => Host.SshTunnel;

    /// <summary>The network it needs, by name; empty for none. Workspaces on this host need it too.</summary>
    public string Network => NetworkMenu.Text(Host.Network);

    public string NetworkTooltip => Network.Length == 0
        ? "Needs no particular network. Use Network on the toolbar to set one."
        : $"Needs {Network}: launching it while that is not there offers to connect it first.";

    public string FavoriteGlyph => LaunchItem.PinGlyph(Host.Favorite);

    public Microsoft.UI.Xaml.Media.Brush FavoriteBrush => LaunchItem.PinBrush(Host.Favorite);

    public string FavoriteTooltip => LaunchItem.PinTooltip(Host.Favorite);

    protected override void CopyFrom(SshHostItem fresh) => Host = fresh.Host;
}
