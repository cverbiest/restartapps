using System.Collections.ObjectModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace DevWorkspaceLauncher.WinUI.Pages;

/// <summary>
/// Every network: the interfaces (connected or not, hidden ones too), Windows VPN connections and host
/// checks. Connect, details, pin to the start page, add and delete host checks.
/// </summary>
public sealed partial class NetworksPage : Page
{
    /// <summary>How often the host checks are tried again: adding or removing a route raises no event.</summary>
    private static readonly TimeSpan HostCheckInterval = TimeSpan.FromSeconds(15);

    private readonly ObservableCollection<NetworkRow> _items = [];
    private readonly ColumnSort<NetworkRow> _sort;
    private IReadOnlyList<NetworkInterfaceStatus> _networks = [];
    private int _refresh;
    private DispatcherQueueTimer? _hostCheckTimer;

    private static AppState State => App.State;

    public NetworksPage()
    {
        InitializeComponent();
        List.ItemsSource = _items;
        CopyMenu.Attach<NetworkRow>(List, CopyMenuFlyout,
            [("name", row => row.Name), ("IP address", row => row.Address), ("all details", row => row.Status.DetailsText(row.Settings))],
            [row => row.Name, row => row.Kind, row => row.StatusText, row => row.Address, row => row.StartPage, row => row.ConnectWith, row => row.Mode, row => row.Source]);
        _sort = new ColumnSort<NetworkRow>(Show,
            (FavHeader, row => row.Favorite ? 0 : 1),
            (NameHeader, row => row.Name),
            (KindHeader, row => row.Status.Kind),
            (StatusHeader, row => row.Status.Connected ? 0 : 1),
            (AddressHeader, row => row.Address),
            (StartPageHeader, row => row.StartPage),
            (ConnectWithHeader, row => row.ConnectWith),
            (ModeHeader, row => row.Mode),
            (SourceHeader, row => row.Source));
        _filters = new ColumnFilters<NetworkRow>(Show,
            (FavHeader, "pin", row => ColumnFilter.Pinned(row.Favorite)),
            (KindHeader, "kind", row => row.Kind),
            (StatusHeader, "status", row => row.StatusText),
            (StartPageHeader, "start page", row => row.StartPage),
            (ConnectWithHeader, "connect with", row => row.ConnectWith),
            (ModeHeader, "mode", row => row.Mode));
    }

