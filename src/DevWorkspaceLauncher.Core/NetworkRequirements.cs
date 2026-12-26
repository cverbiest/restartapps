using System.Text;
using System.Text.Json;

namespace DevWorkspaceLauncher;

/// <summary>A network one item needs: <paramref name="Item"/> as the prompt names it, the network by its id.</summary>
public sealed record NetworkNeed(string Item, string NetworkId);

/// <summary>
/// Which network an RDP session, SSH host or VS Code workspace needs, and whether it is there. A network
/// is named by its id (<see cref="NetworkInterfaceSettings.Id"/>): an adapter, a Windows VPN connection
/// or a host check. A workspace on an SSH host needs what that host needs, unless it names a network itself.
/// </summary>
public static class NetworkRequirements
{
    public static string? For(RdpSession session) => session.Network;

    /// <summary>
    /// What connecting <paramref name="session"/> needs: through an SSH tunnel (<paramref name="chosen"/>, its
    /// own, or its network's tunnel mode) the SSH host's network, else its own.
    /// </summary>
    public static string? ForRdpConnection(ConfigurationFile config, RdpSession session, string? chosen = null) =>
        config.SshTunnelFor(session, chosen) is { } tunnel ? Through(config, tunnel) : session.Network;

    /// <summary>
    /// The SSH host to jump through (<c>ssh -J</c>) to reach <paramref name="alias"/>: its network's, when
    /// that is in SSH tunnel mode. Null when the host has its own ProxyJump in ~/.ssh/config, which wins.
    /// </summary>
    public static string? SshJumpFor(ConfigurationFile config, string alias, string? ownProxyJump) =>
        ownProxyJump is null && config.NetworkTunnel(ForSshHost(config, alias)) is { } jump
            && !string.Equals(jump, alias, StringComparison.OrdinalIgnoreCase)
            ? jump
            : null;

    /// <summary>
    /// What connecting to the SSH host <paramref name="alias"/> needs: its network, or, when that is in SSH
    /// tunnel mode, what the SSH host it goes through needs.
    /// </summary>
    public static string? ForSshConnection(ConfigurationFile config, string alias, string? ownProxyJump)
    {
        var network = ForSshHost(config, alias);
        if (config.NetworkTunnel(network) is null)
        {
            return network;
        }

        return SshJumpFor(config, alias, ownProxyJump) is { } jump ? Through(config, jump) : null;
    }

    /// <summary>
    /// The network a tunnel through <paramref name="sshHost"/> needs: that host's own, unless that one is
    /// in SSH tunnel mode too (it is then not something to connect here).
    /// </summary>
    private static string? Through(ConfigurationFile config, string sshHost) =>
        ForSshHost(config, sshHost) is { } network && config.NetworkTunnel(network) is null ? network : null;

    public static string? ForSshHost(ConfigurationFile config, string alias) =>
        config.SshHosts.FirstOrDefault(settings => string.Equals(settings.Alias, alias, StringComparison.OrdinalIgnoreCase))?.Network;

    /// <summary>The network set for the workspace, else that of the SSH host it is on; for showing it.</summary>
    public static string? OfWorkspace(ConfigurationFile config, string uri) =>
        OwnForWorkspace(config, uri) ?? (SshAlias(uri) is { } alias ? ForSshHost(config, alias) : null);

    /// <summary>
    /// What opening the workspace needs: its network, or, when it is on an SSH host that is reached through
    /// another one because that network is in SSH tunnel mode (<see cref="SshTunnelConfig"/>), what that one needs.
    /// </summary>
    /// <param name="proxyJumpOf">An SSH host's own ProxyJump in ~/.ssh/config, which wins over its network's SSH tunnel mode.</param>
    public static string? ForWorkspace(ConfigurationFile config, string uri, Func<string, string?>? proxyJumpOf = null)
    {
        var network = OfWorkspace(config, uri);
        return SshAlias(uri) is { } alias && IsId(ForSshHost(config, alias), network ?? string.Empty)
            ? ForSshConnection(config, alias, proxyJumpOf?.Invoke(alias))
            : network;
    }

    public static string? OwnForWorkspace(ConfigurationFile config, string uri) =>
        config.Workspaces.FirstOrDefault(favorite => string.Equals(favorite.Uri, uri, StringComparison.OrdinalIgnoreCase))?.Network;

    /// <summary>What opening the workspaces needs. Leave out open ones: focusing a window needs no network.</summary>
    public static IReadOnlyList<NetworkNeed> ForWorkspaces(ConfigurationFile config, IEnumerable<(string Uri, string Name)> workspaces, Func<string, string?>? proxyJumpOf = null) =>
        workspaces
            .Select(workspace => (workspace.Name, Network: ForWorkspace(config, workspace.Uri, proxyJumpOf)))
            .Where(need => need.Network is not null)
            .Select(need => new NetworkNeed(need.Name, need.Network!))
            .ToList();

