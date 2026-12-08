using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// Checks the networks that what is about to be launched needs. For one that is not there it asks:
/// connect it first (with the network's "Connect with" action, then wait for it), continue anyway, or
/// cancel. Without a way to connect it, it says so; continuing is always possible.
/// </summary>
internal static class NetworkGate
{
    /// <summary>True to go ahead with the launch, false when the user cancelled.</summary>
    public static async Task<bool> CheckAsync(AppState state, IReadOnlyList<NetworkNeed> needs)
    {
        foreach (var network in needs.GroupBy(need => need.NetworkId, StringComparer.OrdinalIgnoreCase))
        {
            if (await NetworkRequirements.IsAvailableAsync(state.Config, network.Key))
            {
                continue;
            }

            var items = network.Select(need => need.Item).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (!await NetworkPromptWindow.AskAsync(state, network.Key, items))
            {
                state.LogMessage(LogCategory.Network, $"Cancelled {string.Join(", ", items)}: {NetworkRequirements.NameOf(state.Config, network.Key)} is not available.");
                return false;
            }
        }

        return true;
    }
}

/// <summary>The question <see cref="NetworkGate"/> asks for one network that is not there.</summary>
internal sealed class NetworkPromptWindow : Window
{
    private const int LogicalWidth = 480;
    private const int LogicalHeight = 230;

    /// <summary>How long Connect waits for the network before asking again.</summary>
    private static readonly TimeSpan WaitLimit = TimeSpan.FromMinutes(2);

    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    /// <summary>How long to keep checking after a connect script ended without the network being there.</summary>
    private static readonly TimeSpan AfterScriptLimit = TimeSpan.FromSeconds(20);

    private readonly AppState _state;
    private readonly string _networkId;
    private readonly string _networkName;
    private readonly IReadOnlyList<string> _items;
    private readonly TaskCompletionSource<bool> _answer = new();
    private readonly CancellationTokenSource _closed = new();

