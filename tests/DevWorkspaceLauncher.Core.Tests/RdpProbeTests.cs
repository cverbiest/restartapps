using System.Net;
using System.Net.Sockets;

namespace DevWorkspaceLauncher.Tests;

public class RdpProbeTests
{
    /// <summary>Probes a server on this computer that reads the request and then does <paramref name="answer"/>.</summary>
    private static async Task<RdpProbeResult> Probe(Func<NetworkStream, Task> answer, TimeSpan timeout)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var probe = RdpProbe.AskAsync("127.0.0.1", ((IPEndPoint)listener.LocalEndpoint).Port, timeout);
        using var client = await listener.AcceptTcpClientAsync();
        await client.GetStream().ReadExactlyAsync(new byte[19]);
        await answer(client.GetStream());
        client.Close();
        return await probe;
    }

    [Fact]
    public async Task A_remote_desktop_server_answers()
    {
        Assert.Equal(RdpProbeResult.Answered, await Probe(
            stream => stream.WriteAsync(new byte[] { 3, 0, 0, 19, 14, 0xD0 }).AsTask(), TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task Something_else_on_the_port_is_not_remote_desktop()
    {
        Assert.Equal(RdpProbeResult.Closed, await Probe(
            stream => stream.WriteAsync("SSH-2.0"u8.ToArray()).AsTask(), TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task A_connection_closed_without_an_answer_is_what_ssh_does_when_it_cannot_reach_the_computer()
    {
        Assert.Equal(RdpProbeResult.Closed, await Probe(_ => Task.CompletedTask, TimeSpan.FromSeconds(10)));
    }

    [Fact]
    public async Task Gives_up_when_nothing_comes_back()
    {
        Assert.Equal(RdpProbeResult.TimedOut, await Probe(_ => Task.Delay(1000), TimeSpan.FromMilliseconds(300)));
    }

    [Fact]
    public async Task Cancelling_is_not_an_answer()
    {
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            RdpProbe.AskAsync("127.0.0.1", 9, TimeSpan.FromSeconds(10), cancelled.Token));
    }
}