    /// <summary>What an activity's connects and opens need; closing and stopping need no network.</summary>
    /// <param name="proxyJumpOf">An SSH host's own ProxyJump in ~/.ssh/config, which wins over its network's SSH tunnel mode.</param>
    public static IReadOnlyList<NetworkNeed> ForActivity(ConfigurationFile config, Activity activity, Func<string, string?>? proxyJumpOf = null)
    {
        var needs = new List<NetworkNeed>();
        foreach (var item in activity.Workspaces.Where(item => item.Action == WorkspaceAction.Open))
        {
            if (ForWorkspace(config, item.Uri, proxyJumpOf) is { } network)
            {
                var name = config.Workspaces.FirstOrDefault(favorite => string.Equals(favorite.Uri, item.Uri, StringComparison.OrdinalIgnoreCase))?.Name
                    ?? VsCodeUri.Describe(item.Uri).DisplayName;
                needs.Add(new NetworkNeed(name, network));
            }
        }

        foreach (var item in activity.RdpSessions)
        {
            if (config.RdpSessions.FirstOrDefault(session => string.Equals(session.Name, item.Name, StringComparison.OrdinalIgnoreCase)) is { } session
                && ForRdpConnection(config, session) is { } network)
            {
                needs.Add(new NetworkNeed(session.Name, network));
            }
        }

        foreach (var item in activity.SshHosts)
        {
            if (ForSshConnection(config, item.Name, proxyJumpOf?.Invoke(item.Name)) is { } network)
            {
                needs.Add(new NetworkNeed(item.Name, network));
            }
        }

        return needs;
    }

    /// <summary>Whether anything needs the network <paramref name="id"/>, so its settings are kept.</summary>
    public static bool IsUsed(ConfigurationFile config, string id) =>
        config.RdpSessions.Any(session => IsId(session.Network, id))
        || config.SshHosts.Any(settings => IsId(settings.Network, id))
        || config.Workspaces.Any(favorite => IsId(favorite.Network, id));

    /// <summary>Drops the network <paramref name="id"/> from everything that needs it (it was deleted).</summary>
    public static void Forget(ConfigurationFile config, string id)
    {
        foreach (var session in config.RdpSessions.Where(session => IsId(session.Network, id)))
        {
            session.Network = null;
        }

        foreach (var settings in config.SshHosts.Where(settings => IsId(settings.Network, id)))
        {
            settings.Network = null;
        }

        foreach (var favorite in config.Workspaces.Where(favorite => IsId(favorite.Network, id)))
        {
            favorite.Network = null;
        }
    }

    /// <summary>
    /// Makes sure the network has settings, remembering its kind and name, so it is still listed (and
    /// can be named in a prompt) while its adapter is gone - a VPN adapter only exists while connected.
    /// </summary>
    public static void Remember(ConfigurationFile config, NetworkInterfaceStatus status)
    {
        if (NetworkInterfaceSettings.Find(config, status.Id) is { } settings)
        {
            if (!settings.IsHostCheck)
            {
                settings.Kind = status.Kind;
                settings.Interface = status.InterfaceName;
            }

            return;
        }

        config.NetworkInterfaces.Add(new NetworkInterfaceSettings
        {
            Id = status.Id,
            Kind = status.Kind,
            Interface = status.InterfaceName
        });
    }

    /// <summary>
    /// Removes the settings <see cref="Remember"/> added once nothing needs them any more: those that
    /// say nothing else (no name, hidden flag, connect action, host or SSH tunnel).
    /// </summary>
    public static void Tidy(ConfigurationFile config) =>
        config.NetworkInterfaces.RemoveAll(settings => settings.Name is null && !settings.Hidden && !settings.Favorite && settings.Connect is null
            && !settings.IsHostCheck && settings.SshTunnel is null && !IsUsed(config, settings.Id));

    /// <summary>The network's name for a prompt: its display name, else the adapter's, else the id.</summary>
    public static string NameOf(ConfigurationFile config, string id) =>
        NetworkInterfaceSettings.Find(config, id) is { } settings
            ? settings.Name ?? settings.Host ?? settings.Interface ?? id
            : id.StartsWith("vpn:", StringComparison.OrdinalIgnoreCase) ? id[4..] : id;

    /// <summary>Whether the network is there now: the adapter connected, or the host check's host answering.</summary>
    public static async Task<bool> IsAvailableAsync(ConfigurationFile config, string id)
    {
        if (NetworkInterfaceSettings.Find(config, id) is { IsHostCheck: true } hostCheck)
        {
            return (await HostChecks.CheckAsync(hostCheck)).Connected;
        }

        return await Task.Run(() => NetworkInterfaces.Read(_ => null)
            .Any(status => status.Connected && string.Equals(status.Id, id, StringComparison.OrdinalIgnoreCase)));
    }

    /// <summary>
    /// The SSH host of a <c>vscode-remote://ssh-remote+…</c> URI, null for any other. VS Code writes the
    /// host plainly, or as hex-encoded JSON with a <c>hostName</c>, and usually the plus as <c>%2B</c>.
    /// </summary>
    public static string? SshAlias(string uri)
    {
        const string Scheme = "vscode-remote://";
        const string Remote = "ssh-remote+";
        if (!uri.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var authority = uri[Scheme.Length..];
        var end = authority.IndexOf('/');
        authority = Uri.UnescapeDataString(end < 0 ? authority : authority[..end]);
        if (!authority.StartsWith(Remote, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        authority = authority[Remote.Length..];
        if (authority.Length > 2 && authority.Length % 2 == 0 && authority.StartsWith("7b", StringComparison.OrdinalIgnoreCase)
            && authority.All(Uri.IsHexDigit))
        {
            try
            {
                var json = Encoding.UTF8.GetString(Convert.FromHexString(authority));
                using var document = JsonDocument.Parse(json);
                if (document.RootElement.TryGetProperty("hostName", out var hostName) && hostName.GetString() is { Length: > 0 } host)
                {
                    return host;
                }
            }
            catch (Exception ex) when (ex is FormatException or JsonException or InvalidOperationException)
            {
            }
        }

        return authority.Length > 0 ? authority : null;
    }

    private static bool IsId(string? network, string id) => string.Equals(network, id, StringComparison.OrdinalIgnoreCase);
}
