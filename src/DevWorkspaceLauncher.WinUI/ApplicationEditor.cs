using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>The dialog that adds or edits an application action.</summary>
internal static class ApplicationEditor
{
    private static AppState State => App.State;

    private static readonly string[] OutputChoices = ["Not captured (only its own window)", "In the activity log", "In an output window"];

    /// <summary>Shows the application's fields in a dialog and writes them back on OK.</summary>
    public static async Task<bool> EditAsync(XamlRoot root, ApplicationAction app, string title)
    {
        var name = new TextBox { Header = "Name", Text = app.Name };
        var commandline = new TextBox { Header = "Command line (%VARIABLES% allowed)", Text = app.Commandline };
        var stopMethod = new ComboBox
        {
            Header = "Stop by",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = Enum.GetNames<StopMethod>(),
            SelectedItem = app.StopMethod.ToString()
        };
        var aumid = new TextBox
        {
            Header = "Window AppUserModelID (for Stop by Window; * and ? allowed)",
            Text = app.WindowAumid ?? string.Empty
        };
        // The order of OutputChoices follows OutputCapture: None, Log, Window.
        var output = new ComboBox
        {
            Header = "Show output (for scripts and command-line programs)",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = OutputChoices,
            SelectedIndex = (int)app.Output
        };
        ToolTipService.SetToolTip(output, "Captures what it prints - also when it runs as administrator - while its own console window still shows it and can ask for input.");
        var administrator = new CheckBox { Content = "Run as administrator (asks through the Windows UAC prompt)", IsChecked = app.RunAsAdministrator };
        var disabled = new CheckBox { Content = "Disabled (kept in the file, ignored everywhere)", IsChecked = app.Disabled };
        var error = new TextBlock { Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SystemFillColorCriticalBrush"] };

        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = new StackPanel { Spacing = 8, MinWidth = 440, Children = { name, commandline, stopMethod, aumid, output, administrator, disabled, error } },
            PrimaryButtonText = "OK",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary
        };

        dialog.PrimaryButtonClick += (_, args) =>
        {
            var newName = name.Text.Trim();
            var duplicate = State.Config.Actions.Any(other => !ReferenceEquals(other, app)
                && string.Equals(other.Name, newName, StringComparison.OrdinalIgnoreCase));
            error.Text = newName.Length == 0 ? "Give the application a name."
                : duplicate ? $"There is already an action named '{newName}'."
                : commandline.Text.Trim().Length == 0 ? "Give the command line that starts it."
                : (string)stopMethod.SelectedItem == nameof(StopMethod.Window) && aumid.Text.Trim().Length == 0
                    ? "Stop by Window needs the window AppUserModelID."
                : string.Empty;
            args.Cancel = error.Text.Length > 0;
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return false;
        }

        app.Name = name.Text.Trim();
        app.Commandline = commandline.Text.Trim();
        app.StopMethod = Enum.Parse<StopMethod>((string)stopMethod.SelectedItem);
        app.WindowAumid = string.IsNullOrWhiteSpace(aumid.Text) ? null : aumid.Text.Trim();
        app.RunAsAdministrator = administrator.IsChecked == true;
        app.Output = (OutputCapture)output.SelectedIndex;
        app.Disabled = disabled.IsChecked == true;
        if (!app.CanStop)
        {
            app.Kill = false;
        }

        return true;
    }
}
