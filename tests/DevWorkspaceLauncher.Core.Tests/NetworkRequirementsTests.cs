using System.Text;

namespace DevWorkspaceLauncher.Tests;

public class NetworkRequirementsTests
{
    private const string Vpn = "{0F1E0000-0000-0000-0000-000000000001}";

    [Theory]
    [InlineData("vscode-remote://ssh-remote+dev-host-01/home/alex/develop", "dev-host-01")]
    [InlineData("vscode-remote://ssh-remote%2Bdev-host-01/home/alex", "dev-host-01")]
    [InlineData("vscode-remote://wsl+Ubuntu/home/alex", null)]
    [InlineData("file:///c%3A/development/restartapps", null)]
    public void Finds_the_ssh_host_of_a_workspace(string uri, string? alias)
    {
        Assert.Equal(alias, NetworkRequirements.SshAlias(uri));
    }

    [Fact]
    public void Finds_the_ssh_host_in_hex_encoded_json()
    {
        var hex = Convert.ToHexString(Encoding.UTF8.GetBytes("{\"hostName\":\"dev-host-01\"}")).ToLowerInvariant();

        Assert.Equal("dev-host-01", NetworkRequirements.SshAlias($"vscode-remote://ssh-remote+{hex}/home/alex"));
    }

    [Fact]
    public void A_workspace_needs_its_own_network_else_its_ssh_hosts()
    {
        const string Remote = "vscode-remote://ssh-remote+dev-host-01/home/alex/develop";
        var config = new ConfigurationFile { SshHosts = [new SshHostSettings { Alias = "DEV-HOST-01", Network = Vpn }] };

        Assert.Equal(Vpn, NetworkRequirements.ForWorkspace(config, Remote));
        Assert.Null(NetworkRequirements.OwnForWorkspace(config, Remote));

        config.Workspaces.Add(new WorkspaceFavorite { Name = "develop", Uri = Remote, Network = "host:1" });
        Assert.Equal("host:1", NetworkRequirements.ForWorkspace(config, Remote));
    }

    [Fact]
    public void An_activity_needs_the_networks_of_what_it_opens_and_connects()
    {
        var config = new ConfigurationFile
        {
            RdpSessions = [new RdpSession { Name = "Server", Network = Vpn }, new RdpSession { Name = "Local" }],
            SshHosts = [new SshHostSettings { Alias = "dev", Network = "host:1" }],
            Workspaces = [new WorkspaceFavorite { Name = "closing", Uri = "file:///c%3A/x", Network = Vpn }]
        };
        var activity = new Activity
        {
            Name = "Work",
            RdpSessions = [new ActivityRdpSession { Name = "server" }, new ActivityRdpSession { Name = "Local" }],
            SshHosts = [new ActivitySshHost { Name = "dev" }],
            Workspaces =
            [
                new ActivityWorkspace { Uri = "vscode-remote://ssh-remote+dev/src", Action = WorkspaceAction.Open },
                new ActivityWorkspace { Uri = "file:///c%3A/x", Action = WorkspaceAction.Close }
            ]
        };

        var needs = NetworkRequirements.ForActivity(config, activity);

        Assert.Equal(
            [("src", "host:1"), ("Server", Vpn), ("dev", "host:1")],
            needs.Select(need => (need.Item, need.NetworkId)));
    }

    [Fact]
    public void A_needed_network_keeps_its_settings_until_nothing_needs_it()
    {
        var config = new ConfigurationFile { RdpSessions = [new RdpSession { Name = "Server" }] };
        var status = new NetworkInterfaceStatus
        {
            Id = Vpn, Kind = NetworkKind.Vpn, InterfaceName = "contoso-vpn", Description = "TAP", Connected = true
        };

        config.RdpSessions[0].Network = Vpn;
        NetworkRequirements.Remember(config, status);
        NetworkRequirements.Tidy(config);
        Assert.Equal("contoso-vpn", NetworkRequirements.NameOf(config, Vpn));

        // Clearing the display name does not drop settings something needs.
        NetworkInterfaceSettings.Set(config, status, null, false, null);
        Assert.Single(config.NetworkInterfaces);

        NetworkRequirements.Forget(config, Vpn);
        NetworkRequirements.Tidy(config);
        Assert.Null(config.RdpSessions[0].Network);
        Assert.Empty(config.NetworkInterfaces);
    }

