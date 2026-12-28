using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace DevWorkspaceLauncher;

/// <summary>
/// A local port forwarded through an SSH host (<c>ssh -N -L</c>), so a computer that only that host
/// can reach - typically a Remote Desktop server behind it - is reachable on this one's loopback address.
/// ssh runs without a window and with <c>BatchMode</c>: it logs in with a key (Copy key on the SSH
/// hosts tab), never by asking for a password. Disposing it ends ssh.
/// </summary>
public sealed class SshTunnel : IDisposable
{
    /// <summary>How long ssh gets to log in and open the port.</summary>
    private static readonly TimeSpan OpenTimeout = TimeSpan.FromSeconds(30);

    /// <summary>How long the computer behind the tunnel gets to answer.</summary>
    private static readonly TimeSpan AnswerTimeout = TimeSpan.FromSeconds(15);

    private static readonly ConcurrentDictionary<int, string> PurposeById = new();

    /// <summary>What this app's open tunnels are for, by the id of their ssh process.</summary>
    internal static IReadOnlyDictionary<int, string> Purposes => PurposeById;

    private readonly Process _ssh;
    private readonly int _id;

    /// <summary>What ssh wrote to its error output; locked while used, as it is filled while ssh runs.</summary>
    private readonly List<string> _errors;

    private SshTunnel(Process ssh, List<string> errors, string alias, string localHost, int localPort)
    {
        _ssh = ssh;
        _id = ssh.Id;
        _errors = errors;
        Alias = alias;
        LocalHost = localHost;
        LocalPort = localPort;
    }

    /// <summary>The SSH host the tunnel goes through.</summary>
    public string Alias { get; }

    /// <summary>A name for the loopback address that says which computer is behind the tunnel.</summary>
    public string LocalHost { get; }

    public int LocalPort { get; }

    /// <summary>Where to connect instead of the target: <c>rds01.localhost:port</c>.</summary>
    public string LocalAddress => $"{LocalHost}:{LocalPort}";

    public bool IsOpen => !_ssh.HasExited;

    /// <summary>Says what the tunnel is for, for the overview (<see cref="ActiveTunnels"/>).</summary>
    public void SetPurpose(string purpose) => PurposeById[_id] = purpose;

    /// <summary>
    /// <c>rds01.localhost</c> for <c>rds01</c>: mstsc's full-screen connection bar shows the address it
    /// connects to and cannot be given another text, so the address carries the computer's name. Windows
    /// resolves names under <c>.localhost</c> to the loopback address by itself; where it does not, or for
    /// a host that does not fit in a name (IPv6), it is <c>127.0.0.1</c>.
    /// </summary>
    public static async Task<string> LocalHostForAsync(string targetHost, CancellationToken cancellation = default)
    {
        const string loopback = "127.0.0.1";
        var name = $"{targetHost.TrimEnd('.')}.localhost";
        if (Uri.CheckHostName(name) != UriHostNameType.Dns)
        {
            return loopback;
        }

        try
        {
            var addresses = await Dns.GetHostAddressesAsync(name, cancellation);
            return addresses.Length > 0 && addresses.All(IPAddress.IsLoopback) ? name : loopback;
        }
        catch (Exception ex) when (ex is SocketException or ArgumentException)
        {
            return loopback;
        }
    }

    /// <summary>
    /// The ssh arguments that forward <paramref name="localPort"/> on the loopback addresses (IPv4 and
    /// IPv6, as a <c>.localhost</c> name resolves to both) to
    /// <paramref name="targetHost"/>:<paramref name="targetPort"/> as the SSH host sees it.
    /// </summary>
    public static IReadOnlyList<string> Arguments(string alias, int localPort, string targetHost, int targetPort) =>
    [
        "-N",
        "-L", $"localhost:{localPort}:{ForwardHost(targetHost)}:{targetPort}",
        "-o", "ExitOnForwardFailure=yes",
        "-o", "BatchMode=yes",
        "-o", "ServerAliveInterval=30",
        alias
    ];

    /// <summary>An IPv6 address goes in brackets in a <c>-L</c> specification.</summary>
    private static string ForwardHost(string host) =>
        host.Contains(':') && !host.StartsWith('[') ? $"[{host}]" : host;

