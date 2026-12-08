using Microsoft.UI.Dispatching;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// Logs networks connecting and disconnecting while the app runs, also while only the tray shows. The
/// first reading is the baseline, logged as one line; after that each Windows change event (several come per change, so
/// they are gathered for a moment) reads the networks again and logs what changed. Host checks raise
/// no event, so while there are any they are tried again every minute.
/// </summary>
internal static class NetworkLogger
{
    private static readonly TimeSpan Settle = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan HostCheckInterval = TimeSpan.FromMinutes(1);

    private static IReadOnlyList<NetworkInterfaceStatus>? _last;
    private static AppState? _state;
    private static bool _reading;
    private static bool _again;

    /// <summary>Starts watching. Call once, on the UI thread, after the configuration loaded.</summary>
    public static void Attach(AppState state, DispatcherQueue dispatcher)
    {
        _state = state;
        var settle = dispatcher.CreateTimer();
        settle.Interval = Settle;
        settle.IsRepeating = false;
        settle.Tick += (_, _) => Read(state);
        NetworkStatus.Changed += (_, _) => dispatcher.TryEnqueue(() =>
        {
            settle.Stop();
            settle.Start();
        });

        var hostChecks = dispatcher.CreateTimer();
        hostChecks.Interval = HostCheckInterval;
        hostChecks.Tick += (_, _) =>
        {
            if (state.Config.NetworkInterfaces.Any(settings => settings.IsHostCheck))
            {
                Read(state);
            }
        };
        hostChecks.Start();

        Read(state);
    }

    /// <summary>
    /// Reads the networks again now, on the UI thread: after a host check was added, changed or deleted,
    /// so its outcome is logged without waiting for the next minute.
    /// </summary>
    public static void ReadNow()
    {
        if (_state is not null)
        {
            Read(_state);
        }
    }

    /// <summary>Reads the networks off the UI thread and logs the changes; one reading at a time.</summary>
    private static async void Read(AppState state)
    {
        if (_reading)
        {
            _again = true;
            return;
        }

        _reading = true;
        try
        {
            do
            {
                _again = false;
                var settings = state.Config.NetworkInterfaces.ToList();
                var current = await Task.Run(() => NetworkStatus.CurrentAsync(settings));
                if (_last is null)
                {
                    state.LogMessage(LogCategory.Network, NetworkChanges.Summary(current, state.Config));
                }
                else
                {
                    foreach (var line in NetworkChanges.Describe(_last, current, state.Config))
                    {
                        state.LogMessage(LogCategory.Network, line);
                    }
                }

                _last = current;
            }
            while (_again);
        }
        catch (Exception ex)
        {
            // Not worded as a problem (LogEntry.IsProblem): it would pop up from the tray on every retry.
            state.LogMessage(LogCategory.Network, $"Network status not read: {ex.Message}");
        }
        finally
        {
            _reading = false;
        }
    }
}
