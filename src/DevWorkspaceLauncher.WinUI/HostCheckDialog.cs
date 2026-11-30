using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>The "Add host check" dialog of the Networks tab.</summary>
internal static class HostCheckDialog
{
    private static AppState State => App.State;

    /// <summary>Asks for a host and adds a host check for it; its details window edits it afterwards.</summary>
    public static async Task AddAsync(XamlRoot xamlRoot)
    {
        var name = new TextBox { Header = "Name", PlaceholderText = "The host, unless you name it" };
        var host = new TextBox
        {
            Header = "Host that answers when the network is there",
            PlaceholderText = "server.example.com, 10.1.2.3, or host:port to try a TCP port instead of ping"
        };
        var applications = State.Config.Applications.Where(app => !app.Disabled).Select(app => app.Name)
            .Order(StringComparer.CurrentCultureIgnoreCase).ToList();
        var connect = new ComboBox
        {
            Header = "Connect with (such as the script that adds the routes)",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = new List<string> { "(nothing)" }.Concat(applications).ToList(),
            SelectedIndex = 0
        };
        var error = new TextBlock { Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SystemFillColorCriticalBrush"] };

        var dialog = new ContentDialog
        {
            XamlRoot = xamlRoot,
            Title = "Add host check",
            Content = new StackPanel
            {
                Spacing = 8,
                MinWidth = 440,
                Children =
                {
                    new TextBlock
                    {
                        Text = "Shown with the networks, green while the host answers. Use it for a network that is no adapter of its own, such as a host reached through routes a script adds.",
                        TextWrapping = TextWrapping.Wrap,
                        Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
                    },
                    name, host, connect, error
                }
            },
            PrimaryButtonText = "Add",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary
        };
        dialog.PrimaryButtonClick += (_, args) =>
        {
            error.Text = HostChecks.Parse(host.Text) is null ? "Give a host name or address, optionally with :port." : string.Empty;
            args.Cancel = error.Text.Length > 0;
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return;
        }

        var settings = HostChecks.Add(State.Config, name.Text, host.Text, connect.SelectedIndex > 0 ? (string)connect.SelectedItem : null);
        State.Save();
        State.LogMessage($"Added host check '{settings.Name ?? settings.Host}'.");
    }
}
