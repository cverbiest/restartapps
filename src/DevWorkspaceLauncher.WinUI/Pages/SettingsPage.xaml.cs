using System.Diagnostics;
using System.Reflection;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DevWorkspaceLauncher.WinUI.Pages;

public sealed partial class SettingsPage : Page
{
    /// <summary>The SSH client choices, in the order of the combo box; null is "automatic".</summary>
    private static readonly SshClient?[] SshClients = [null, DevWorkspaceLauncher.SshClient.WezTerm, DevWorkspaceLauncher.SshClient.WindowsTerminal];

    /// <summary>The logon choices, in the order of the radio buttons.</summary>
    private static readonly StartupMode[] StartupModes = [StartupMode.Off, StartupMode.Tray, StartupMode.Window];

    private bool _showingStartup;

    public SettingsPage()
    {
        InitializeComponent();
        ConfigPath.Text = App.State.ConfigPath;
        var version = Assembly.GetExecutingAssembly().GetName().Version;
        Version.Text = $"{AppIdentity.DisplayName} (WinUI) {version}";

        var automatic = SshLauncher.Resolve(null) == DevWorkspaceLauncher.SshClient.WezTerm ? "WezTerm" : "Windows Terminal, WezTerm is not installed";
        SshClient.ItemsSource = new[] { $"Automatic ({automatic})", "WezTerm", "Windows Terminal" };
        SshClient.SelectedIndex = Array.IndexOf(SshClients, App.State.Config.SshClient);
        ShowStartup();
        ShowSshTunnels();
        // Monitors come and go while the app runs, so look again each time the page is shown.
        Loaded += (_, _) => ShowLayouts();
        Loaded += (_, _) =>
        {
            ShowNav();
            App.State.ConfigurationChanged += State_Changed;
        };
        Unloaded += (_, _) => App.State.ConfigurationChanged -= State_Changed;
    }

    private void State_Changed(object? sender, EventArgs e)
    {
        ShowNav();
        ShowSshTunnels();
    }

    private bool _showingSshTunnels;

    /// <summary>Shows the setting without saving it back.</summary>
    private void ShowSshTunnels()
    {
        _showingSshTunnels = true;
        SshTunnels.IsOn = App.State.Config.SshTunnelsEnabled;
        _showingSshTunnels = false;
    }

    /// <summary>On is the default, so it is written to the file only when off.</summary>
    private void SshTunnels_Toggled(object sender, RoutedEventArgs e)
    {
        if (_showingSshTunnels || SshTunnels.IsOn == App.State.Config.SshTunnelsEnabled)
        {
            return;
        }

        App.State.Config.SshTunnels = SshTunnels.IsOn ? null : false;
        App.State.Save();
        App.State.LogMessage(LogCategory.Rdp, SshTunnels.IsOn ? "SSH tunnels for RDP sessions turned on." : "SSH tunnels for RDP sessions turned off.");
    }

    /// <summary>Every tab in order: a box to show or hide it, and buttons to move it.</summary>
    private void ShowNav()
    {
        var config = App.State.Config;
        var order = NavigationLayout.Arrange(config.NavigationOrder);
        NavList.Children.Clear();
        for (var i = 0; i < order.Count; i++)
        {
            var page = NavPages.Get(order[i]);
            var hidden = config.HiddenPages?.Contains(page.Id) == true && page.Id != NavigationLayout.Start;
            var show = new CheckBox
            {
                Content = page.Text,
                IsChecked = !hidden,
                IsEnabled = page.Id != NavigationLayout.Start,
                VerticalAlignment = VerticalAlignment.Center
            };
            show.Click += (_, _) => MainWindow.HideNav(page.Id, show.IsChecked != true);

            var up = MoveButton("", $"Move {page.Text} up", page.Id, -1, i > 0);
            var down = MoveButton("", $"Move {page.Text} down", page.Id, +1, i < order.Count - 1);
            var row = new Grid { ColumnSpacing = 4 };
            row.ColumnDefinitions.Add(new ColumnDefinition());
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            Grid.SetColumn(up, 1);
            Grid.SetColumn(down, 2);
            row.Children.Add(show);
            row.Children.Add(up);
            row.Children.Add(down);
            NavList.Children.Add(row);
        }
    }

    /// <summary>
    /// Moves a tab past its neighbour in the full list, hidden tabs included, so this list and the
    /// window agree on where a hidden tab comes back.
    /// </summary>
    private static Button MoveButton(string glyph, string tooltip, string id, int direction, bool enabled)
    {
        var button = new Button { Content = new FontIcon { Glyph = glyph, FontSize = 14 }, IsEnabled = enabled };
        ToolTipService.SetToolTip(button, tooltip);
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(button, tooltip);
        button.Click += (_, _) =>
        {
            var config = App.State.Config;
            config.NavigationOrder = NavigationLayout.Move(config.NavigationOrder, null, id, direction);
            App.State.Save();
        };
        return button;
    }

