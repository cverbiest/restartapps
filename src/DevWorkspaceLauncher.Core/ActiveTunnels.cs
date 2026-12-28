using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;

namespace DevWorkspaceLauncher;

public enum ActiveTunnelState
{
    InUse,

    /// <summary>Open, but nothing is connected to it now, such as an RDP window whose session dropped.</summary>
    Idle,

    /// <summary>The launcher that opened it is gone and nothing uses it: nobody will close it.</summary>
    LeftOver
}

/// <summary>An ssh on this computer that carries a connection to another computer.</summary>
/// <param name="Through">The SSH host it goes through.</param>
/// <param name="Target">The computer and port behind it.</param>
/// <param name="LocalPort">The port on this computer that leads there; empty for a jump (<c>ProxyJump</c>), which has none.</param>
/// <param name="UsedBy">The RDP session or program it is for; empty when that cannot be told.</param>
public sealed record ActiveTunnel(int ProcessId, DateTime Started, string Through, string Target, string LocalPort, string UsedBy, ActiveTunnelState State);

/// <summary>A process as far as <see cref="ActiveTunnels"/> needs it.</summary>
/// <param name="Name">Without ".exe".</param>
/// <param name="Arguments">Without the program itself; empty for anything but ssh.</param>
public sealed record TunnelProcess(int Id, int ParentId, string Name, DateTime Started, IReadOnlyList<string> Arguments);

/// <summary>What an ssh command line says about tunnels.</summary>
public sealed record SshCommand(string Destination, IReadOnlyList<string> Forwards, string? Jump, bool IsLaunchers)
{
    /// <summary>ssh's options that take a value.</summary>
    private const string WithValue = "BbcDEeFIiJLlmOoPpQRSWw";

    public static SshCommand Parse(IReadOnlyList<string> arguments)
    {
        string? destination = null, jump = null;
        var forwards = new List<string>();
        var options = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var noCommand = false;

        for (var i = 0; i < arguments.Count; i++)
        {
            var argument = arguments[i];
            if (argument.Length < 2 || argument[0] != '-')
            {
                if (destination is not null)
                {
                    break; // the remote command, with options of its own
                }

                destination = argument;
                continue;
            }

            // Flags can be combined, the last one with a value: -NL 8080:web01:80.
            for (var at = 1; at < argument.Length; at++)
            {
                var flag = argument[at];
                noCommand |= flag == 'N';
                if (!WithValue.Contains(flag))
                {
                    continue;
                }

                var value = at + 1 < argument.Length ? argument[(at + 1)..] : ++i < arguments.Count ? arguments[i] : string.Empty;
                switch (flag)
                {
                    case 'L': forwards.Add(value); break;
                    case 'W': jump = value; break;
                    case 'o': options.Add(value); break;
                }

                break;
            }
        }

        // The way SshTunnel starts it; nobody types this combination.
        var launchers = noCommand && forwards.Count == 1 && options.Contains("ExitOnForwardFailure=yes") && options.Contains("BatchMode=yes");
        return new SshCommand(destination ?? string.Empty, forwards, jump, launchers);
    }

    /// <summary>The local port and the target of a <c>-L</c> value, <c>[address:]port:host:hostport</c>.</summary>
    public static (string LocalPort, string Target) SplitForward(string forward)
    {
        var parts = new List<string>();
        var start = 0;
        var inBrackets = false;
        for (var i = 0; i < forward.Length; i++)
        {
            inBrackets = forward[i] switch { '[' => true, ']' => false, _ => inBrackets };
            if (forward[i] == ':' && !inBrackets)
            {
                parts.Add(forward[start..i]);
                start = i + 1;
            }
        }

        parts.Add(forward[start..]);
        return parts.Count >= 3 ? (parts[^3], $"{parts[^2]}:{parts[^1]}") : (string.Empty, forward);
    }
}

/// <summary>
/// The SSH tunnels open on this computer, whoever opened them: read from the running ssh processes, so
/// those of an earlier launcher and of VS Code or a terminal are there too. Port forwards
/// (<c>ssh -L</c>) and jumps (<c>ssh -W</c>, which ssh starts for ProxyJump) count as tunnels.
/// </summary>
public static class ActiveTunnels
{
    private const string Ssh = "ssh";
    private const string Launcher = "DevWorkspaceLauncher";

