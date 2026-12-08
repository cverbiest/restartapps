namespace DevWorkspaceLauncher;

/// <summary>What changed between two readings of the networks, as log lines.</summary>
public static class NetworkChanges
{
    /// <summary>
    /// One line per network that connected or disconnected (became reachable or not, for a host check),
    /// lost or regained the internet, or got another address. A network that is gone from
    /// <paramref name="after"/> counts as disconnected; a new one is only mentioned when it is connected.
    /// </summary>
    public static IReadOnlyList<string> Describe(
        IReadOnlyList<NetworkInterfaceStatus> before, IReadOnlyList<NetworkInterfaceStatus> after, ConfigurationFile config)
    {
        var lines = new List<string>();
        foreach (var now in after)
        {
            var then = before.FirstOrDefault(status => SameId(status, now));
            var name = Label(now, config);
            if (now.Connected != (then?.Connected ?? false))
            {
                // Disconnected, it has no network name any more: say which one it was.
                lines.Add(now.Connected ? $"{name} {Connected(now)}{Address(now)}." : $"{Label(then ?? now, config)} {Disconnected(now)}.");
            }
            else if (now.Connected && then is not null)
            {
                if (now.Internet != then.Internet && now.Internet is not null && then.Internet is not null)
                {
                    lines.Add(now.Internet == true ? $"{name} has internet access again." : $"{name} has no internet access.");
                }

                if (now.Kind != NetworkKind.Host && now.PrimaryAddress != then.PrimaryAddress)
                {
                    lines.Add(now.PrimaryAddress is null ? $"{name} has no address." : $"{name} address changed to {now.PrimaryAddress}.");
                }
            }
        }

        foreach (var gone in before.Where(then => then.Connected && !after.Any(now => SameId(now, then))))
        {
            lines.Add($"{Label(gone, config)} {Disconnected(gone)}.");
        }

        return lines;
    }

    /// <summary>
    /// The first reading as one line: the connected networks, and every host check reachable or not. Later
    /// lines only say what changed, so without it a check already reachable at start-up never shows.
    /// </summary>
    public static string Summary(IReadOnlyList<NetworkInterfaceStatus> current, ConfigurationFile config)
    {
        var parts = current.Where(status => status.Connected || status.Kind == NetworkKind.Host)
            .Select(status => $"{Label(status, config)} {(status.Connected ? Connected(status) + Address(status) : Disconnected(status))}")
            .ToList();
        return parts.Count == 0 ? "Networks: none connected." : $"Networks: {string.Join("; ", parts)}.";
    }

    private static bool SameId(NetworkInterfaceStatus a, NetworkInterfaceStatus b) =>
        string.Equals(a.Id, b.Id, StringComparison.OrdinalIgnoreCase);

    private static string Label(NetworkInterfaceStatus status, ConfigurationFile config) =>
        $"{status.KindText} {status.DisplayName(NetworkInterfaceSettings.Find(config, status.Id))}";

    private static string Connected(NetworkInterfaceStatus status) => status.Kind == NetworkKind.Host
        ? "is reachable"
        : status.Internet == false ? "connected (no internet)" : "connected";

    private static string Disconnected(NetworkInterfaceStatus status) =>
        status.Kind == NetworkKind.Host ? "is not reachable" : "disconnected";

    private static string Address(NetworkInterfaceStatus status) =>
        status.Kind != NetworkKind.Host && status.PrimaryAddress is { } address ? $", {address}" : string.Empty;
}
