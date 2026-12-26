namespace DevWorkspaceLauncher;

/// <summary>
/// The launcher's own part of the ssh configuration: a file next to <c>~/.ssh/config</c>, included by it,
/// that gives each SSH host whose network is in SSH tunnel mode its jump host. Programs that run ssh
/// themselves (VS Code's Remote-SSH, git, a terminal) then follow the network's mode, also when they
/// reconnect while the launcher is not running. The user's file only gets the Include line.
/// </summary>
public static class SshTunnelConfig
{
    public const string FileName = "devworkspacelauncher.conf";

    private const string IncludeLine = $"Include \"{FileName}\"";

    /// <summary>The SSH hosts that go through another one because of their network's mode, with that one.</summary>
    public static IReadOnlyList<(string Alias, string Jump)> Jumps(ConfigurationFile config, IReadOnlyList<SshHostEntry> hosts)
    {
        var jumps = new List<(string, string)>();
        foreach (var host in hosts)
        {
            if (NetworkRequirements.SshJumpFor(config, host.Alias, host.ProxyJump) is { } jump
                && SshConfigDocument.IsValidAlias(host.Alias)
                && SshConfigDocument.IsValidAlias(jump)
                && !Loops(config, hosts, host.Alias))
            {
                jumps.Add((host.Alias, jump));
            }
        }

        return jumps;
    }

    /// <summary>What the file holds. ssh uses the first value it finds, so hosts with their own ProxyJump are left out.</summary>
    public static string Text(IReadOnlyList<(string Alias, string Jump)> jumps)
    {
        var lines = new List<string>
        {
            $"# Written by {AppIdentity.DisplayName}; changes made here are lost.",
            "# SSH hosts whose network is in SSH tunnel mode, and the host they go through."
        };
        foreach (var (alias, jump) in jumps)
        {
            lines.Add(string.Empty);
            lines.Add($"Host {alias}");
            lines.Add($"    ProxyJump {jump}");
        }

        return string.Join(Environment.NewLine, lines) + Environment.NewLine;
    }

    /// <summary>
    /// Brings the file up to date with the networks' modes, and adds the Include line to
    /// <c>~/.ssh/config</c> the first time a host needs it. True when that file was changed. Only call it
    /// with a configuration that was loaded: an empty one takes every jump host away.
    /// </summary>
    public static bool Update(ConfigurationFile config, Action<string> log) => Update(config, SshConfigStore.FilePath, log);

    internal static bool Update(ConfigurationFile config, string sshConfigPath, Action<string> log)
    {
        var path = Path.Combine(Path.GetDirectoryName(sshConfigPath)!, FileName);
        try
        {
            var snapshot = SshConfigStore.Load(sshConfigPath);
            var jumps = Jumps(config, snapshot.Document.Hosts);
            var exists = File.Exists(path);
            if (!exists && jumps.Count == 0)
            {
                return false;
            }

            var text = Text(jumps);
            if (!exists || File.ReadAllText(path) != text)
            {
                Write(path, text, exists);
                log(jumps.Count == 0
                    ? "SSH hosts connect directly again, also from VS Code and other programs."
                    : $"SSH tunnels for VS Code and other programs: {string.Join(", ", jumps.Select(jump => $"{jump.Alias} through {jump.Jump}"))}.");
            }

            if (jumps.Count == 0 || IsIncluded(snapshot.Text))
            {
                return false;
            }

            var newLine = snapshot.Text.Contains("\r\n") ? "\r\n" : "\n";
            SshConfigStore.Save(sshConfigPath, snapshot.Text, $"{IncludeLine}{newLine}{newLine}{snapshot.Text}");
            log($"Added '{IncludeLine}' to {sshConfigPath}.");
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log($"Could not update the SSH tunnels for VS Code in {path}: {ex.Message}");
            return false;
        }
    }

    /// <summary>Whether the file is included before the first Host or Match; after one, it would count for that host only.</summary>
    private static bool IsIncluded(string sshConfig) =>
        sshConfig.Split('\n')
            .Select(line => line.Trim())
            .TakeWhile(line => !IsKeyword(line, "Host") && !IsKeyword(line, "Match"))
            .Any(line => IsKeyword(line, "Include") && line.Contains(FileName, StringComparison.OrdinalIgnoreCase));

    private static bool IsKeyword(string line, string keyword) =>
        line.StartsWith(keyword, StringComparison.OrdinalIgnoreCase)
        && line.Length > keyword.Length && (char.IsWhiteSpace(line[keyword.Length]) || line[keyword.Length] == '=');

    /// <summary>
    /// Whether the jump hosts of <paramref name="alias"/> lead back to one already passed. ssh does not
    /// notice that: it would start itself again and again.
    /// </summary>
    private static bool Loops(ConfigurationFile config, IReadOnlyList<SshHostEntry> hosts, string alias)
    {
        var passed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (var current = alias; current is not null;)
        {
            if (!passed.Add(current))
            {
                return true;
            }

            var own = hosts.FirstOrDefault(host => string.Equals(host.Alias, current, StringComparison.OrdinalIgnoreCase))?.ProxyJump;
            current = own is null ? NetworkRequirements.SshJumpFor(config, current, null) : FirstHost(own);
        }

        return false;
    }

    /// <summary>The host ssh connects to first for a ProxyJump value such as <c>alex@jump01:22,jump02</c>.</summary>
    private static string FirstHost(string proxyJump)
    {
        var first = proxyJump.Split(',')[0].Trim();
        first = first[(first.LastIndexOf('@') + 1)..];
        return first.Split(':')[0];
    }

    /// <summary>Through a temporary file, so ssh never reads half a file.</summary>
    private static void Write(string path, string text, bool exists)
    {
        var temporary = $"{path}.{Guid.NewGuid():N}.tmp";
        File.WriteAllText(temporary, text);
        if (exists)
        {
            File.Replace(temporary, path, destinationBackupFileName: null);
        }
        else
        {
            File.Move(temporary, path);
        }
    }
}
