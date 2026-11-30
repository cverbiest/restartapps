using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace DevWorkspaceLauncher;

/// <summary>
/// Networks the launcher knows only by whether a host answers: a host reached through routes a script
/// adds, say. Each is a <see cref="NetworkInterfaceSettings"/> with a <see cref="NetworkInterfaceSettings.Host"/>,
/// shown with the interfaces and connected while the host answers.
/// </summary>
public static class HostChecks
{
    public const string IdPrefix = "host:";

    /// <summary>How long a ping or TCP connection may take before the host counts as not reachable.</summary>
    public static readonly TimeSpan Timeout = TimeSpan.FromSeconds(2);

    /// <summary>Adds a host check to <paramref name="config"/>; the caller saves.</summary>
    public static NetworkInterfaceSettings Add(ConfigurationFile config, string? name, string host, string? connect)
    {
        var settings = new NetworkInterfaceSettings
        {
            Id = IdPrefix + Guid.NewGuid().ToString("N"),
            Name = string.IsNullOrWhiteSpace(name) ? null : name.Trim(),
            Host = host.Trim(),
            Connect = string.IsNullOrWhiteSpace(connect) ? null : connect.Trim(),
            Kind = NetworkKind.Host,
            // Pinned, so the start page shows it while not reachable, ready to connect.
            Favorite = true
        };
        config.NetworkInterfaces.Add(settings);
        return settings;
    }

    /// <summary>
    /// Splits <c>name</c>, <c>name:port</c> or <c>[IPv6]:port</c> into host and port; null when it is none
    /// of those. A bare IPv6 address has no port.
    /// </summary>
    public static (string Host, int? Port)? Parse(string? target)
    {
        target = target?.Trim();
        if (string.IsNullOrEmpty(target) || target.Any(char.IsWhiteSpace))
        {
            return null;
        }

        if (target.StartsWith('['))
        {
            var close = target.IndexOf(']');
            if (close < 2)
            {
                return null;
            }

            var host = target[1..close];
            var rest = target[(close + 1)..];
            return rest.Length == 0 ? (host, null)
                : rest.StartsWith(':') && ParsePort(rest[1..]) is { } bracketPort ? (host, bracketPort)
                : null;
        }

        var colon = target.IndexOf(':');
        if (colon < 0 || colon != target.LastIndexOf(':'))
        {
            // No port, or an IPv6 address without brackets.
            return (target, null);
        }

        return colon > 0 && ParsePort(target[(colon + 1)..]) is { } port ? (target[..colon], port) : null;
    }

    private static int? ParsePort(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port is > 0 and <= 65535
            ? port
            : null;

    /// <summary>How <paramref name="host"/> is tried, for the details.</summary>
    public static string Method(string? host) => Parse(host) switch
    {
        null => "Not a valid host",
        { Port: { } port } => $"TCP connection to port {port}",
        _ => "Ping"
    };

    /// <summary>Tries the host of <paramref name="settings"/> and says whether it answered.</summary>
    public static async Task<NetworkInterfaceStatus> CheckAsync(NetworkInterfaceSettings settings)
    {
        IPAddress? address = null;
        var reachable = false;
        if (Parse(settings.Host) is var (host, port))
        {
            using var cancel = new CancellationTokenSource(Timeout);
            try
            {
                var addresses = IPAddress.TryParse(host, out var literal)
                    ? [literal]
                    : await Dns.GetHostAddressesAsync(host, cancel.Token);
                address = addresses.FirstOrDefault(candidate => candidate.AddressFamily == AddressFamily.InterNetwork)
                    ?? addresses.FirstOrDefault();
                if (address is not null)
                {
                    reachable = port is { } tcpPort
                        ? await ConnectsAsync(address, tcpPort, cancel.Token)
                        : await PingsAsync(address);
                }
            }
            catch (Exception ex) when (ex is SocketException or OperationCanceledException or PingException)
            {
                // Not found, or no answer in time: not reachable.
            }
        }

        return Status(settings, reachable, address);
    }

    /// <summary>What the start page shows for a host check, given the outcome of trying it.</summary>
    public static NetworkInterfaceStatus Status(NetworkInterfaceSettings settings, bool reachable, IPAddress? address) => new()
    {
        Id = settings.Id,
        Kind = NetworkKind.Host,
        InterfaceName = settings.Host ?? string.Empty,
        Description = Method(settings.Host),
        Connected = reachable,
        Host = settings.Host,
        IPv4 = address is { AddressFamily: AddressFamily.InterNetwork } ? [address.ToString()] : [],
        IPv6 = address is { AddressFamily: AddressFamily.InterNetworkV6 } ? [address.ToString()] : []
    };

    private static async Task<bool> PingsAsync(IPAddress address)
    {
        using var ping = new Ping();
        var reply = await ping.SendPingAsync(address, (int)Timeout.TotalMilliseconds);
        return reply.Status == IPStatus.Success;
    }

    private static async Task<bool> ConnectsAsync(IPAddress address, int port, CancellationToken cancel)
    {
        using var client = new TcpClient(address.AddressFamily);
        await client.ConnectAsync(address, port, cancel);
        return true;
    }
}
