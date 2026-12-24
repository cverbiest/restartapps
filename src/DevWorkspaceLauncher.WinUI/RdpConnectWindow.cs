using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// A small always-on-top window for one RDP connection. It says it is connecting and closes itself once
/// the session is up; when the connection fails it stays with the reason, Retry and Close, a button
/// for the fix when there is one, and (with SSH tunnels on) a retry through an SSH host. It shows from
/// the tray too, while the main window is hidden.
/// </summary>
internal sealed class RdpConnectWindow : Window
{
    private const int LogicalWidth = 460;
    private const int LogicalHeight = 200;
    private const int Gap = 12;

    /// <summary>The windows showing, oldest first; each new one goes below the last.</summary>
    private static readonly List<RdpConnectWindow> Showing = [];

    private readonly AppState _state;
    private readonly RdpSession _session;
    private readonly RdpConnection _connection;
    private readonly CancellationTokenSource _closed = new();

    private readonly ProgressRing _progress = new() { Width = 20, Height = 20, IsActive = true };
    private readonly FontIcon _failed = new() { Glyph = "", FontSize = 20, Foreground = new SolidColorBrush(Microsoft.UI.Colors.IndianRed) };
    private readonly TextBlock _heading = new() { FontWeight = Microsoft.UI.Text.FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
    private readonly TextBlock _message = new() { TextWrapping = TextWrapping.Wrap, IsTextSelectionEnabled = true };
    private readonly Button _fix = new();
    private readonly Button _retry = new() { Content = "Retry", Style = (Style)Application.Current.Resources["AccentButtonStyle"] };
    private readonly Button _close = new() { Content = "Close" };
    private readonly DropDownButton _tunnel = new();

    private const string Waiting = "This closes when the session is connected.";

    private RdpFix _shownFix;

    /// <summary>
    /// Connects to <paramref name="session"/>, showing the window while it does. With
    /// <paramref name="sshTunnel"/>, it goes through that SSH host instead of the session's own setting.
    /// </summary>
    public static void Connect(AppState state, RdpSession session, string? sshTunnel = null)
    {
        var window = new RdpConnectWindow(state, session, sshTunnel);
        window.Activate();
        window.Attempt();
    }

    private RdpConnectWindow(AppState state, RdpSession session, string? sshTunnel)
    {
        _state = state;
        _session = session;
        _connection = new RdpConnection(() => state.Config, session, state.Logger(LogCategory.Rdp), sshTunnel);

        Title = $"{session.Name} - Remote Desktop";
        SystemBackdrop = new MicaBackdrop();
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico"));
        AppWindow.IsShownInSwitchers = false;
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.IsAlwaysOnTop = true;
            presenter.IsResizable = false;
            presenter.IsMaximizable = false;
            presenter.IsMinimizable = false;
        }

        _fix.Click += (_, _) => ApplyFix();
        _retry.Click += (_, _) => Attempt();
        _close.Click += (_, _) => Close();
        _tunnel.Content = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            Spacing = 8,
            Children = { SshTunnelDialog.CreateIcon(14), new TextBlock { Text = "Via SSH tunnel" } }
        };
        ToolTipService.SetToolTip(_tunnel, "Retry through an SSH host that can reach the computer; the one used last is ticked.");
        var tunnelMenu = new MenuFlyout { Placement = Microsoft.UI.Xaml.Controls.Primitives.FlyoutPlacementMode.Top };
        tunnelMenu.Opening += (_, _) => FillTunnelMenu(tunnelMenu);
        _tunnel.Flyout = tunnelMenu;

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        buttons.Children.Add(_fix);
        buttons.Children.Add(_tunnel);
        buttons.Children.Add(_retry);
        buttons.Children.Add(_close);

        var heading = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        heading.Children.Add(_progress);
        heading.Children.Add(_failed);
        heading.Children.Add(_heading);

        var root = new Grid { Padding = new Thickness(20), RowSpacing = 12 };
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        root.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        root.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        Grid.SetRow(_message, 1);
        Grid.SetRow(buttons, 2);
        root.Children.Add(heading);
        root.Children.Add(_message);
        root.Children.Add(buttons);
        Content = root;