    private readonly ColumnFilters<NetworkRow> _filters;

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
                Refresh();
            }
        };
        _hostCheckTimer.Start();
        Refresh();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        State.ConfigurationChanged -= State_Changed;
        NetworkStatus.Changed -= Network_Changed;
        _hostCheckTimer?.Stop();
        _hostCheckTimer = null;
    }

    private void State_Changed(object? sender, EventArgs e) => Refresh();

    private void Network_Changed(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(Refresh);

    private void Search_TextChanged(object sender, TextChangedEventArgs e) => Show();

    private void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();

    /// <summary>Reads the networks and tries the host checks off the UI thread; a refresh overtaken by a later one is dropped.</summary>
    private async void Refresh()
    {
        var settings = State.Config.NetworkInterfaces.ToList();
        var refresh = ++_refresh;
        var networks = await Task.Run(() => NetworkStatus.CurrentAsync(settings));
        if (refresh == _refresh)
        {
            _networks = networks;
            Show();
        }
    }

    /// <summary>Shows the last read networks, filtered and sorted; only the rows that changed are touched.</summary>
    private void Show()
    {
        var rows = _networks.Select(status => new NetworkRow(status, NetworkInterfaceSettings.Find(State.Config, status.Id)));
        GridRows.Sync(List, _items, _sort.Apply(_filters.Apply(rows)
                .Where(row => ItemActions.Matches(Search.Text, row.Name, row.Kind, row.StatusText, row.Address, row.ConnectWith, row.Mode, row.Source)))
            .ToList());

        // SSH tunnels can be turned off in Settings: the mode's button and column go with them.
        var tunnels = State.Config.SshTunnelsEnabled;
        TunnelButton.Visibility = ModeHeader.Visibility = tunnels ? Visibility.Visible : Visibility.Collapsed;
        ModeColumn.Width = tunnels ? new GridLength(1, GridUnitType.Star) : new GridLength(0);

        Count.Text = ItemActions.CountText(_items.Count, _networks.Count, "network", "networks");
    }

    /// <summary>
    /// Local, then one item per SSH host; the selected networks' common mode is checked. Choosing one
    /// sets the mode of every selected network and leaves their other settings alone.
    /// </summary>
    private void TunnelMenu_Opening(object? sender, object e)
    {
        TunnelMenu.Items.Clear();
        var selected = Selected();
        if (selected.Count == 0)
        {
            TunnelMenu.Items.Add(new MenuFlyoutItem { Text = "Select a network first", IsEnabled = false });
            return;
        }

        var modes = selected.Select(row => row.Settings?.ActiveSshTunnel).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var current = modes.Count == 1 ? modes[0] ?? string.Empty : null;

        var local = new RadioMenuFlyoutItem
        {
            Text = "Local: connect the network here",
            GroupName = "mode",
            IsChecked = current == string.Empty
        };
        local.Click += (_, _) => SetMode(selected, null);
        TunnelMenu.Items.Add(local);

        var aliases = State.SshHosts.Select(host => host.Alias).ToList();
        if (aliases.Count == 0)
        {
            TunnelMenu.Items.Add(new MenuFlyoutItem { Text = "No SSH hosts to tunnel through (add one on the SSH hosts tab)", IsEnabled = false });
            return;
        }

        TunnelMenu.Items.Add(new MenuFlyoutSeparator());
        foreach (var alias in aliases)
        {
            var item = new RadioMenuFlyoutItem
            {
                Text = $"SSH tunnel via {alias}",
                GroupName = "mode",
                IsChecked = string.Equals(current, alias, StringComparison.OrdinalIgnoreCase)
            };
            item.Click += (_, _) => SetMode(selected, alias);
            TunnelMenu.Items.Add(item);
        }
    }

    private static void SetMode(IReadOnlyList<NetworkRow> rows, string? alias)
    {
        foreach (var row in rows)
        {
            NetworkInterfaceSettings.SetSshTunnel(State.Config, row.Status, alias);
        }

        State.Save();
        var names = string.Join(", ", rows.Select(row => row.Name));
        State.LogMessage(LogCategory.Network, alias is null
            ? $"{names}: local; what needs {(rows.Count == 1 ? "it" : "them")} asks to connect it here."
            : $"{names}: SSH tunnel via {alias}; RDP sessions and SSH hosts that need {(rows.Count == 1 ? "it" : "them")} connect through {alias}.");
    }

    private List<NetworkRow> Selected() => List.SelectedItems.OfType<NetworkRow>().ToList();

    private void List_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is NetworkRow row
            && !LaunchItemsPage.IsInButton(e.OriginalSource as DependencyObject))
        {
            NetworkDetailsWindow.Show(State, row.Item);
        }
    }

    private void Favorite_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: NetworkRow row })
        {
            NetworkInterfaceSettings.SetFavorite(State.Config, row.Status, !row.Favorite);
            State.Save();
        }
    }

    private void Connect_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected();
        if (selected.Count == 0)
        {
            State.LogMessage(LogCategory.Network, "No network selected.");
            return;
        }

        foreach (var row in selected)
        {
            NetworkStatus.Connect(State, row.Status, row.Settings?.Connect);
        }
    }

    private void Details_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected();
        if (selected.Count == 0)
        {
            State.LogMessage(LogCategory.Network, "No network selected.");
            return;
        }

        foreach (var row in selected)
        {
            NetworkDetailsWindow.Show(State, row.Item);
        }
    }

    private async void AddHostCheck_Click(object sender, RoutedEventArgs e) => await HostCheckDialog.AddAsync(XamlRoot);

    /// <summary>
    /// Deletes the selected host checks, and forgets the settings of the other selected networks (an
    /// adapter that is not there then leaves the list). What needed them no longer needs a network.
    /// </summary>
    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected().Where(row => row.Settings is not null).ToList();
        if (selected.Count == 0)
        {
            State.LogMessage(LogCategory.Network, "None of the selected networks has anything to delete: no host check, and no settings of the launcher.");
            return;
        }

        var hostChecks = selected.Count(row => row.Settings!.IsHostCheck);
        var others = selected.Count - hostChecks;
        var parts = new List<string>();
        if (hostChecks > 0)
        {
            parts.Add($"delete {hostChecks} host check{(hostChecks == 1 ? "" : "s")}");
        }

        if (others > 0)
        {
            parts.Add($"forget the name, pin and Connect with of {others} network{(others == 1 ? "" : "s")}");
        }

        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Delete?",
            Content = new TextBlock
            {
                Text = $"This will {string.Join(" and ", parts)}. Sessions, hosts and workspaces that need {(selected.Count == 1 ? "it" : "them")} will no longer need a network.",
                TextWrapping = TextWrapping.Wrap
            },
            PrimaryButtonText = "Delete",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Close
        };
        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        foreach (var row in selected)
        {
            State.Config.NetworkInterfaces.Remove(row.Settings!);
            NetworkRequirements.Forget(State.Config, row.Status.Id);
        }

        State.Save();
        State.LogMessage(LogCategory.Network, $"Deleted the settings of {string.Join(", ", selected.Select(row => row.Name))}.");
    }
}
