using System.Diagnostics;

namespace DevWorkspaceLauncher;

/// <summary>How an attempt to connect ended.</summary>
/// <param name="Message">Why it failed; null when connected.</param>
/// <param name="Fix">What would solve it, when the launcher knows.</param>
/// <param name="ErrorIsShowing">mstsc still shows its own error; <see cref="RdpConnection.DismissError"/> closes it.</param>
public sealed record RdpConnectResult(RdpConnectOutcome Outcome, string? Message = null, RdpFix Fix = RdpFix.None, bool ErrorIsShowing = false);

/// <summary>
/// One saved session being connected: picks the SSH tunnel it goes through, opens it, starts mstsc and
/// waits for the session. It can be tried again, also through another SSH host or directly. Disposing
/// it ends what a failed or abandoned attempt left behind, never a session that is up.
/// </summary>
/// <param name="config">The configuration as it is now, so a retry uses the session as it is saved then.</param>
/// <param name="sshTunnel">The SSH host to go through for this connection; null uses the session's own setting.</param>
public sealed class RdpConnection(Func<ConfigurationFile> config, RdpSession session, Action<string> log, string? sshTunnel = null) : IDisposable
{
    private static readonly List<Task> Running = [];

    private string? _chosenTunnel = sshTunnel;
    private bool _direct;

    /// <summary>The tunnel of the attempt under way, until mstsc has it.</summary>
    private SshTunnel? _pendingTunnel;

    /// <summary>The mstsc that failed and still shows its error.</summary>
    private Process? _failedMstsc;

    /// <summary>The session as it is saved now; as it was given when it no longer is.</summary>
    public RdpSession Session => config().RdpSessions.FirstOrDefault(candidate =>
        string.Equals(candidate.Name, session.Name, StringComparison.OrdinalIgnoreCase)) ?? session;

    /// <summary>The SSH host the next attempt goes through; null for a direct connection.</summary>
    public string? TunnelHost => _direct ? null : config().SshTunnelFor(Session, _chosenTunnel);

    /// <summary>Goes through <paramref name="alias"/> from the next attempt on, whatever the session's own setting.</summary>
    public void UseTunnel(string alias)
    {
        _chosenTunnel = alias;
        _direct = false;
    }

    /// <summary>Connects without a tunnel from the next attempt on, whatever the session's own setting.</summary>
    public void UseNoTunnel()
    {
        _chosenTunnel = null;
        _direct = true;
    }

    /// <summary>
    /// Launches the session and waits until it is up or has failed; a failure is logged and returned, not
    /// thrown. Cancelling only stops the waiting: an mstsc that was started carries on by itself.
    /// </summary>
    /// <param name="progress">Told what is being waited for before mstsc starts, and null once it is mstsc.</param>
    public async Task<RdpConnectResult> ConnectAsync(Action<string?>? progress = null, CancellationToken cancellation = default)
    {
        RdpConnectResult result;
        try
        {
            var mstsc = await LaunchAsync(progress, cancellation);
            var outcome = await RdpLauncher.WaitForConnectionAsync(mstsc, cancellation);
            if (outcome == RdpConnectOutcome.Connected)
            {
                return new RdpConnectResult(outcome);
            }

            if (outcome == RdpConnectOutcome.Failed)
            {
                _failedMstsc = mstsc;
            }

            result = outcome == RdpConnectOutcome.Failed
                ? new RdpConnectResult(outcome, "Remote Desktop could not connect; its message says why.", ErrorIsShowing: true)
                : new RdpConnectResult(outcome, "mstsc closed before the session was connected.");
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            result = new RdpConnectResult(RdpConnectOutcome.Failed, ex.Message, (ex as RdpLaunchException)?.Fix ?? RdpFix.None);
        }

        log($"Could not connect to '{session.Name}': {result.Message}");
        return result;
    }

    /// <summary>
    /// Opens the tunnel when there is one and starts mstsc, without waiting for the session. Throws when
    /// either fails.
    /// </summary>
    public async Task<Process> LaunchAsync(Action<string?>? progress = null, CancellationToken cancellation = default)
    {
        DismissError();
        EndPendingTunnel();
        try
        {
            var current = Session;
            var settings = RdpResolver.Resolve(config(), current);
            var shownHost = settings.Host;
            var tunnelHost = TunnelHost;

            // The title says how a computer that is not on the local network is reached.
            var via = tunnelHost is not null ? $"SSH tunnel via {tunnelHost}"
                : current.Network is { } network ? $"via {NetworkRequirements.NameOf(config(), network)}"
                : null;
            if (tunnelHost is not null)
            {
                progress?.Invoke($"Opening an SSH tunnel through {tunnelHost}...");
                var (host, port) = RdpResolver.SplitHost(settings.Host ?? string.Empty);
                _pendingTunnel = await SshTunnel.OpenToRdpAsync(tunnelHost, host, port, log, cancellation);
                cancellation.ThrowIfCancellationRequested();
                _pendingTunnel.SetPurpose($"RDP session {current.Name}");
                log($"SSH tunnel to {current.Name} through {tunnelHost} on {_pendingTunnel.LocalAddress}.");
                settings.Host = _pendingTunnel.LocalAddress;
            }

            progress?.Invoke(null);
            var (mstsc, cleanup) = RdpLauncher.Launch(settings, current.Name, log, shownHost, via);
            KeepTrack(cleanup);
            if (_pendingTunnel is { } tunnel)
            {
                // From here the tunnel lives as long as this mstsc, whether this connection is kept or not.
                _pendingTunnel = null;
                KeepTrack(tunnel.CloseWhenExitedAsync(mstsc));
            }

            return mstsc;
        }
        catch
        {
            EndPendingTunnel();
            throw;
        }
    }

    /// <summary>
    /// Completes when every session launched so far has ended and been cleaned up after: its SSH tunnel
    /// closed, its temporary credential removed. An app without a tray waits for it before it exits. Needs no UI thread.
    /// </summary>
    public static Task WhenSessionsEndAsync()
    {
        lock (Running)
        {
            return Task.WhenAll(Running);
        }
    }

    /// <summary>Closes the mstsc that is still showing why it could not connect.</summary>
    public void DismissError()
    {
        if (_failedMstsc is { } mstsc)
        {
            _failedMstsc = null;
            RdpLauncher.Dismiss(mstsc);
        }
    }

    public void Dispose()
    {
        DismissError();
        EndPendingTunnel();
    }

    private void EndPendingTunnel()
    {
        _pendingTunnel?.Dispose();
        _pendingTunnel = null;
    }

    private static void KeepTrack(Task task)
    {
        lock (Running)
        {
            Running.RemoveAll(done => done.IsCompleted);
            Running.Add(task);
        }
    }
}