    /// <summary>The open tunnels, oldest first. Takes a moment: not for the UI thread.</summary>
    public static IReadOnlyList<ActiveTunnel> Read()
    {
        var connected = new HashSet<int>();
        try
        {
            connected.UnionWith(IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpConnections()
                .Where(connection => connection.State == TcpState.Established && IPAddress.IsLoopback(connection.RemoteEndPoint.Address))
                .Select(connection => connection.RemoteEndPoint.Port));
        }
        catch (NetworkInformationException)
        {
            // Then none looks used; the tunnels are still worth listing.
        }

        return Build(Processes(), connected, SshTunnel.Purposes);
    }

    /// <param name="connectedPorts">The loopback ports something is connected to.</param>
    /// <param name="purposes">What this app opened its own tunnels for, by process id.</param>
    public static IReadOnlyList<ActiveTunnel> Build(
        IReadOnlyList<TunnelProcess> processes, IReadOnlySet<int> connectedPorts, IReadOnlyDictionary<int, string> purposes)
    {
        var byId = processes.ToDictionary(process => process.Id);
        var tunnels = new List<ActiveTunnel>();

        // Windows reuses process ids: a parent that is younger than its child is another process.
        TunnelProcess? ParentOf(TunnelProcess process) =>
            byId.TryGetValue(process.ParentId, out var parent) && parent.Started <= process.Started ? parent : null;

        foreach (var process in processes.Where(process => IsSsh(process)))
        {
            var command = SshCommand.Parse(process.Arguments);
            var parent = ParentOf(process);
            if (command.Forwards.Count > 0)
            {
                var forwards = command.Forwards.Select(SshCommand.SplitForward).ToList();
                var inUse = forwards.Any(forward => int.TryParse(forward.LocalPort, out var port) && connectedPorts.Contains(port));
                var purpose = purposes.GetValueOrDefault(process.Id);
                tunnels.Add(new ActiveTunnel(process.Id, process.Started, command.Destination,
                    string.Join(", ", forwards.Select(forward => forward.Target)),
                    string.Join(", ", forwards.Select(forward => forward.LocalPort)),
                    purpose ?? (parent is not null ? ProgramName(parent.Name) : command.IsLaunchers ? "An earlier launcher" : string.Empty),
                    inUse ? ActiveTunnelState.InUse
                        : command.IsLaunchers && parent is null ? ActiveTunnelState.LeftOver
                        : ActiveTunnelState.Idle));
            }
            else if (command.Jump is { } target)
            {
                var ssh = parent is not null && IsSsh(parent) ? SshCommand.Parse(parent.Arguments) : null;
                if (ssh?.Forwards.Count > 0)
                {
                    continue; // part of that tunnel, which is listed itself
                }

                var program = parent;
                while (program is not null && IsSsh(program))
                {
                    program = ParentOf(program);
                }

                var uses = new[] { program is null ? null : ProgramName(program.Name), ssh is null ? null : $"SSH to {ssh.Destination}" };
                tunnels.Add(new ActiveTunnel(process.Id, process.Started, command.Destination, target.Replace("[", string.Empty).Replace("]", string.Empty),
                    string.Empty, string.Join(", ", uses.OfType<string>()), parent is null ? ActiveTunnelState.Idle : ActiveTunnelState.InUse));
            }
        }

        return tunnels.OrderBy(tunnel => tunnel.Started).ToList();
    }

    /// <summary>
    /// Ends the ssh of each tunnel. One that ended meanwhile is fine; a process that merely got its id is
    /// left alone. Returns how many were closed.
    /// </summary>
    public static int Close(IEnumerable<ActiveTunnel> tunnels, Action<string> log)
    {
        var closed = 0;
        foreach (var tunnel in tunnels)
        {
            var what = $"the SSH tunnel to {tunnel.Target} through {tunnel.Through}";
            try
            {
                using var process = Process.GetProcessById(tunnel.ProcessId);
                if (!string.Equals(process.ProcessName, Ssh, StringComparison.OrdinalIgnoreCase) || process.StartTime != tunnel.Started)
                {
                    continue;
                }

                process.Kill(entireProcessTree: true);
                closed++;
                log($"Closed {what}.");
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                // Ended by itself.
            }
            catch (Exception ex) when (ex is Win32Exception or AggregateException)
            {
                log($"Could not close {what}: {ex.Message}");
            }
        }

        return closed;
    }