    /// <summary>
    /// Starts ssh and waits until the local port listens, which it does once ssh is logged in.
    /// Throws <see cref="SshTunnelException"/> with ssh's own message when it fails.
    /// </summary>
    /// <param name="shownHost">The computer's name for <see cref="LocalHost"/>, when the target is its address.</param>
    public static async Task<SshTunnel> OpenAsync(string alias, string targetHost, int targetPort, CancellationToken cancellation = default, string? shownHost = null)
    {
        if (!SshConfigDocument.IsValidAlias(alias))
        {
            throw new SshTunnelException($"'{alias}' is not an SSH host alias.");
        }

        var localHost = await LocalHostForAsync(shownHost ?? targetHost, cancellation);
        var localPort = FreePort();
        var start = new ProcessStartInfo("ssh.exe")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardError = true,
            RedirectStandardOutput = true
        };
        foreach (var argument in Arguments(alias, localPort, targetHost, targetPort))
        {
            start.ArgumentList.Add(argument);
        }

        Process ssh;
        try
        {
            ssh = Process.Start(start) ?? throw new SshTunnelException("ssh.exe did not start.");
        }
        catch (System.ComponentModel.Win32Exception ex)
        {
            throw new SshTunnelException($"Could not start ssh.exe: {ex.Message}. Install the Windows OpenSSH client.");
        }

