namespace DevWorkspaceLauncher.Tests;

public class ActiveTunnelsTests
{
    private static readonly DateTime Noon = new(2026, 12, 27, 12, 0, 0);
    private static readonly Dictionary<int, string> NoPurposes = [];

    private static TunnelProcess Process(int id, int parent, string name, int minute, params string[] arguments) =>
        new(id, parent, name, Noon.AddMinutes(minute), arguments);

    private static string[] Own(int port) => [.. SshTunnel.Arguments("jump01", port, "rds01.contoso.local", 3389)];

    [Theory]
    [InlineData(5000, ActiveTunnelState.InUse)]
    [InlineData(4999, ActiveTunnelState.Idle)]
    public void The_launchers_own_tunnel_names_its_session_and_is_idle_once_that_dropped(int connected, ActiveTunnelState state)
    {
        var tunnel = Assert.Single(ActiveTunnels.Build(
            [Process(10, 1, "DevWorkspaceLauncher.WinUI", 0), Process(11, 10, "ssh", 1, Own(5000))],
            new HashSet<int> { connected }, new Dictionary<int, string> { [11] = "RDP session rds01" }));

        Assert.Equal(new ActiveTunnel(11, Noon.AddMinutes(1), "jump01", "rds01.contoso.local:3389", "5000", "RDP session rds01", state), tunnel);
    }

    [Fact]
    public void A_tunnel_whose_launcher_is_gone_is_left_over_unless_something_uses_it()
    {
        TunnelProcess[] processes = [Process(11, 10, "ssh", 1, Own(5000)), Process(12, 10, "ssh", 2, Own(5001))];

        var tunnels = ActiveTunnels.Build(processes, new HashSet<int> { 5001 }, NoPurposes);

        Assert.Equal([ActiveTunnelState.LeftOver, ActiveTunnelState.InUse], tunnels.Select(tunnel => tunnel.State));
    }

    [Fact]
    public void A_younger_process_with_the_parents_id_is_not_the_parent()
    {
        var tunnels = ActiveTunnels.Build([Process(11, 10, "ssh", 1, Own(5000)), Process(10, 1, "notepad", 5)], new HashSet<int>(), NoPurposes);

        Assert.Equal((ActiveTunnelState.LeftOver, "An earlier launcher"), (tunnels[0].State, tunnels[0].UsedBy));
    }

    [Fact]
    public void Somebody_elses_tunnel_is_never_called_left_over()
    {
        var tunnel = Assert.Single(ActiveTunnels.Build([Process(11, 10, "ssh", 1, "-NL", "8080:web01:80", "jump01")], new HashSet<int>(), NoPurposes));

        Assert.Equal(("web01:80", "8080", ActiveTunnelState.Idle), (tunnel.Target, tunnel.LocalPort, tunnel.State));
    }

    [Fact]
    public void A_jump_says_which_program_uses_it()
    {
        var tunnel = Assert.Single(ActiveTunnels.Build(
            [
                Process(10, 1, "Code", 0),
                Process(11, 10, "ssh", 1, "-T", "-D", "4000", "dev-host-01", "sh"),
                Process(12, 11, "ssh", 2, "-W", "[dev-host-01.contoso.local]:22", "jump01")
            ], new HashSet<int>(), NoPurposes));

        Assert.Equal(("jump01", "dev-host-01.contoso.local:22", "", "VS Code, SSH to dev-host-01", ActiveTunnelState.InUse),
            (tunnel.Through, tunnel.Target, tunnel.LocalPort, tunnel.UsedBy, tunnel.State));
    }

    [Fact]
    public void A_jump_inside_a_tunnel_and_a_plain_ssh_are_not_listed()
    {
        var tunnels = ActiveTunnels.Build(
            [
                Process(11, 10, "ssh", 1, Own(5000)),
                Process(12, 11, "ssh", 2, "-W", "[jump01]:22", "jump02"),
                Process(13, 10, "ssh", 3, "dev-host-01")
            ], new HashSet<int>(), NoPurposes);

        Assert.Equal(11, Assert.Single(tunnels).ProcessId);
    }

    [Theory]
    [InlineData("5000:rds01:3389", "5000", "rds01:3389")]
    [InlineData("localhost:5000:rds01:3389", "5000", "rds01:3389")]
    [InlineData("[::1]:5000:[fd00::1]:3389", "5000", "[fd00::1]:3389")]
    public void Forwards_are_split(string forward, string port, string target) =>
        Assert.Equal((port, target), SshCommand.SplitForward(forward));

    [Fact]
    public void Options_of_the_remote_command_are_not_sshs()
    {
        var command = SshCommand.Parse(["-p", "2222", "dev-host-01", "-v", "tool", "-L", "x"]);

        Assert.Equal("dev-host-01", command.Destination);
        Assert.Empty(command.Forwards);
    }
}
