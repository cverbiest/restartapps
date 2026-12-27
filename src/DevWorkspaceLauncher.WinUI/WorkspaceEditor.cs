using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Win32;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>The dialog that adds, duplicates or edits a preferred VS Code workspace.</summary>
internal static class WorkspaceEditor
{
    private static AppState State => App.State;

    /// <summary>Shows the fields in a dialog; returns them on OK, null on Cancel.</summary>
    /// <param name="uri">The address to start from; null for a new workspace.</param>
    /// <param name="editedUri">The workspace being edited; null when adding one, a duplicate included.</param>
    public static async Task<WorkspaceFields?> EditAsync(XamlRoot root, string title, string name, string? uri, string? network, string? editedUri)
    {
        var start = uri is null ? null : WorkspaceAddress.Parse(uri);
        var places = Places(start?.Place);
        var where = new ComboBox
        {
            Header = "Where",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = places.Select(place => place.Label).ToList(),
            SelectedIndex = Math.Max(0, places.FindIndex(place => start is not null && place.IsSame(start.Place)))
        };

        var path = new TextBox { Header = "Path of the folder or .code-workspace file, on that computer", Text = start?.Path ?? string.Empty };
        var browse = new Button { Content = "Browse…", VerticalAlignment = VerticalAlignment.Bottom };
        ToolTipService.SetToolTip(browse, "Pick a folder on this PC.");
        browse.Click += async (_, _) =>
        {
            var picker = new Windows.Storage.Pickers.FolderPicker();
            picker.FileTypeFilter.Add("*");
            WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(App.MainWindow));
            if (await picker.PickSingleFolderAsync() is { } folder)
            {
                path.Text = folder.Path;
            }
        };
        var pathRow = new Grid { ColumnSpacing = 8, ColumnDefinitions = { new() { Width = new GridLength(1, GridUnitType.Star) }, new() { Width = GridLength.Auto } } };
        Grid.SetColumn(browse, 1);
        pathRow.Children.Add(path);
        pathRow.Children.Add(browse);

        var nameBox = new TextBox { Header = "Name (empty: that of the folder or file)", Text = name };

        var networks = NetworkMenu.Choices(network);
        var networkBox = new ComboBox
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = networks.Select(choice => choice.Text).Prepend("(none set)").ToList(),
            SelectedIndex = 1 + networks.FindIndex(choice => string.Equals(choice.Id, network, StringComparison.OrdinalIgnoreCase))
        };

        var error = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SystemFillColorCriticalBrush"]
        };

        void PlaceChanged()
        {
            var kind = places[where.SelectedIndex].Kind;
            browse.Visibility = kind == WorkspacePlaceKind.ThisPc ? Visibility.Visible : Visibility.Collapsed;
            path.PlaceholderText = kind == WorkspacePlaceKind.ThisPc ? @"C:\work\develop" : "/home/alex/develop";
            networkBox.Header = kind == WorkspacePlaceKind.Ssh ? "Network it needs (none set: that of the SSH host)" : "Network it needs (optional)";
        }

        where.SelectionChanged += (_, _) => PlaceChanged();
        PlaceChanged();

        WorkspaceFields Fields() => new(
            nameBox.Text.Trim(),
            new WorkspaceAddress(places[where.SelectedIndex], path.Text),
            networkBox.SelectedIndex > 0 ? networks[networkBox.SelectedIndex - 1].Id : null);

        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = new StackPanel { Spacing = 8, MinWidth = 400, Children = { where, pathRow, nameBox, networkBox, error } },
            PrimaryButtonText = "OK",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary
        };

        dialog.PrimaryButtonClick += (_, args) =>
        {
            error.Text = WorkspaceOperations.Problem(State.Config, Fields(), editedUri) ?? string.Empty;
            args.Cancel = error.Text.Length > 0;
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return null;
        }

        var fields = Fields();
        if (networks.Find(choice => choice.Id == fields.Network)?.Status is { } status)
        {
            NetworkRequirements.Remember(State.Config, status);
        }

        return fields;
    }

    /// <summary>This PC, the SSH hosts, the WSL distributions, and the workspace's own place when it is none of those.</summary>
    private static List<WorkspacePlace> Places(WorkspacePlace? current)
    {
        List<WorkspacePlace> places =
        [
            WorkspacePlace.ThisPc,
            .. State.SshHosts.Select(host => WorkspacePlace.Ssh(host.Alias)),
            .. WslDistributions().Select(WorkspacePlace.Wsl)
        ];
        if (current is not null && !places.Any(current.IsSame))
        {
            places.Add(current);
        }

        return places;
    }

    private static List<string> WslDistributions()
    {
        try
        {
            using var lxss = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Lxss");
            return (lxss?.GetSubKeyNames() ?? [])
                .Select(id =>
                {
                    using var key = lxss!.OpenSubKey(id);
                    return key?.GetValue("DistributionName") as string;
                })
                .OfType<string>()
                // Docker Desktop's own machinery, not a place to work in.
                .Where(name => !name.StartsWith("docker-desktop", StringComparison.OrdinalIgnoreCase))
                .Order(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or IOException)
        {
            return [];
        }
    }
}