        // Read all along, so a chatty ssh never blocks on a full pipe; the last lines explain a failure.
        var errors = new List<string>();
        ssh.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
            {
                lock (errors)
                {
                    errors.Add(e.Data.Trim());
                }
            }
        };
        ssh.OutputDataReceived += (_, _) => { };
        ssh.BeginErrorReadLine();
        ssh.BeginOutputReadLine();

        var tunnel = new SshTunnel(ssh, errors, alias, localHost, localPort);
        try
        {
            var deadline = DateTime.UtcNow + OpenTimeout;
            while (!IsListening(localPort))
            {
                if (ssh.HasExited)
                {
                    await ssh.WaitForExitAsync(cancellation); // flushes the error lines
                    string message;
                    lock (errors)
                    {
                        message = errors.Count > 0 ? string.Join(" ", errors.TakeLast(3)) : $"ssh ended with exit code {ssh.ExitCode}.";
                    }

                    throw new SshTunnelException(Explain(alias, message));
                }

                if (DateTime.UtcNow > deadline)
                {
                    throw new SshTunnelException($"ssh to {alias} did not open the tunnel within {OpenTimeout.TotalSeconds:0} seconds.");
                }

                await Task.Delay(200, cancellation);
            }

            return tunnel;
        }
        catch
        {
            tunnel.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Opens a tunnel to a Remote Desktop server and checks that it answers, so a computer that cannot be
    /// reached is reported with ssh's reason instead of mstsc's error code. A name the SSH host does not
    /// know is looked up on this computer (its hosts file, its DNS) and tried again by address.
    /// Throws <see cref="SshTunnelException"/> when the server does not answer.
    /// </summary>
    public static async Task<SshTunnel> OpenToRdpAsync(string alias, string targetHost, int targetPort, Action<string> log, CancellationToken cancellation = default)
    {
        var tunnel = await OpenAsync(alias, targetHost, targetPort, cancellation);
        try
        {
            var failure = await tunnel.WhyNoRdpAsync(cancellation);
            var target = targetHost;
            if (failure is not null && IsUnknownName(failure))
            {
                if (await AddressFromHereAsync(targetHost, cancellation) is not { } address)
                {
                    throw new SshTunnelException($"{alias} does not know the name {targetHost}, and neither does this computer. Use its IP address as the host.");
                }

                log($"{alias} does not know the name {targetHost}; using its address on this computer, {address}.");
                tunnel.Dispose();
                tunnel = await OpenAsync(alias, address, targetPort, cancellation, shownHost: targetHost);
                target = $"{targetHost} ({address})";
                failure = await tunnel.WhyNoRdpAsync(cancellation);
            }

            return failure is null
                ? tunnel
                : throw new SshTunnelException($"The SSH tunnel is open, but {alias} cannot reach {target} on port {targetPort}: {failure}");
        }
        catch
        {
            tunnel.Dispose();
            throw;
        }
    }

    /// <summary>Why Remote Desktop does not answer behind the tunnel; null when it does.</summary>
    private async Task<string?> WhyNoRdpAsync(CancellationToken cancellation)
    {
        var result = await RdpProbe.AskAsync(LocalHost, LocalPort, AnswerTimeout, cancellation);
        if (result == RdpProbeResult.Answered)
        {
            return null;
        }

        // ssh's message can arrive just after it closes the connection.
        for (var wait = 0; wait < 10; wait++)
        {
            lock (_errors)
            {
                if (ForwardFailure(_errors) is { } reason)
                {
                    return reason;
                }
            }

            if (result == RdpProbeResult.TimedOut)
            {
                break;
            }

            await Task.Delay(50, cancellation);
        }

        return result == RdpProbeResult.TimedOut
            ? $"no answer within {AnswerTimeout.TotalSeconds:0} seconds. Is it on?"
            : "the connection was closed without an answer from Remote Desktop.";
    }

    /// <summary>
    /// The reason in ssh's message about a connection it could not forward, such as
    /// <c>channel 2: open failed: connect failed: No route to host</c>; null when there is none.
    /// </summary>
    public static string? ForwardFailure(IEnumerable<string> messages)
    {
        const string marker = "open failed: ";
        const string connect = "connect failed: ";
        if (messages.LastOrDefault(line => line.Contains(marker, StringComparison.Ordinal)) is not { } message)
        {
            return null;
        }

        var reason = message[(message.IndexOf(marker, StringComparison.Ordinal) + marker.Length)..].Trim();
        return reason.StartsWith(connect, StringComparison.Ordinal) ? reason[connect.Length..] : reason;
    }

    /// <summary>Whether the SSH host could not look the name up, in the words of Linux, macOS or Windows.</summary>
    public static bool IsUnknownName(string reason) =>
        new[]
        {
            "Name or service not known", "No address associated with hostname", "Temporary failure in name resolution",
            "Name does not resolve", "nodename nor servname provided", "No such host is known", "unknown host"
        }.Any(text => reason.Contains(text, StringComparison.OrdinalIgnoreCase));

    /// <summary>The computer's IPv4 address as this computer knows it; null when it does not.</summary>
    private static async Task<string?> AddressFromHereAsync(string host, CancellationToken cancellation)
    {
        try
        {
            var addresses = await Dns.GetHostAddressesAsync(host, AddressFamily.InterNetwork, cancellation);
            return addresses.FirstOrDefault(address => !IPAddress.IsLoopback(address))?.ToString();
        }
        catch (Exception ex) when (ex is SocketException or ArgumentException)
        {
            return null;
        }
    }

    /// <summary>Ends ssh once <paramref name="process"/> (the mstsc using the tunnel) exits.</summary>
    public async Task CloseWhenExitedAsync(Process process)
    {
        try
        {
            await process.WaitForExitAsync().ConfigureAwait(false);
        }
        finally
        {
            Dispose();
        }
    }

    public void Dispose()
    {
        PurposeById.TryRemove(_id, out _);
        try
        {
            if (!_ssh.HasExited)
            {
                _ssh.Kill(entireProcessTree: true);
            }
        }
        catch (InvalidOperationException)
        {
            // Exited meanwhile.
        }

        _ssh.Dispose();
    }

    /// <summary>A free port on the loopback address, as Windows hands one out.</summary>
    private static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        try
        {
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
        finally
        {
            listener.Stop();
        }
    }

    /// <summary>
    /// Whether something listens on the port. Asked of Windows rather than by connecting, which would
    /// make ssh open a connection to the target for nothing.
    /// </summary>
    private static bool IsListening(int port) =>
        IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Any(endpoint => endpoint.Port == port);

    /// <summary>ssh's message, with what to do about the usual causes.</summary>
    public static string Explain(string alias, string message)
    {
        if (message.Contains("Permission denied", StringComparison.OrdinalIgnoreCase))
        {
            return $"ssh could not log in to {alias} without a password ({message}). Use Copy key on the SSH hosts tab, then try again.";
        }

        if (message.Contains("Host key verification failed", StringComparison.OrdinalIgnoreCase))
        {
            return $"{alias} is not a known host yet ({message}). Connect to it once from the SSH hosts tab to accept its key, then try again.";
        }

        return $"ssh to {alias} failed: {message}";
    }
}

public sealed class SshTunnelException(string message) : Exception(message);