    private readonly ProgressRing _progress = new() { Width = 20, Height = 20, IsActive = true };
    private readonly FontIcon _warning = new() { Glyph = "", FontSize = 20 };
    private readonly TextBlock _heading = new() { FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _message = new() { TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true };
    private readonly Button _connect = new() { Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
    private readonly Button _continue = new() { Content = "Continue anyway" };
    private readonly Button _cancel = new() { Content = "Cancel" };

    /// <summary>Asks about <paramref name="networkId"/>; true to go ahead (it connected, or continue anyway).</summary>
    public static Task<bool> AskAsync(AppState state, string networkId, IReadOnlyList<string> items)
    {
        var window = new NetworkPromptWindow(state, networkId, items);
        window.Activate();
        return window._answer.Task;
    }

    private NetworkPromptWindow(AppState state, string networkId, IReadOnlyList<string> items)
    {
        _state = state;
        _networkId = networkId;
        _networkName = NetworkRequirements.NameOf(state.Config, networkId);
        _items = items;

        Title = $"{_networkName} - network needed";
        SystemBackdrop = new MicaBackdrop();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsAlwaysOnTop = true;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
        }

        _warning.Foreground = (Brush)Application.Current.Resources["SystemFillColorCautionBrush"];
        _connect.Click += (_, _) => Connect();
        _continue.Click += (_, _) => Answer(true);
        _cancel.Click += (_, _) => Answer(false);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(_connect);
        buttons.Children.Add(_continue);
        buttons.Children.Add(_cancel);

        var heading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        heading.Children.Add(_progress);
        heading.Children.Add(_warning);
        heading.Children.Add(_heading);

        var root = new Grid { Padding = new Thickness(20), RowSpacing = 12 };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        var message = new ScrollViewer { Content = _message, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Grid.SetRow(message, 1);
        Grid.SetRow(buttons, 2);
        root.Children.Add(heading);
        root.Children.Add(message);
        root.Children.Add(buttons);
        Content = root;

        Place();
        ShowQuestion(stillMissing: false);

        // Closing the window is Cancel.
        Closed += (_, _) =>
        {
            _closed.Cancel();
            _answer.TrySetResult(false);
        };
    }

    /// <summary>The action that connects the network: its "Connect with" action, when that exists.</summary>
    private ActionConfiguration? ConnectAction =>
        NetworkInterfaceSettings.Find(_state.Config, _networkId)?.Connect is { } name
            ? _state.Config.Actions.FirstOrDefault(action => string.Equals(action.Name, name, StringComparison.OrdinalIgnoreCase))
            : null;

    /// <summary>A Windows VPN connection without such an action still connects with its own dialog.</summary>
    private string? VpnEntry => _networkId.StartsWith("vpn:", StringComparison.OrdinalIgnoreCase) ? _networkId[4..] : null;

    /// <param name="why">Why it is asked again, instead of the usual line; null the first time.</param>
    private void ShowQuestion(bool stillMissing, string? why = null)
    {
        _progress.Visibility = Visibility.Collapsed;
        _warning.Visibility = Visibility.Visible;
        _heading.Text = stillMissing ? $"{_networkName} is still not available" : $"{_networkName} is not available";

        var needs = $"{string.Join(", ", _items)} {(_items.Count == 1 ? "needs" : "need")} {_networkName}, which is not connected now.";
        var connectWith = NetworkInterfaceSettings.Find(_state.Config, _networkId)?.Connect;
        if (ConnectAction is { } action)
        {
            _connect.Content = $"Connect with {action.Name}";
            _connect.Visibility = Visibility.Visible;
            _message.Text = stillMissing
                ? $"{why ?? $"It did not connect within {WaitLimit.TotalMinutes:0} minutes."} {needs}"
                : $"{needs} Connect it first, or continue anyway.";
        }
        else if (VpnEntry is { } entry)
        {
            _connect.Content = "Connect...";
            _connect.Visibility = Visibility.Visible;
            _message.Text = $"{needs} Connect opens the Windows dialog for the VPN connection '{entry}'.";
        }
        else
        {
            _connect.Visibility = Visibility.Collapsed;
            _message.Text = connectWith is not null
                ? $"{needs}\n\nIts \"Connect with\" action '{connectWith}' does not exist any more, so the launcher cannot connect it. Set another one in the network's details on the start page."
                : $"{needs}\n\nNo \"Connect with\" action is set for it, so the launcher cannot connect it. Set one in the network's details on the start page.";
        }

        _continue.Content = "Continue anyway";
        _cancel.Content = "Cancel";
    }

    /// <summary>
    /// Runs the connect action, then waits for the network; the launch goes ahead once it is there. A
    /// script (run by pwsh, cmd and the like) is waited for until it ends first, since it may make the
    /// network reachable before it has finished setting everything up.
    /// </summary>
    private async void Connect()
    {
        System.Diagnostics.Process? script = null;
        if (ConnectAction is ApplicationAction { IsTracked: false } app)
        {
            script = AppController.StartAndReturnProcess(app, _state.Logger(LogCategory.Network));
            if (script is null)
            {
                // Not started (the UAC prompt cancelled, say); the log says why.
                ShowQuestion(stillMissing: false);
                return;
            }
        }
        else if (ConnectAction is { } action)
        {
            _state.RunAction(action);
        }
        else if (VpnEntry is { } entry)
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("rasphone.exe", $"-d \"{entry}\"") { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                _state.LogMessage(LogCategory.Network, $"Could not open the VPN dialog for {entry}: {ex.Message}");
            }
        }

        _progress.Visibility = Visibility.Visible;
        _warning.Visibility = Visibility.Collapsed;
        _connect.Visibility = Visibility.Collapsed;
        _continue.Content = "Continue now";

        if (script is not null)
        {
            using (script)
            {
                var scriptName = ConnectAction?.Name ?? "the script";
                _heading.Text = $"Waiting for {scriptName} to finish...";
                _message.Text = $"{string.Join(", ", _items)} will start when {scriptName} has ended and {_networkName} is there. If the script asks something or waits for a key, answer it in its window.";
                try
                {
                    await script.WaitForExitAsync(_closed.Token);
                }
                catch (OperationCanceledException)
                {
                    return;
                }

                if (_answer.Task.IsCompleted)
                {
                    return;
                }

                _state.LogMessage(LogCategory.Network, $"{scriptName} finished{ExitCodeText(script)}.");
                NetworkStatus.RecheckSoon();
                if (await NetworkRequirements.IsAvailableAsync(_state.Config, _networkId))
                {
                    _state.LogMessage(LogCategory.Network, $"{_networkName} is available.");
                    Answer(true);
                    return;
                }

                // Give what the script set off a moment, then ask: running it again is the user's call.
                if (!await WaitForNetworkAsync(AfterScriptLimit) && !_answer.Task.IsCompleted)
                {
                    ShowQuestion(stillMissing: true, $"{scriptName} finished{ExitCodeText(script)}, but {_networkName} is still not there.");
                }

                return;
            }
        }

        NetworkStatus.RecheckSoon();
        _heading.Text = $"Waiting for {_networkName}...";
        _message.Text = $"{string.Join(", ", _items)} will start as soon as {_networkName} is there (checked every {PollInterval.TotalSeconds:0} seconds).";
        if (!await WaitForNetworkAsync(WaitLimit) && !_answer.Task.IsCompleted)
        {
            ShowQuestion(stillMissing: true);
        }
    }

    /// <summary>
    /// Checks the network every <see cref="PollInterval"/> until it is there (then answers to go ahead) or
    /// <paramref name="limit"/> has passed. True when it answered, or the window was answered or closed meanwhile.
    /// </summary>
    private async Task<bool> WaitForNetworkAsync(TimeSpan limit)
    {
        var deadline = DateTime.UtcNow + limit;
        try
        {
            while (DateTime.UtcNow < deadline)
            {
                await Task.Delay(PollInterval, _closed.Token);
                if (_answer.Task.IsCompleted)
                {
                    return true;
                }

                if (await NetworkRequirements.IsAvailableAsync(_state.Config, _networkId))
                {
                    _state.LogMessage(LogCategory.Network, $"{_networkName} is available.");
                    Answer(true);
                    return true;
                }
            }
        }
        catch (OperationCanceledException)
        {
            return true;
        }

        return false;
    }

    /// <summary>" (exit code 1)" for a script that failed; empty when it succeeded or the code is unknown.</summary>
    private static string ExitCodeText(System.Diagnostics.Process process)
    {
        try
        {
            return process.ExitCode == 0 ? string.Empty : $" (exit code {process.ExitCode})";
        }
        catch (InvalidOperationException)
        {
            return string.Empty;
        }
    }

    private void Answer(bool goAhead)
    {
        _answer.TrySetResult(goAhead);
        Close();
    }

    /// <summary>Centred on the display the mouse is on, where the click that launched it was.</summary>
    private void Place()
    {
        var scale = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)) / 96.0;
        GetCursorPos(out var cursor);
        var area = DisplayArea.GetFromPoint(new Windows.Graphics.PointInt32(cursor.X, cursor.Y), DisplayAreaFallback.Primary).WorkArea;
        var width = Math.Min((int)(LogicalWidth * scale), area.Width);
        var height = Math.Min((int)(LogicalHeight * scale), area.Height);
        AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(
            area.X + (area.Width - width) / 2,
            area.Y + (area.Height - height) / 2,
            width,
            height));
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct Point
    {
        public int X;
        public int Y;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern bool GetCursorPos(out Point point);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);
}
