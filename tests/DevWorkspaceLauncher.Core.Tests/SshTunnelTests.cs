using System.Text.Json;

namespace DevWorkspaceLauncher.Tests;

public class SshTunnelTests
{
    [Fact]
    public void Forwards_a_loopback_port_to_the_target_as_the_ssh_host_sees_it()
    {
        var arguments = SshTunnel.Arguments("jump01", 50123, "rds01.contoso.local", 3389);

        Assert.Equal(
            ["-N", "-L", "localhost:50123:rds01.contoso.local:3389",
             "-o", "ExitOnForwardFailure=yes", "-o", "BatchMode=yes", "-o", "ServerAliveInterval=30", "jump01"],
            arguments);
    }

    [Fact]
    public void Puts_an_ipv6_target_in_brackets()
    {
        Assert.Contains("localhost:50123:[fd00::10]:3390", SshTunnel.Arguments("jump01", 50123, "fd00::10", 3390));
    }

    [Theory]
    [InlineData("rds01", "rds01.localhost")]
    [InlineData("rds01.contoso.local", "rds01.contoso.local.localhost")]
    [InlineData("10.0.0.5", "10.0.0.5.localhost")]
    public async Task The_local_address_carries_the_computers_name_where_windows_resolves_it(string target, string expected)
    {
        // Older Windows versions do not resolve names under .localhost; those keep the plain address.
        Assert.Contains(await SshTunnel.LocalHostForAsync(target), new[] { expected, "127.0.0.1" });
    }

    [Theory]
    [InlineData("fd00::10")]
    [InlineData("not a host")]
    public async Task A_host_that_does_not_fit_in_a_name_keeps_the_plain_loopback_address(string target)
    {
        Assert.Equal("127.0.0.1", await SshTunnel.LocalHostForAsync(target));
    }

    [Fact]
    public void Explains_a_refused_login_and_an_unknown_host_key()
    {
        Assert.Contains("Copy key", SshTunnel.Explain("jump01", "alex@jump01: Permission denied (publickey,password)."));
        Assert.Contains("accept its key", SshTunnel.Explain("jump01", "Host key verification failed."));
        Assert.Equal("ssh to jump01 failed: Connection timed out", SshTunnel.Explain("jump01", "Connection timed out"));
    }

    [Theory]
    [InlineData("channel 2: open failed: connect failed: No route to host", "No route to host")]
    [InlineData("channel 3: open failed: administratively prohibited: open failed", "administratively prohibited: open failed")]
    [InlineData("Warning: Permanently added 'jump01' to the list of known hosts.", null)]
    public void Finds_why_a_connection_was_not_forwarded(string message, string? expected)
    {
        Assert.Equal(expected, SshTunnel.ForwardFailure(["Welcome to jump01", message]));
    }

    [Theory]
    [InlineData("Name or service not known", true)]
    [InlineData("Temporary failure in name resolution", true)]
    [InlineData("No such host is known. ", true)]
    [InlineData("No route to host", false)]
    [InlineData("Connection refused", false)]
    public void Tells_an_unknown_name_from_a_computer_that_does_not_answer(string reason, bool expected)
    {
        Assert.Equal(expected, SshTunnel.IsUnknownName(reason));
    }

    [Fact]
    public async Task Refuses_something_that_is_not_an_alias()
    {
        await Assert.ThrowsAsync<SshTunnelException>(() => SshTunnel.OpenAsync("bad alias", "rds01", 3389));
    }

    [Fact]
    public void Tunnels_turned_off_connect_directly_and_keep_the_sessions_setting()
    {
        var session = new RdpSession { Name = "rds01", Host = "rds01.contoso.local", SshTunnel = "jump01" };
        var config = new ConfigurationFile { RdpSessions = [session] };

        Assert.True(config.SshTunnelsEnabled);
        Assert.Equal("jump01", config.SshTunnelFor(session));
        Assert.Equal("jump02", config.SshTunnelFor(session, "jump02"));

        config.SshTunnels = false;

        Assert.Null(config.SshTunnelFor(session));
        Assert.Null(config.SshTunnelFor(session, "jump02"));
        Assert.Equal("jump01", session.SshTunnel);
    }

    [Fact]
    public void The_switch_is_written_only_when_off()
    {
        Assert.DoesNotContain("SshTunnels", JsonSerializer.Serialize(new ConfigurationFile()));
        Assert.Contains("\"SshTunnels\":false", JsonSerializer.Serialize(new ConfigurationFile { SshTunnels = false }));
    }

    [Fact]
    public void The_session_tunnel_and_the_last_used_host_survive_a_round_trip_and_are_left_out_when_unset()
    {
        var config = new ConfigurationFile
        {
            LastSshTunnelHost = "jump01",
            RdpSessions = [new RdpSession { Name = "rds01", Host = "rds01.contoso.local", SshTunnel = "jump01" }]
        };

        var json = JsonSerializer.Serialize(config);
        var back = JsonSerializer.Deserialize<ConfigurationFile>(json)!;

        Assert.Equal("jump01", back.LastSshTunnelHost);
        Assert.Equal("jump01", back.RdpSessions[0].SshTunnel);
        Assert.DoesNotContain("SshTunnel", JsonSerializer.Serialize(new RdpSession { Name = "direct" }));
    }
}