        Place();
        Showing.Add(this);
        Closed += (_, _) =>
        {
            _closed.Cancel();
            _connection.Dispose();
            Showing.Remove(this);
        };
    }

    /// <summary>
    /// Top left of the primary monitor's working area, clear of the middle where mstsc asks for
    /// credentials and shows its own errors; below the windows already showing.
    /// </summary>
    private void Place()
    {
        var scale = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)) / 96.0;
        var width = (int)(LogicalWidth * scale);
        var height = (int)(LogicalHeight * scale);
        var gap = (int)(Gap * scale);
        var area = DisplayArea.Primary.WorkArea;
        AppWindow.MoveAndResize(new Windows.Graphics.RectInt32(
            area.X + gap,
            area.Y + gap + (height + gap) * Showing.Count,
            width,
            height));
    }

    /// <summary>Connects and waits for the session; the window closes when it is up.</summary>
    private async void Attempt()
    {
        ShowConnecting();
        try
        {
            var result = await _connection.ConnectAsync(progress => _message.Text = progress ?? Waiting, _closed.Token);
            if (result.Outcome == RdpConnectOutcome.Connected)
            {
                Close();
                return;
            }

            ShowFailure(result.ErrorIsShowing ? $"{result.Message} Retry or Close also closes that message." : result.Message!, result.Fix);
        }
        catch (OperationCanceledException)
        {
            // The window was closed while connecting; mstsc carries on by itself.
        }
    }

    private void ShowConnecting()
    {
        _heading.Text = $"Connecting to {_session.Name}...";
        _message.Text = Waiting;
        _progress.Visibility = Visibility.Visible;
        _failed.Visibility = Visibility.Collapsed;
        _fix.Visibility = Visibility.Collapsed;
        _retry.Visibility = Visibility.Collapsed;
        _tunnel.Visibility = Visibility.Collapsed;
    }

    private void ShowFailure(string message, RdpFix fix)
    {
        _heading.Text = $"Could not connect to {_session.Name}";
        _message.Text = message;
        _progress.Visibility = Visibility.Collapsed;
        _failed.Visibility = Visibility.Visible;
        _retry.Visibility = Visibility.Visible;

        _shownFix = fix;
        _fix.Content = fix switch
        {
            RdpFix.OpenCredentialManager => "Open Credential Manager",
            _ => null
        };
        _fix.Visibility = fix == RdpFix.None ? Visibility.Collapsed : Visibility.Visible;
        // Not next to a fix: that failure is not one a tunnel solves, and there is no room for both.
        _tunnel.Visibility = fix == RdpFix.None && _state.Config.SshTunnelsEnabled && _state.SshHosts.Count > 0
            ? Visibility.Visible
            : Visibility.Collapsed;
        Activate();
    }

    /// <summary>
    /// The SSH hosts, the one used last (else the session's own) ticked, and a direct connection when
    /// the last attempt went through a tunnel. Picking one retries at once.
    /// </summary>
    private void FillTunnelMenu(MenuFlyout menu)
    {
        var current = _connection.TunnelHost;
        var preferred = _state.Config.LastSshTunnelHost ?? _connection.Session.SshTunnel;

        menu.Items.Clear();
        foreach (var alias in _state.SshHosts.Select(host => host.Alias))
        {
            var item = new ToggleMenuFlyoutItem
            {
                Text = alias,
                IsChecked = string.Equals(alias, preferred, StringComparison.OrdinalIgnoreCase)
            };
            item.Click += (_, _) =>
            {
                _state.RememberSshTunnel(alias);
                _connection.UseTunnel(alias);
                Attempt();
            };
            menu.Items.Add(item);
        }

        if (current is not null)
        {
            var direct = new MenuFlyoutItem { Text = "Connect directly" };
            direct.Click += (_, _) =>
            {
                _connection.UseNoTunnel();
                Attempt();
            };
            menu.Items.Add(new MenuFlyoutSeparator());
            menu.Items.Add(direct);
        }
    }

    private void ApplyFix()
    {
        switch (_shownFix)
        {
            case RdpFix.OpenCredentialManager:
                CredentialStore.OpenManager(_state.Logger(LogCategory.Rdp));
                break;
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern uint GetDpiForWindow(IntPtr hwnd);
}
