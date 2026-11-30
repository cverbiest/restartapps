namespace DevWorkspaceLauncher.Tests;

public class NetworkStartPageTests
{
    private static NetworkInterfaceStatus Status(bool connected) => new()
    {
        Id = "{A}", Kind = NetworkKind.Vpn, InterfaceName = "contoso-vpn", Description = "TAP", Connected = connected
    };

    [Theory]
    [InlineData(true, false, false, true)]
    [InlineData(false, false, false, false)]
    [InlineData(false, true, false, true)]
    [InlineData(true, false, true, false)]
    public void Shows_connected_and_pinned_networks_never_hidden_ones(bool connected, bool favorite, bool hidden, bool shown)
    {
        var settings = new NetworkInterfaceSettings { Id = "{A}", Favorite = favorite, Hidden = hidden };

        Assert.Equal(shown, NetworkInterfaceSettings.IsOnStartPage(Status(connected), settings));
    }

    [Fact]
    public void Pinning_remembers_the_network_and_unpinning_forgets_it()
    {
        var config = new ConfigurationFile();
        config.NetworkInterfaces.Add(new NetworkInterfaceSettings { Id = "{A}", Hidden = true });

        NetworkInterfaceSettings.SetFavorite(config, Status(false), true);

        var settings = Assert.Single(config.NetworkInterfaces);
        Assert.True(settings.Favorite);
        Assert.False(settings.Hidden);
        Assert.Equal("contoso-vpn", settings.Interface);
        Assert.Single(NetworkInterfaceSettings.WithAbsent([], config.NetworkInterfaces));

        NetworkInterfaceSettings.SetFavorite(config, Status(false), false);

        Assert.Empty(config.NetworkInterfaces);
    }

    [Fact]
    public void A_new_host_check_is_pinned()
    {
        Assert.True(HostChecks.Add(new ConfigurationFile(), null, "dev-host-01", null).Favorite);
    }

    [Fact]
    public void Pinned_and_hidden_cannot_both_be_set()
    {
        var config = new ConfigurationFile();

        NetworkInterfaceSettings.Set(config, Status(true), null, hidden: true, null, favorite: true);

        var settings = Assert.Single(config.NetworkInterfaces);
        Assert.True(settings.Favorite);
        Assert.False(settings.Hidden);
    }
}
