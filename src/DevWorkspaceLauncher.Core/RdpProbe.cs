using System.Net.Sockets;

namespace DevWorkspaceLauncher;

public enum RdpProbeResult
{
    /// <summary>A Remote Desktop server answered.</summary>
    Answered,

    /// <summary>The connection was refused or closed without an answer.</summary>
    Closed,

    /// <summary>Nothing came back in time.</summary>
    TimedOut
}

/// <summary>
/// Asks a computer whether Remote Desktop answers, with the first message of an RDP connection. Needed
/// behind an SSH tunnel, where connecting says nothing: ssh accepts the connection on this computer
/// before it tries to reach the other one.
/// </summary>
public static class RdpProbe
{
    /// <summary>A connection request (X.224, MS-RDPBCGR 2.2.1.1) that offers TLS and CredSSP. It logs in nobody.</summary>
    private static readonly byte[] ConnectionRequest =
        [3, 0, 0, 19, 14, 0xE0, 0, 0, 0, 0, 0, 1, 0, 8, 0, 3, 0, 0, 0];

    public static async Task<RdpProbeResult> AskAsync(string host, int port, TimeSpan timeout, CancellationToken cancellation = default)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(timeout);
        try
        {
            using var client = new TcpClient();
            await client.ConnectAsync(host, port, limit.Token);
            var stream = client.GetStream();
            await stream.WriteAsync(ConnectionRequest, limit.Token);

            // Every answer starts with the TPKT version, 3; anything else is not Remote Desktop.
            var answer = new byte[1];
            return await stream.ReadAsync(answer, limit.Token) == 1 && answer[0] == 3
                ? RdpProbeResult.Answered
                : RdpProbeResult.Closed;
        }
        catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
        {
            return RdpProbeResult.TimedOut;
        }
        catch (Exception ex) when (ex is SocketException or IOException)
        {
            return RdpProbeResult.Closed;
        }
    }
}
