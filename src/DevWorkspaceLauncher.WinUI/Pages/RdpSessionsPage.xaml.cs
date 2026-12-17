using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace DevWorkspaceLauncher.WinUI.Pages;

/// <summary>The saved RDP sessions: connect, add, edit, delete, pin as favorite.</summary>
public sealed partial class RdpSessionsPage : Page
{
    private readonly ObservableCollection<RdpSessionItem> _items = [];
    private readonly ColumnSort<RdpSession> _sort;

    private static AppState State => App.State;

    public RdpSessionsPage()
    {
        InitializeComponent();
        List.ItemsSource = _items;
        CopyMenu.Attach<RdpSessionItem>(List, CopyMenuFlyout,
            [("name", item => item.Name), ("computer", item => item.Host)],
            [item => item.Name, item => item.Host, item => item.SizeText, item => item.Credential, item => item.SshTunnel, item => item.Network]);
        ItemActions.AttachActivityMenu(ActivityMenu, () => XamlRoot, () => Selected().Cast<object>().ToList());
        NetworkMenu.Attach(NetworkMenuFlyout, () => Selected().Cast<object>().ToList());
        _sort = new ColumnSort<RdpSession>(Refresh,
            (FavHeader, session => session.Favorite ? 0 : 1),
            (NameHeader, session => session.Name),
            (HostHeader, session => session.Host),
            (SizeHeader, session => session.SizeText),
            (CredentialHeader, session => session.Credential),
            (TunnelHeader, session => session.SshTunnel),
            (NetworkHeader, session => NetworkMenu.Text(session.Network)));
        _filters = new ColumnFilters<RdpSession>(Refresh,
            (FavHeader, "pin", session => ColumnFilter.Pinned(session.Favorite)),
            (SizeHeader, "size", session => session.SizeText),
            (CredentialHeader, "credential", session => session.Credential),
            (TunnelHeader, "SSH tunnel", session => session.SshTunnel),
            (NetworkHeader, "network", session => NetworkMenu.Text(session.Network)));
    }

