using System.Collections.ObjectModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace DevWorkspaceLauncher.WinUI.Pages;

/// <summary>
/// The VS Code workspaces: which are open and when each was last used; open, close, define, edit, remove
/// or add the selected ones to an activity; sort by a column.
/// </summary>
public sealed partial class WorkspacesPage : Page
{
    private readonly ObservableCollection<WorkspaceItem> _items = [];
    private readonly DispatcherQueueTimer _activationRefresh;
    private readonly ColumnFilters<WorkspaceRow> _filters;

    /// <summary>The rows' Open and Close ticks are not used here; the selection took their place.</summary>
    private static readonly Dictionary<string, (bool Close, bool Open)> NoTicks = [];

    private readonly ColumnSort<WorkspaceRow> _sort;

    private static AppState State => App.State;

    public WorkspacesPage()
    {
        InitializeComponent();
        List.ItemsSource = _items;
        CopyMenu.Attach<WorkspaceItem>(List, CopyMenuFlyout,
            [("name", item => item.Name), ("location", item => item.Location), ("URI", item => item.Uri)],
            [item => item.Title, item => item.Location, item => item.LastUsedText, item => item.Status, item => item.Network]);
        ItemActions.AttachActivityMenu(ActivityMenu, () => XamlRoot, () => Selected().Select(item => (object)item.Row).ToList());
        NetworkMenu.Attach(NetworkMenuFlyout, () => Selected().Select(item => (object)item.Row).ToList());
        _sort = new ColumnSort<WorkspaceRow>(Refresh,
            (PrefHeader, row => row.Preferred ? 0 : 1),
            (NameHeader, row => VsCodeUri.Title(row.Name, row.Uri)),
            (LocationHeader, row => row.Location),
            (LastUsedHeader, row => row.LastUsed ?? DateTime.MinValue),
            (StatusHeader, row => row.IsOpen ? 0 : 1),
            (NetworkHeader, row => WorkspaceItem.NetworkText(row)));
        _filters = new ColumnFilters<WorkspaceRow>(Refresh,
            (PrefHeader, "preferred", row => row.Preferred ? "Preferred" : "Not preferred"),
            (StatusHeader, "status", row => row.IsOpen ? "Open" : "Closed"),
            (NetworkHeader, "network", row => WorkspaceItem.NetworkText(row)));

        // Coming back to the window is the moment the open/closed state is most likely stale.
        _activationRefresh = DispatcherQueue.CreateTimer();
        _activationRefresh.Interval = TimeSpan.FromMilliseconds(300);
        _activationRefresh.IsRepeating = false;
        _activationRefresh.Tick += (_, _) => Refresh();
    }

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        State.ConfigurationChanged += State_Changed;
        State.WorkspacesChanged += State_Changed;
        State.WindowActivated += State_WindowActivated;
        ShowAll.IsChecked = State.ShowAllWorkspaces;
        Refresh();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        State.ConfigurationChanged -= State_Changed;
        State.WorkspacesChanged -= State_Changed;
        State.WindowActivated -= State_WindowActivated;
        _activationRefresh.Stop();
    }

    private void State_Changed(object? sender, EventArgs e) => Refresh();

    private void State_WindowActivated(object? sender, EventArgs e)
    {
        _activationRefresh.Stop();
        _activationRefresh.Start();
    }

    /// <summary>Re-reads the workspace list and re-checks which of the shown rows are open.</summary>
    private void Refresh()
    {
        var all = WorkspaceController.LoadRows(State.Config, State.ShowAllWorkspaces, NoTicks).ToList();
        var rows = _sort.Apply(_filters.Apply(all)
            .Where(row => ItemActions.Matches(Search.Text, VsCodeUri.Title(row.Name, row.Uri), row.Location, row.IsOpen ? "Open" : null, WorkspaceItem.NetworkText(row))))
            .ToList();

        // A refresh happens whenever the window is activated; only the rows that changed are touched.
        GridRows.Sync(List, _items, rows.Select(row => new WorkspaceItem(row)).ToList());

        Count.Text = State.ShowAllWorkspaces
            ? ItemActions.CountText(rows.Count, all.Count, "recent", "recent")
            : ItemActions.CountText(rows.Count, all.Count, "preferred", "preferred");
    }

    private List<WorkspaceItem> Selected() => List.SelectedItems.OfType<WorkspaceItem>().ToList();

    private void Search_TextChanged(object sender, TextChangedEventArgs e) => Refresh();

    // ------------------------------------------------------------------ rows

    /// <summary>Preferred is a stated preference, so it is saved at once.</summary>
    private void Preferred_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: WorkspaceItem item })
        {
            WorkspaceController.TogglePreferred(State.Config, item.Row, State.Logger(LogCategory.Workspaces));
            State.Save();
        }
    }

    /// <summary>Opens the workspace, or brings its window to the front when it is open.</summary>
    private async void List_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is WorkspaceItem item
            && !LaunchItemsPage.IsInButton(e.OriginalSource as DependencyObject)
            && (item.IsOpen || await State.CheckWorkspaceNetworksAsync([(item.Uri, item.Name)])))
        {
            WorkspaceController.Launch(item.Row, State.Config.VsCodeExecutable, State.Logger(LogCategory.Workspaces));
        }
    }

    // ---------------------------------------------------------------- toolbar

    private async void OpenSelected_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected().Select(item => (item.Uri, item.Name)).ToList();
        if (selected.Count == 0)
        {
            State.LogMessage(LogCategory.Workspaces, "No workspace selected.");
            return;
        }

        var closed = Selected().Where(item => !item.IsOpen).Select(item => (item.Uri, item.Name));
        if (!await State.CheckWorkspaceNetworksAsync(closed))
        {
            return;
        }

        await State.RunBusyAsync(() => WorkspaceController.OpenAsync(selected, State.Config.VsCodeExecutable, State.Logger(LogCategory.Workspaces)));
        Refresh();
    }

    private async void CloseSelected_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected().Where(item => item.IsOpen).ToList();
        if (selected.Count == 0)
        {
            State.LogMessage(LogCategory.Workspaces, "None of the selected workspaces is open.");
            return;
        }

        await State.RunBusyAsync(async () =>
        {
            foreach (var item in selected)
            {
                await WorkspaceController.CloseAsync(item.Name, item.Uri, item.Row.WindowTitle, State.Logger(LogCategory.Workspaces));
            }
        });
        Refresh();
    }

    /// <summary>Defines a workspace VS Code may never have opened; it goes on the preferred list.</summary>
    private async void Add_Click(object sender, RoutedEventArgs e) =>
        await AddAsync("New VS Code workspace", null, null);

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (Single("edit") is { } item)
        {
            await ItemActions.EditAsync(XamlRoot, item.Row);
        }
    }

    /// <summary>Opens the editor on the selected workspace's address, to change its place or path; OK adds that.</summary>
    private async void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        if (Single("duplicate") is { } item)
        {
            await AddAsync("Duplicate VS Code workspace", item.Uri, NetworkRequirements.OwnForWorkspace(State.Config, item.Uri));
        }
    }

    private WorkspaceItem? Single(string verb)
    {
        var selected = Selected();
        if (selected.Count == 1)
        {
            return selected[0];
        }

        State.LogMessage(LogCategory.Workspaces, $"Select one workspace to {verb}.");
        return null;
    }

    private async Task AddAsync(string title, string? uri, string? network)
    {
        // The name stays empty, so it follows the folder; the host after it tells copies apart.
        if (await WorkspaceEditor.EditAsync(XamlRoot, title, string.Empty, uri, network, null) is not { } fields)
        {
            return;
        }

        var added = WorkspaceOperations.Add(State.Config, fields);
        NetworkRequirements.Tidy(State.Config);
        State.Save();
        State.LogMessage(LogCategory.Workspaces, $"Added workspace '{VsCodeUri.Title(added.Name, added.Uri)}' to the preferred list.");
    }

    private async void Delete_Click(object sender, RoutedEventArgs e) =>
        await ItemActions.DeleteAsync(XamlRoot, Selected().Select(item => (object)item.Row).ToList());

    private void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();

    private void ShowAll_Click(object sender, RoutedEventArgs e)
    {
        State.ShowAllWorkspaces = ShowAll.IsChecked == true;
        Refresh();
    }
}