    [Fact]
    public void Ssh_settings_that_only_name_a_network_are_kept()
    {
        var config = new ConfigurationFile { SshHosts = [new SshHostSettings { Alias = "dev", Network = Vpn }, new SshHostSettings { Alias = "old" }] };

        SshHost.Prune(config);

        Assert.Equal("dev", Assert.Single(config.SshHosts).Alias);
    }

    [Fact]
    public void A_windows_vpn_is_named_after_its_connection()
    {
        Assert.Equal("contoso-vpn", NetworkRequirements.NameOf(new ConfigurationFile(), "vpn:contoso-vpn"));
    }

    [Fact]
    public void A_network_in_ssh_tunnel_mode_sends_rdp_and_ssh_through_its_host_and_needs_that_hosts_network()
    {
        const string Office = "host:office";
        var config = new ConfigurationFile
        {
            NetworkInterfaces = [new NetworkInterfaceSettings { Id = Office, Host = "rds01:3389", SshTunnel = "jump01", Tunnel = true }],
            SshHosts =
            [
                new SshHostSettings { Alias = "dev-host-01", Network = Office },
                new SshHostSettings { Alias = "jump01", Network = Vpn }
            ],
            RdpSessions = [new RdpSession { Name = "rds01", Host = "rds01", Network = Office }]
        };
        var session = config.RdpSessions[0];

        Assert.Equal("jump01", config.SshTunnelFor(session));
        Assert.Equal(Vpn, NetworkRequirements.ForRdpConnection(config, session));
        Assert.Equal("jump01", NetworkRequirements.SshJumpFor(config, "dev-host-01", ownProxyJump: null));
        Assert.Equal(Vpn, NetworkRequirements.ForSshConnection(config, "dev-host-01", ownProxyJump: null));

        // A workspace on the host follows it; one whose own network is another does not, nor does a local one.
        const string Remote = "vscode-remote://ssh-remote%2Bdev-host-01/home/alex/develop";
        Assert.Equal(Vpn, NetworkRequirements.ForWorkspace(config, Remote));
        Assert.Equal(Office, NetworkRequirements.OfWorkspace(config, Remote));
        config.Workspaces.Add(new WorkspaceFavorite { Name = "develop", Uri = Remote, Network = "host:lab" });
        config.Workspaces.Add(new WorkspaceFavorite { Name = "alpha", Uri = "file:///c%3A/code/alpha", Network = Office });
        Assert.Equal("host:lab", NetworkRequirements.ForWorkspace(config, Remote));
        Assert.Equal(Office, NetworkRequirements.ForWorkspace(config, "file:///c%3A/code/alpha"));

        // The host's own ProxyJump wins; the jump host itself connects directly.
        Assert.Null(NetworkRequirements.SshJumpFor(config, "dev-host-01", ownProxyJump: "other"));
        Assert.Null(NetworkRequirements.SshJumpFor(config, "jump01", ownProxyJump: null));

        // Local again: the network's own requirement is back, and the SSH host is kept for next time.
        config.NetworkInterfaces[0].Tunnel = false;
        Assert.Null(config.SshTunnelFor(session));
        Assert.Equal(Office, NetworkRequirements.ForRdpConnection(config, session));
        Assert.Null(NetworkRequirements.SshJumpFor(config, "dev-host-01", ownProxyJump: null));
        Assert.Equal("jump01", config.NetworkInterfaces[0].SshTunnel);

        // SSH tunnels turned off in Settings: the mode is ignored.
        config.NetworkInterfaces[0].Tunnel = true;
        config.SshTunnels = false;
        Assert.Null(config.SshTunnelFor(session));
        Assert.Equal(Office, NetworkRequirements.ForSshConnection(config, "dev-host-01", ownProxyJump: null));
    }

    [Fact]
    public void Tidy_keeps_a_network_with_an_ssh_tunnel()
    {
        var config = new ConfigurationFile { NetworkInterfaces = [new NetworkInterfaceSettings { Id = Vpn, SshTunnel = "jump01" }] };

        NetworkRequirements.Tidy(config);

        Assert.Single(config.NetworkInterfaces);
    }
}
