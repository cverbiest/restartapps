using System.Collections.ObjectModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace DevWorkspaceLauncher.WinUI.Pages;

/// <summary>The SSH tunnels open on this computer, whoever opened them, and closing them.</summary>
public sealed partial class TunnelsPage : Page
{
    /// <summary>Nothing announces a tunnel that opens or closes, so the list is read again while it shows.</summary>
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(5);

    private readonly ObservableCollection<TunnelItem> _items = [];
    private readonly ColumnSort<ActiveTunnel> _sort;
    private readonly ColumnFilters<ActiveTunnel> _filters;
    private IReadOnlyList<ActiveTunnel> _tunnels = [];
    private DispatcherQueueTimer? _timer;
    private int _refresh;

    private static AppState State => App.State;

    public TunnelsPage()
    {
        InitializeComponent();
        List.ItemsSource = _items;
        CopyMenu.Attach<TunnelItem>(List, CopyMenuFlyout,
            [("target", item => item.Target), ("local address", item => item.LocalPort.Length > 0 ? $"localhost:{item.LocalPort}" : string.Empty)],
            [item => item.Status, item => item.Target, item => item.Through, item => item.LocalPort, item => item.UsedBy, item => item.Since]);
        _sort = new ColumnSort<ActiveTunnel>(Show,
            (StatusHeader, tunnel => tunnel.State),
            (TargetHeader, tunnel => tunnel.Target),
            (ThroughHeader, tunnel => tunnel.Through),
            (PortHeader, tunnel => tunnel.LocalPort),
            (UsedByHeader, tunnel => tunnel.UsedBy),
            (SinceHeader, tunnel => tunnel.Started));
        _filters = new ColumnFilters<ActiveTunnel>(Show,
            (StatusHeader, "status", TunnelItem.StatusText),
            (ThroughHeader, "SSH host", tunnel => tunnel.Through),
            (UsedByHeader, "used by", tunnel => tunnel.UsedBy));
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        _timer = DispatcherQueue.CreateTimer();
        _timer.Interval = RefreshInterval;
        _timer.Tick += (_, _) => _ = RefreshAsync();
        _timer.Start();
        _ = RefreshAsync();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        _timer?.Stop();
        _timer = null;
    }

    /// <summary>Reads the tunnels off the UI thread; a refresh overtaken by a later one is dropped.</summary>
    private async Task RefreshAsync()
    {
        var refresh = ++_refresh;
        var tunnels = await Task.Run(ActiveTunnels.Read);
        if (refresh == _refresh)
        {
            _tunnels = tunnels;
            Show();
        }
    }

    private void Show()
    {
        GridRows.Sync(List, _items, _sort.Apply(_filters.Apply(_tunnels).Where(tunnel =>
                ItemActions.Matches(Search.Text, TunnelItem.StatusText(tunnel), tunnel.Target, tunnel.Through, tunnel.LocalPort, tunnel.UsedBy)))
            .Select(tunnel => new TunnelItem(tunnel)).ToList());
        CloseLeftOver.IsEnabled = _tunnels.Any(tunnel => tunnel.State == ActiveTunnelState.LeftOver);
        Count.Text = ItemActions.CountText(_items.Count, _tunnels.Count, "tunnel", "tunnels");
    }

    private void Search_TextChanged(object sender, TextChangedEventArgs e) => Show();

    private async void Refresh_Click(object sender, RoutedEventArgs e) => await RefreshAsync();

    /// <summary>Closes the selected tunnels; asks first when that drops a connection.</summary>
    private async void Close_Click(object sender, RoutedEventArgs e)
    {
        var selected = List.SelectedItems.OfType<TunnelItem>().Select(item => item.Tunnel).ToList();
        if (selected.Count == 0)
        {
            State.LogMessage(LogCategory.Ssh, "No SSH tunnel selected.");
            return;
        }

        var inUse = selected.Where(tunnel => tunnel.State == ActiveTunnelState.InUse).ToList();
        if (inUse.Count > 0)
        {
            var list = string.Join("\n", inUse.Select(tunnel =>
                $"• {tunnel.Target} through {tunnel.Through}" + (tunnel.UsedBy.Length > 0 ? $" ({tunnel.UsedBy})" : string.Empty)));
            if (!await Dialogs.ConfirmAsync(XamlRoot, "Close SSH tunnels", $"Close these tunnels? They are in use, and their connections will drop:\n\n{list}"))
            {
                return;
            }
        }

        await CloseAsync(selected);
    }

    private async void CloseLeftOver_Click(object sender, RoutedEventArgs e)
    {
        // Read again: one of them may have come into use since the list was shown.
        await RefreshAsync();
        await CloseAsync(_tunnels.Where(tunnel => tunnel.State == ActiveTunnelState.LeftOver).ToList());
    }

    private async Task CloseAsync(IReadOnlyList<ActiveTunnel> tunnels)
    {
        var messages = new List<string>();
        await Task.Run(() => ActiveTunnels.Close(tunnels, messages.Add));
        messages.ForEach(message => State.LogMessage(LogCategory.Ssh, message));
        await RefreshAsync();
    }
}
