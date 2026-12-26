namespace DevWorkspaceLauncher.Tests;

public sealed class SshTunnelConfigTests : IDisposable
{
    private const string Office = "host:office";
    private const string Lab = "host:lab";
    private const string Hosts = "Host dev-host-01\n  User alex\n\nHost jump01\n  User alex\n";

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("dwl-ssh-");
    private readonly List<string> _log = [];

    private string SshConfig => Path.Combine(_directory.FullName, "config");

    private string Own => Path.Combine(_directory.FullName, SshTunnelConfig.FileName);

    public void Dispose() => _directory.Delete(recursive: true);

    private static ConfigurationFile Config(bool tunnel = true) => new()
    {
        NetworkInterfaces = [new NetworkInterfaceSettings { Id = Office, Host = "rds01:3389", SshTunnel = "jump01", Tunnel = tunnel }],
        SshHosts = [new SshHostSettings { Alias = "dev-host-01", Network = Office }]
    };

    private bool Update(ConfigurationFile config) => SshTunnelConfig.Update(config, SshConfig, _log.Add);

    [Fact]
    public void A_network_in_tunnel_mode_gives_its_hosts_a_jump_host_and_includes_the_file_once()
    {
        File.WriteAllText(SshConfig, Hosts);

        Assert.True(Update(Config()));
        Assert.False(Update(Config()));

        Assert.EndsWith($"Host dev-host-01{Environment.NewLine}    ProxyJump jump01{Environment.NewLine}", File.ReadAllText(Own));
        Assert.Equal($"Include \"{SshTunnelConfig.FileName}\"\n\n{Hosts}", File.ReadAllText(SshConfig));
        Assert.Equal(2, SshConfigStore.Load(SshConfig).Document.Hosts.Count);
        Assert.Equal(2, _log.Count);
    }

    [Fact]
    public void Local_again_takes_the_jump_hosts_away_and_leaves_the_include()
    {
        File.WriteAllText(SshConfig, Hosts);
        Update(Config());
        var included = File.ReadAllText(SshConfig);

        Assert.False(Update(Config(tunnel: false)));

        Assert.DoesNotContain("ProxyJump", File.ReadAllText(Own));
        Assert.Equal(included, File.ReadAllText(SshConfig));
    }

    [Fact]
    public void Ssh_tunnels_turned_off_take_the_jump_hosts_away()
    {
        File.WriteAllText(SshConfig, Hosts);
        Update(Config());
        var config = Config();
        config.SshTunnels = false;

        Update(config);

        Assert.DoesNotContain("ProxyJump", File.ReadAllText(Own));
    }

    [Fact]
    public void Nothing_is_written_while_no_host_needs_a_tunnel()
    {
        File.WriteAllText(SshConfig, Hosts);

        Assert.False(Update(Config(tunnel: false)));

        Assert.False(File.Exists(Own));
        Assert.Equal(Hosts, File.ReadAllText(SshConfig));
        Assert.Empty(_log);
    }

    [Fact]
    public void An_include_inside_a_host_does_not_count()
    {
        File.WriteAllText(SshConfig, $"{Hosts}  Include {SshTunnelConfig.FileName}\n");

        Assert.True(Update(Config()));

        Assert.StartsWith("Include ", File.ReadAllText(SshConfig));
    }

    [Fact]
    public void The_hosts_own_jump_host_wins()
    {
        var hosts = SshConfigDocument.Parse("Host dev-host-01\n  ProxyJump other\n").Hosts;

        Assert.Empty(SshTunnelConfig.Jumps(Config(), hosts));
    }

    [Fact]
    public void Networks_that_go_through_each_other_get_no_jump_host()
    {
        var config = Config();
        config.NetworkInterfaces.Add(new NetworkInterfaceSettings { Id = Lab, Host = "10.0.0.5:22", SshTunnel = "dev-host-01", Tunnel = true });
        config.SshHosts.Add(new SshHostSettings { Alias = "jump01", Network = Lab });

        Assert.Empty(SshTunnelConfig.Jumps(config, SshConfigDocument.Parse(Hosts).Hosts));
    }

    [Fact]
    public void A_jump_host_whose_own_jump_leads_back_is_a_loop_too()
    {
        var hosts = SshConfigDocument.Parse("Host dev-host-01\n\nHost jump01\n  ProxyJump alex@dev-host-01:22\n").Hosts;

        Assert.Empty(SshTunnelConfig.Jumps(Config(), hosts));
    }
}
