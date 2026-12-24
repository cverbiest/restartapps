namespace DevWorkspaceLauncher.Tests;

public class NetworkGateTests
{
    private readonly List<string> _log = [];
    private readonly List<(string Network, string Items)> _asked = [];

    private Task<bool> Check(IReadOnlyList<NetworkNeed> needs, bool answer, params string[] available) =>
        NetworkGate.CheckAsync(new ConfigurationFile(), needs, (network, items) =>
        {
            _asked.Add((network, string.Join(",", items)));
            return Task.FromResult(answer);
        }, _log.Add, id => Task.FromResult(available.Contains(id)));

    [Fact]
    public async Task Does_not_ask_when_the_network_is_there()
    {
        Assert.True(await Check([new("rds01", "lan")], answer: false, "lan"));
        Assert.Empty(_asked);
    }

    [Fact]
    public async Task Asks_once_per_missing_network()
    {
        Assert.True(await Check([new("rds01", "vpn:a"), new("rds02", "VPN:A"), new("demo01", "vpn:b"), new("web", "lan")], answer: true, "lan"));
        Assert.Equal([("vpn:a", "rds01,rds02"), ("vpn:b", "demo01")], _asked);
        Assert.Empty(_log);
    }

    [Fact]
    public async Task Cancelling_stops_asking_and_is_logged()
    {
        Assert.False(await Check([new("rds01", "vpn:a"), new("demo01", "vpn:b")], answer: false));
        Assert.Single(_asked);
        Assert.Equal("Cancelled rds01: a is not available.", Assert.Single(_log));
    }

    [Fact]
    public void Workspaces_without_a_network_need_nothing()
    {
        var config = new ConfigurationFile { Workspaces = [new WorkspaceFavorite { Uri = "file:///c%3A/a", Name = "A", Network = "lan" }] };

        var need = Assert.Single(NetworkRequirements.ForWorkspaces(config, [("file:///c%3A/a", "A"), ("file:///c%3A/b", "B")]));

        Assert.Equal(new NetworkNeed("A", "lan"), need);
    }
}
