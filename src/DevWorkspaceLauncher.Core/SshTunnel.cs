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

    private readonly Process _ssh;

    private SshTunnel(Process ssh, string alias, string localHost, int localPort)
    {
        _ssh = ssh;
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
    public static async Task<SshTunnel> OpenAsync(string alias, string targetHost, int targetPort, CancellationToken cancellation = default)
    {
        if (!SshConfigDocument.IsValidAlias(alias))
        {
            throw new SshTunnelException($"'{alias}' is not an SSH host alias.");
        }

        var localHost = await LocalHostForAsync(targetHost, cancellation);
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

        var tunnel = new SshTunnel(ssh, alias, localHost, localPort);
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