    private void ResetNav_Click(object sender, RoutedEventArgs e)
    {
        App.State.Config.NavigationOrder = null;
        App.State.Save();
    }

    private List<WindowLayout> _layouts = [];

    /// <summary>Lists the recorded window layouts, the one for the monitors connected now first.</summary>
    private void ShowLayouts()
    {
        var (key, description) = WindowMover.CurrentMonitors();
        _layouts = WindowLayoutStore.Load()
            .OrderByDescending(layout => layout.Monitors == key)
            .ThenBy(layout => layout.Description, StringComparer.CurrentCulture)
            .ToList();
        var current = _layouts.Any(layout => layout.Monitors == key);
        CurrentMonitors.Text = $"Connected now: {description}" + (current ? "" : " - not recorded yet.");
        Layouts.ItemsSource = _layouts.Select(layout =>
                $"{layout.Description}{(layout.Monitors == key ? "  (connected now)" : "")} - " +
                $"{layout.Windows.Count} window(s), recorded {layout.Recorded:g}")
            .ToList();
        Layouts.Visibility = _layouts.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        RestoreLayout.IsEnabled = current;
        DeleteLayout.IsEnabled = false;
    }

    private void Layouts_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        DeleteLayout.IsEnabled = Layouts.SelectedIndex >= 0;

    private void RecordLayout_Click(object sender, RoutedEventArgs e)
    {
        BuiltInActionRunner.Run(BuiltInFor(BuiltInActionId.RecordWindowPositions), App.State.LogMessage);
        ShowLayouts();
    }

    private void RestoreLayout_Click(object sender, RoutedEventArgs e) =>
        BuiltInActionRunner.Run(BuiltInFor(BuiltInActionId.RestoreWindowPositions), App.State.LogMessage);

    private void DeleteLayout_Click(object sender, RoutedEventArgs e)
    {
        if (Layouts.SelectedIndex < 0)
        {
            return;
        }

        var layout = _layouts[Layouts.SelectedIndex];
        var layouts = WindowLayoutStore.Load();
        layouts.RemoveAll(existing => existing.Monitors == layout.Monitors);
        try
        {
            WindowLayoutStore.Save(layouts);
            App.State.LogMessage($"Deleted the window positions recorded for {layout.Description}.");
        }
        catch (Exception ex)
        {
            App.State.LogMessage($"Failed to delete the window positions: {ex.Message}");
        }

        ShowLayouts();
    }

    private static BuiltInAction BuiltInFor(BuiltInActionId id) =>
        App.State.Config.Actions.OfType<BuiltInAction>().FirstOrDefault(action => action.BuiltIn == id)
        ?? new BuiltInAction { Name = BuiltInActions.Describe(id).Name, BuiltIn = id };

    /// <summary>Shows how the Run key starts this copy, and which other copy it starts if any.</summary>
    private void ShowStartup()
    {
        var exe = Environment.ProcessPath;
        _showingStartup = true;
        Startup.SelectedIndex = Array.IndexOf(StartupModes, exe is null ? StartupMode.Off : StartupRegistration.Mode(exe));
        _showingStartup = false;

        var other = exe is null ? null : StartupRegistration.OtherExecutable(exe);
        StartupOther.Text = other is null ? string.Empty : $"Windows starts another copy at logon: {other}. Choose an option here to start this copy instead.";
        StartupOther.Visibility = other is null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void Startup_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_showingStartup || Startup.SelectedIndex < 0)
        {
            return;
        }

        // RadioButtons raises SelectionChanged again when it loads, after ShowStartup, with the mode
        // that is already registered. Acting on that rewrote the Run key on every visit to Settings
        // ("No longer starts with Windows"), and removed another copy's registration (shown as Off).
        var exe = Environment.ProcessPath;
        var chosen = StartupModes[Startup.SelectedIndex];
        if (chosen == (exe is null ? StartupMode.Off : StartupRegistration.Mode(exe)))
        {
            return;
        }

        TrayMenu.SetStartup(chosen);
        ShowStartup();
    }

    private void SshClient_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        var chosen = SshClients[Math.Max(0, SshClient.SelectedIndex)];
        if (chosen != App.State.Config.SshClient)
        {
            App.State.Config.SshClient = chosen;
            App.State.Save();
        }
    }

    private void EditConfig_Click(object sender, RoutedEventArgs e) =>
        ConfigFileOpener.Open(App.State.ConfigPath, App.State.LogMessage);

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{App.State.ConfigPath}\"") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            App.State.LogMessage($"Failed to open the folder: {ex.Message}");
        }
    }
}
