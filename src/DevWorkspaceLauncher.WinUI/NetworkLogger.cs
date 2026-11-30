using Microsoft.UI.Dispatching;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// Logs networks connecting and disconnecting while the app runs, also while only the tray shows. The
/// first reading is the baseline; after that each Windows change event (several come per change, so
/// they are gathered for a moment) reads the networks again and logs what changed. Host checks raise
/// no event, so while there are any they are tried again every minute.
/// </summary>
internal static class NetworkLogger
{
    private static readonly TimeSpan Settle = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan HostCheckInterval = TimeSpan.FromMinutes(1);

    private static IReadOnlyList<NetworkInterfaceStatus>? _last;
    private static bool _reading;
    private static bool _again;

    /// <summary>Starts watching. Call once, on the UI thread, after the configuration loaded.</summary>
    public static void Attach(AppState state, DispatcherQueue dispatcher)
    {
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
                if (_last is not null)
                {
                    foreach (var line in NetworkChanges.Describe(_last, current, state.Config))
                    {
                        state.LogMessage(line);
                    }
                }

                _last = current;
            }
            while (_again);
        }
        catch (Exception ex)
        {
            // Not worded as a problem (TrayMenu.IsProblem): it would pop up from the tray on every retry.
            state.LogMessage($"Network status not read: {ex.Message}");
        }
        finally
        {
            _reading = false;
        }
    }
}
