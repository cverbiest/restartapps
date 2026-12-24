namespace DevWorkspaceLauncher.Tests;

/// <summary>What a connection decides before mstsc starts; no test here starts ssh or mstsc.</summary>
public class RdpConnectionTests
{
    private readonly List<string> _log = [];
    private ConfigurationFile _config = new();

    private RdpConnection Connection(RdpSession session, string? sshTunnel = null)
    {
        _config.RdpSessions.Add(session);
        return new RdpConnection(() => _config, session, _log.Add, sshTunnel);
    }

    private static RdpSession Session(string? tunnel) => new() { Name = "rds01", Host = "rds01", SshTunnel = tunnel };

    [Fact]
    public void Goes_through_the_sessions_own_tunnel_unless_told_otherwise()
    {
        using var connection = Connection(Session("own"));
        Assert.Equal("own", connection.TunnelHost);

        connection.UseTunnel("chosen");
        Assert.Equal("chosen", connection.TunnelHost);

        connection.UseNoTunnel();
        Assert.Null(connection.TunnelHost);
    }

    [Fact]
    public void A_tunnel_chosen_up_front_wins()
    {
        using var connection = Connection(Session("own"), "chosen");
        Assert.Equal("chosen", connection.TunnelHost);
    }

    [Fact]
    public void Uses_the_session_as_it_is_saved_now()
    {
        using var connection = Connection(Session("own"));

        _config = new ConfigurationFile { RdpSessions = [new RdpSession { Name = "RDS01", Host = "rds01", SshTunnel = "changed" }] };
        Assert.Equal("changed", connection.TunnelHost);

        _config = new ConfigurationFile();
        Assert.Equal("own", connection.TunnelHost);
    }

    [Fact]
    public async Task A_tunnel_that_does_not_open_is_a_logged_failure()
    {
        using var connection = Connection(Session("-not an alias"));
        var progress = new List<string?>();

        var result = await connection.ConnectAsync(progress.Add);

        Assert.Equal(RdpConnectOutcome.Failed, result.Outcome);
        Assert.False(result.ErrorIsShowing);
        Assert.Equal(["Opening an SSH tunnel through -not an alias..."], progress);
        Assert.Equal($"Could not connect to 'rds01': {result.Message}", Assert.Single(_log));
    }

    [Fact]
    public async Task A_missing_credential_names_its_fix()
    {
        using var connection = Connection(new RdpSession { Name = "rds01", Host = "rds01", Credential = $"dwl-test-{Guid.NewGuid()}" });

        var result = await connection.ConnectAsync();

        Assert.Equal(RdpFix.OpenCredentialManager, result.Fix);
    }

    [Fact]
    public async Task An_activity_uses_the_sessions_tunnel()
    {
        _config.RdpSessions.Add(Session("-not an alias"));
        var activity = new Activity { Name = "Remote", RdpSessions = [new ActivityRdpSession { Name = "rds01" }] };

        await ActivityRunner.RunAsync(activity, _config, _log.Add);

        Assert.Contains("Could not connect to 'rds01': '-not an alias' is not an SSH host alias.", _log);
    }
}