    private static bool IsSsh(TunnelProcess process) => string.Equals(process.Name, Ssh, StringComparison.OrdinalIgnoreCase);

    private static string ProgramName(string process) => process.ToLowerInvariant() switch
    {
        "code" => "VS Code",
        "wezterm-gui" or "wezterm" or "wezterm-mux-server" => "WezTerm",
        "windowsterminal" => "Windows Terminal",
        _ when process.StartsWith(Launcher, StringComparison.OrdinalIgnoreCase) => "The launcher",
        _ => process
    };

    /// <summary>Every ssh that can be looked at, and the processes that started them.</summary>
    private static List<TunnelProcess> Processes()
    {
        var found = new Dictionary<int, TunnelProcess>();
        foreach (var process in Process.GetProcessesByName(Ssh))
        {
            using (process)
            {
                Add(process);
            }
        }

        // From each ssh up to the first program that is not one.
        var parents = new Queue<int>(found.Values.Select(process => process.ParentId));
        while (parents.TryDequeue(out var id))
        {
            if (found.ContainsKey(id))
            {
                continue;
            }

            try
            {
                using var process = Process.GetProcessById(id);
                Add(process);
            }
            catch (ArgumentException)
            {
                // Gone.
            }
        }

        return [.. found.Values];

        void Add(Process process)
        {
            try
            {
                var isSsh = string.Equals(process.ProcessName, Ssh, StringComparison.OrdinalIgnoreCase);
                found[process.Id] = new TunnelProcess(process.Id, ProcessDetails.ParentId(process.Handle), process.ProcessName, process.StartTime,
                    isSsh ? ProcessDetails.Arguments(process.Handle) : []);
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                // Ended meanwhile, or not ours to look at.
            }
        }
    }

    /// <summary>What <see cref="Process"/> does not tell: the parent and the command line.</summary>
    private static class ProcessDetails
    {
        private const int BasicInformation = 0;
        private const int CommandLineInformation = 60;

        public static int ParentId(IntPtr process)
        {
            var information = new IntPtr[6];
            var status = NtQueryInformationProcess(process, BasicInformation, information, information.Length * IntPtr.Size, out _);
            return status == 0 ? (int)information[5] : 0;
        }

        public static IReadOnlyList<string> Arguments(IntPtr process)
        {
            _ = NtQueryInformationProcess(process, CommandLineInformation, IntPtr.Zero, 0, out var size);
            if (size <= 0)
            {
                return [];
            }

            // A UNICODE_STRING (length, maximum length, pointer) followed by its text.
            var buffer = Marshal.AllocHGlobal(size);
            try
            {
                if (NtQueryInformationProcess(process, CommandLineInformation, buffer, size, out _) != 0)
                {
                    return [];
                }

                var text = Marshal.PtrToStringUni(Marshal.ReadIntPtr(buffer, IntPtr.Size), (ushort)Marshal.ReadInt16(buffer) / 2);
                return text.Length == 0 ? [] : Split(text);
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        private static string[] Split(string commandLine)
        {
            var list = CommandLineToArgvW(commandLine, out var count);
            if (list == IntPtr.Zero)
            {
                return [];
            }

            try
            {
                return Enumerable.Range(1, Math.Max(0, count - 1))
                    .Select(index => Marshal.PtrToStringUni(Marshal.ReadIntPtr(list, index * IntPtr.Size)) ?? string.Empty)
                    .ToArray();
            }
            finally
            {
                LocalFree(list);
            }
        }

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(IntPtr process, int informationClass, [Out] IntPtr[] information, int size, out int needed);

        [DllImport("ntdll.dll")]
        private static extern int NtQueryInformationProcess(IntPtr process, int informationClass, IntPtr information, int size, out int needed);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr CommandLineToArgvW(string commandLine, out int count);

        [DllImport("kernel32.dll")]
        private static extern IntPtr LocalFree(IntPtr memory);
    }
}
