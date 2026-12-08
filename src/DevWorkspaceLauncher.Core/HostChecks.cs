using System.Globalization;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace DevWorkspaceLauncher;

/// <summary>How a host check tries its host.</summary>
public enum HostCheckMethod
{
    /// <summary>An ICMP echo; blocked by many firewalls.</summary>
    Ping,

    /// <summary>A TCP connection to a port, closed as soon as it is made: no login, no credentials.</summary>
    Tcp,

    /// <summary>An HTTP(S) request; any response counts, whatever its status.</summary>
    Http
}

/// <summary>
/// What a host check's <see cref="NetworkInterfaceSettings.Host"/> says: <c>host</c> is a ping,
/// <c>host:port</c> a TCP connection, an <c>http://</c> or <c>https://</c> URL a request.
/// </summary>
public sealed record HostCheckTarget(HostCheckMethod Method, string Host, int? Port = null, Uri? Url = null)
{
    /// <summary>As it is stored in the settings.</summary>
    public override string ToString() => Method switch
    {
        HostCheckMethod.Http => Url!.OriginalString,
        HostCheckMethod.Tcp => Host.Contains(':') ? $"[{Host}]:{Port}" : $"{Host}:{Port}",
        _ => Host
    };
}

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

    /// <summary>How long an HTTP(S) request may take: longer, for the TLS handshake and a proxy.</summary>
    public static readonly TimeSpan HttpTimeout = TimeSpan.FromSeconds(5);

    /// <summary>Well-known ports the TCP choice offers, with what usually listens there.</summary>
    public static IReadOnlyList<(int Port, string Service)> CommonPorts { get; } =
    [
        (22, "SSH"), (3389, "RDP"), (443, "HTTPS"), (80, "HTTP"), (445, "SMB"), (5985, "WinRM")
    ];

    /// <summary>
    /// What <paramref name="target"/> says to try: a ping, a TCP port or an HTTP(S) request; null when it is
    /// none of those. See <see cref="Parse"/> for host and port.
    /// </summary>
    public static HostCheckTarget? ParseTarget(string? target)
    {
        target = target?.Trim();
        if (target is not null
            && (target.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || target.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
        {
            return Uri.TryCreate(target, UriKind.Absolute, out var url) && url.Host.Length > 0 && !target.Any(char.IsWhiteSpace)
                ? new HostCheckTarget(HostCheckMethod.Http, url.IdnHost.Trim('[', ']'), url.Port, url)
                : null;
        }

        return Parse(target) switch
        {
            null => null,
            { Port: { } port } parsed => new HostCheckTarget(HostCheckMethod.Tcp, parsed.Host, port),
            var parsed => new HostCheckTarget(HostCheckMethod.Ping, parsed.Value.Host)
        };
    }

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
    public static string Method(string? host) => ParseTarget(host) switch
    {
        null => "Not a valid host",
        { Method: HostCheckMethod.Http, Url: { } url } => $"{url.Scheme.ToUpperInvariant()} request (any response counts)",
        { Method: HostCheckMethod.Tcp, Port: { } port } => $"TCP connection to port {port}",
        _ => "Ping"
    };

    /// <summary>Tries the host of <paramref name="settings"/> and says whether it answered.</summary>
    public static async Task<NetworkInterfaceStatus> CheckAsync(NetworkInterfaceSettings settings)
    {
        IPAddress? address = null;
        var reachable = false;
        if (ParseTarget(settings.Host) is { } target)
        {
            using var cancel = new CancellationTokenSource(target.Method == HostCheckMethod.Http ? HttpTimeout : Timeout);
            try
            {
                address = await ResolveAsync(target.Host, cancel.Token);
                reachable = target.Method switch
                {
                    // Sent even when the name does not resolve here: a proxy may resolve it.
                    HostCheckMethod.Http => await RespondsAsync(target.Url!, cancel.Token),
                    _ when address is null => false,
                    HostCheckMethod.Tcp => await ConnectsAsync(address, target.Port!.Value, cancel.Token),
                    _ => await PingsAsync(address)
                };
            }
            catch (Exception ex) when (ex is SocketException or OperationCanceledException or PingException or HttpRequestException)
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

    /// <summary>The host's address, IPv4 preferred; null when the name does not resolve.</summary>
    private static async Task<IPAddress?> ResolveAsync(string host, CancellationToken cancel)
    {
        if (IPAddress.TryParse(host, out var literal))
        {
            return literal;
        }

        try
        {
            var addresses = await Dns.GetHostAddressesAsync(host, cancel);
            return addresses.FirstOrDefault(candidate => candidate.AddressFamily == AddressFamily.InterNetwork)
                ?? addresses.FirstOrDefault();
        }
        catch (SocketException)
        {
            return null;
        }
    }

    /// <summary>
    /// One client for every request. Redirects are not followed and any certificate is accepted: any answer
    /// at all - a 401, a 404, a self-signed certificate - shows the network is there. Only a HEAD request is
    /// sent, and nothing of the response is read beyond its headers.
    /// </summary>
    private static readonly HttpClient Http = new(new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        PooledConnectionLifetime = TimeSpan.Zero,
        SslOptions = { RemoteCertificateValidationCallback = (_, _, _, _) => true }
    })
    {
        Timeout = System.Threading.Timeout.InfiniteTimeSpan
    };

    private static async Task<bool> RespondsAsync(Uri url, CancellationToken cancel)
    {
        using var request = new HttpRequestMessage(HttpMethod.Head, url);
        using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel);
        return true;
    }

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
