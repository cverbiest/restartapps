namespace DevWorkspaceLauncher.Tests;

public class NetworkChangesTests
{
    private static NetworkInterfaceStatus Wifi(bool connected, string? address = "10.0.0.5", bool? internet = true) => new()
    {
        Id = "{A}", Kind = NetworkKind.WiFi, InterfaceName = "Wi-Fi", Description = "Intel", Connected = connected,
        NetworkName = "contoso-guest", Internet = connected ? internet : null,
        IPv4 = connected && address is not null ? [$"{address}/24"] : []
    };

    private static NetworkInterfaceStatus Host(bool reachable) => new()
    {
        Id = "host:rds01", Kind = NetworkKind.Host, InterfaceName = "rds01", Description = "Ping", Connected = reachable, Host = "rds01"
    };

    private static IReadOnlyList<string> Describe(NetworkInterfaceStatus? before, NetworkInterfaceStatus? after, ConfigurationFile? config = null) =>
        NetworkChanges.Describe(before is null ? [] : [before], after is null ? [] : [after], config ?? new ConfigurationFile());

    [Fact]
    public void Nothing_changed_says_nothing() => Assert.Empty(Describe(Wifi(true), Wifi(true)));

    [Fact]
    public void Connecting_names_the_network_and_its_address() =>
        Assert.Equal(["Wi-Fi contoso-guest connected, 10.0.0.5."], Describe(Wifi(false), Wifi(true)));

    [Fact]
    public void Disconnecting_is_logged() =>
        Assert.Equal(["Wi-Fi contoso-guest disconnected."], Describe(Wifi(true), Wifi(false)));

    [Fact]
    public void A_connected_network_that_is_gone_counts_as_disconnected() =>
        Assert.Equal(["Wi-Fi contoso-guest disconnected."], Describe(Wifi(true), null));

    [Fact]
    public void A_new_network_is_only_mentioned_when_connected()
    {
        Assert.Empty(Describe(null, Wifi(false)));
        Assert.Single(Describe(null, Wifi(true)));
    }

    [Fact]
    public void Internet_access_and_address_changes_are_logged()
    {
        Assert.Equal(["Wi-Fi contoso-guest has no internet access."], Describe(Wifi(true), Wifi(true, internet: false)));
        Assert.Equal(["Wi-Fi contoso-guest address changed to 10.0.0.9."], Describe(Wifi(true), Wifi(true, "10.0.0.9")));
    }

    [Fact]
    public void Host_checks_are_reachable_or_not() =>
        Assert.Equal(["Host check rds01 is not reachable."], Describe(Host(true), Host(false)));

    [Fact]
    public void The_configured_name_is_used()
    {
        var config = new ConfigurationFile();
        config.NetworkInterfaces.Add(new NetworkInterfaceSettings { Id = "{A}", Name = "Office" });

        Assert.Equal(["Wi-Fi Office connected, 10.0.0.5."], Describe(Wifi(false), Wifi(true), config));
    }

    [Fact]
    public void Summary_lists_connected_networks_and_every_host_check() =>
        Assert.Equal(
            "Networks: Wi-Fi contoso-guest connected, 10.0.0.5; Host check rds01 is not reachable.",
            NetworkChanges.Summary([Wifi(true), Host(false)], new ConfigurationFile()));

    [Fact]
    public void Summary_says_when_nothing_is_connected() =>
        Assert.Equal("Networks: none connected.", NetworkChanges.Summary([Wifi(false)], new ConfigurationFile()));
}
