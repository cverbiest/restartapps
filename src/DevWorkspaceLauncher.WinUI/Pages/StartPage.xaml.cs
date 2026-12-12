using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;

namespace DevWorkspaceLauncher.WinUI.Pages;

/// <summary>
/// The favorites, one click each, in the order of the tray menu. Dragging a tile or its right-click
/// menu changes that order, which is saved with the items (<see cref="IFavorite.FavoriteOrder"/>).
/// </summary>
public sealed partial class StartPage : Page
{
    // An ObservableCollection, so the GridView can reorder it by drag and drop.
    private readonly ObservableCollection<LaunchItem> _tiles = [];

    /// <summary>How often the host checks are tried again: adding or removing a route raises no event.</summary>
    private static readonly TimeSpan HostCheckInterval = TimeSpan.FromSeconds(15);

    private string? _networksSignature;
    private int _networksRefresh;
    private Microsoft.UI.Dispatching.DispatcherQueueTimer? _hostCheckTimer;

    private static AppState State => App.State;

    public StartPage()
    {
        InitializeComponent();
        Tiles.ItemsSource = _tiles;
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        State.ConfigurationChanged += State_Changed;
        NetworkStatus.Changed += Network_Changed;
        _hostCheckTimer = DispatcherQueue.CreateTimer();
        _hostCheckTimer.Interval = HostCheckInterval;
        _hostCheckTimer.Tick += (_, _) =>
        {
            if (State.Config.NetworkInterfaces.Any(settings => settings.IsHostCheck))
            {
                RefreshNetworks();
            }
        };
        _hostCheckTimer.Start();
        Refresh();
        RefreshNetworks();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        State.ConfigurationChanged -= State_Changed;
        NetworkStatus.Changed -= Network_Changed;
        _hostCheckTimer?.Stop();
        _hostCheckTimer = null;
    }

    private void State_Changed(object? sender, EventArgs e)
    {
        Refresh();
        RefreshNetworks();
    }

    private void Network_Changed(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(RefreshNetworks);

    /// <summary>
    /// Reads everything again: Windows raises no change event for some changes, such as an adapter
    /// that was renamed.
    /// </summary>
    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        Refresh();
        RefreshNetworks();
    }

    /// <summary>
    /// Reads the interfaces and tries the host checks off the UI thread, then shows them; unchanged ones
    /// are left alone. A refresh that finishes after a later one is dropped.
    /// </summary>
    private async void RefreshNetworks()
    {
        var settings = State.Config.NetworkInterfaces.ToList();
        var refresh = ++_networksRefresh;
        var interfaces = await Task.Run(() => NetworkStatus.CurrentAsync(settings));
        if (refresh != _networksRefresh)
        {
            return;
        }

        var all = interfaces.Select(status => new NetworkItem(status, NetworkInterfaceSettings.Find(State.Config, status.Id))).ToList();
        var shown = all.Where(item => NetworkInterfaceSettings.IsOnStartPage(item.Status, item.Settings)).ToList();

        var signature = string.Join("\n", shown.Select(item => item.Signature));
        if (signature != _networksSignature)
        {
            _networksSignature = signature;
            Networks.ItemsSource = shown;
        }

        NoNetwork.Visibility = shown.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        AllNetworks.Content = $"All networks ({all.Count})...";
    }

    /// <summary>The Networks tab lists them all, connected or not, pinned or hidden.</summary>
    private void AllNetworks_Click(object sender, RoutedEventArgs e) => (App.MainWindow as MainWindow)?.ShowNetworks();

    private void NetworkCopy_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: NetworkItem item, Tag: string what })
        {
            Clipboard.Copy(what switch
            {
                "address" => item.Status.PrimaryAddress ?? string.Empty,
                "name" => item.Name,
                _ => item.Status.DetailsText(item.Settings)
            });
        }
    }

    private void NetworkConnect_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: NetworkItem item })
        {
            NetworkStatus.Connect(State, item.Status, item.Settings?.Connect);
        }
    }

    /// <summary>Opens the interface's details window.</summary>
    private void Network_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: NetworkItem item })
        {
            NetworkDetailsWindow.Show(State, item);
        }
    }

    private void Refresh()
    {
        _tiles.Clear();
        foreach (var item in LaunchItem.Favorites(State.Config))
        {
            _tiles.Add(item);
        }

        Empty.Visibility = _tiles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Tiles_ItemClick(object sender, ItemClickEventArgs e) => ((LaunchItem)e.ClickedItem).Run();

    /// <summary>The GridView has already moved the tile in the collection; store that order.</summary>
    private void Tiles_DragItemsCompleted(ListViewBase sender, DragItemsCompletedEventArgs args) => SaveOrder();

    private void Move_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: LaunchItem item, Tag: string where })
        {
            return;
        }

        var from = _tiles.IndexOf(item);
        var to = where switch
        {
            "first" => 0,
            "earlier" => Math.Max(0, from - 1),
            "later" => Math.Min(_tiles.Count - 1, from + 1),
            _ => _tiles.Count - 1
        };

        if (from >= 0 && from != to)
        {
            _tiles.Move(from, to);
            SaveOrder();
        }
    }

    /// <summary>Opens the item's own edit dialog, as its tab's Edit button does.</summary>
    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: LaunchItem item })
        {
            await ItemActions.EditAsync(XamlRoot, item.Target);
        }
    }

    /// <summary>Connects an RDP session through the SSH host the user picks.</summary>
    private async void Tunnel_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: LaunchItem { Target: RdpSession session } })
        {
            await SshTunnelDialog.ConnectAsync(XamlRoot, session);
        }
    }

    private void Unpin_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: LaunchItem item })
        {
            FavoriteOrdering.Toggle(item.Target);
            SaveOrder();
        }
    }

    private void SaveOrder()
    {
        FavoriteOrdering.Renumber(_tiles.Select(tile => tile.Target).Where(target => target.Favorite));
        State.Save();
    }
}
