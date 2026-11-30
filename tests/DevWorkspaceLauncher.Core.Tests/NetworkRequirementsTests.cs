using System.Text;

namespace DevWorkspaceLauncher.Tests;

public class NetworkRequirementsTests
{
    private const string Vpn = "{0F1E0000-0000-0000-0000-000000000001}";

    [Theory]
    [InlineData("vscode-remote://ssh-remote+dev-host-01/home/alex/develop", "dev-host-01")]
    [InlineData("vscode-remote://ssh-remote%2Bdev-host-01/home/alex", null)]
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
}