    private readonly ColumnFilters<RdpSession> _filters;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        State.ConfigurationChanged += State_Changed;
        Refresh();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        State.ConfigurationChanged -= State_Changed;
    }

    private void State_Changed(object? sender, EventArgs e) => Refresh();

    private void Search_TextChanged(object sender, TextChangedEventArgs e) => Refresh();

    /// <summary>Saving (a pin, an edit) refreshes the list; only the rows that changed are touched.</summary>
    private void Refresh()
    {
        GridRows.Sync(List, _items, _sort.Apply(_filters.Apply(State.Config.RdpSessions).Where(session =>
                ItemActions.Matches(Search.Text, session.Name, session.Host, session.Credential, State.Config.SshTunnelFor(session), NetworkMenu.Text(session.Network))))
            .Select(session => new RdpSessionItem(session)).ToList());

        // SSH tunnels can be turned off in Settings: their button and column go with them.
        var tunnels = State.Config.SshTunnelsEnabled;
        TunnelButton.Visibility = TunnelHeader.Visibility = tunnels ? Visibility.Visible : Visibility.Collapsed;
        TunnelColumn.Width = tunnels ? new GridLength(1, GridUnitType.Star) : new GridLength(0);

        Count.Text = ItemActions.CountText(_items.Count, State.Config.RdpSessions.Count, "session", "sessions");
    }

    private List<RdpSession> Selected() => List.SelectedItems.OfType<RdpSessionItem>().Select(item => item.Session).ToList();

    private void Connect_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected();
        if (selected.Count == 0)
        {
            State.LogMessage(LogCategory.Rdp, "No RDP session selected.");
            return;
        }

        State.ConnectRdp(selected);
    }

    /// <summary>Connects the selected sessions through the SSH host the user picks.</summary>
    private async void Tunnel_Click(object sender, RoutedEventArgs e) => await SshTunnelDialog.ConnectAsync(XamlRoot, Selected());

    private void List_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is RdpSessionItem item
            && !LaunchItemsPage.IsInButton(e.OriginalSource as DependencyObject))
        {
            State.ConnectRdp(item.Session);
        }
    }

    private void Favorite_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: RdpSessionItem item })
        {
            FavoriteOrdering.Toggle(item.Session);
            State.Save();
        }
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var session = new RdpSession { Name = string.Empty };
        if (!await RdpSessionEditor.EditAsync(XamlRoot, session, "Add RDP session"))
        {
            return;
        }

        State.Config.RdpSessions.Add(session);
        State.Save();
        State.LogMessage(LogCategory.Rdp, $"Added RDP session '{session.Name}'.");
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected();
        if (selected.Count != 1)
        {
            State.LogMessage(LogCategory.Rdp, "Select one RDP session to edit.");
            return;
        }

        await ItemActions.EditAsync(XamlRoot, selected[0]);
    }

    /// <summary>Opens the editor on a copy of the selected session; OK adds it just below the original.</summary>
    private async void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected();
        if (selected.Count != 1)
        {
            State.LogMessage(LogCategory.Rdp, "Select one RDP session to duplicate.");
            return;
        }

        var original = selected[0];
        var copy = original.Duplicate(DuplicateNames.ForName(original.Name, State.Config.RdpSessions.Select(session => session.Name)));
        if (!await RdpSessionEditor.EditAsync(XamlRoot, copy, "Duplicate RDP session"))
        {
            return;
        }

        var sessions = State.Config.RdpSessions;
        sessions.Insert(sessions.IndexOf(original) + 1, copy);
        State.Save();
        State.LogMessage(LogCategory.Rdp, $"Added RDP session '{copy.Name}', a copy of '{original.Name}'.");
    }

    private async void Delete_Click(object sender, RoutedEventArgs e) =>
        await ItemActions.DeleteAsync(XamlRoot, Selected().Cast<object>().ToList());

    private void Credentials_Click(object sender, RoutedEventArgs e) => CredentialStore.OpenManager(State.Logger(LogCategory.Rdp));

    private async void Import_Click(object sender, RoutedEventArgs e)
    {
        var picker = new Windows.Storage.Pickers.FileOpenPicker();
        picker.FileTypeFilter.Add(".txt");
        picker.FileTypeFilter.Add("*");
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow));
        var file = await picker.PickSingleFileAsync();
        if (file is null)
        {
            return;
        }

        try
        {
            var entries = RdpPlusImport.ParseListing(await File.ReadAllTextAsync(file.Path));
            if (entries.Count == 0)
            {
                State.LogMessage(LogCategory.Rdp, $"Could not find any favorites in {file.Path}. Expected one 'name | secure=False | command line' per line.");
                return;
            }

            var result = RdpPlusImport.AddTo(State.Config, entries);
            foreach (var entry in entries.Where(entry => entry.Unsupported.Count > 0))
            {
                State.LogMessage(LogCategory.Rdp, $"Imported '{entry.Name}' without {string.Join(" ", entry.Unsupported)} (not supported yet).");
            }

            if (result.Skipped.Count > 0)
            {
                State.LogMessage(LogCategory.Rdp, $"Skipped {result.Skipped.Count} favorite(s) whose name is already a session: {string.Join(", ", result.Skipped)}.");
            }

            if (result.Added.Count > 0)
            {
                State.Save();
            }

            var credentials = result.Added.Select(session => session.Credential).OfType<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToList();
            var missing = credentials.Where(name => CredentialStore.ReadGeneric(name) is null).ToList();
            var suffix = missing.Count == 0 ? string.Empty
                : $" Add these generic credentials in Credential Manager: {string.Join(", ", missing)}.";
            State.LogMessage(LogCategory.Rdp, $"Imported {result.Added.Count} RDP session(s) from Remote Desktop Plus.{suffix}");
        }
        catch (Exception ex)
        {
            State.LogMessage(LogCategory.Rdp, $"Failed to import {file.Path}: {ex.Message}");
        }
    }
}
