using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>The dialog that adds or edits an RDP session.</summary>
internal static class RdpSessionEditor
{
    private static AppState State => App.State;

    private const string DefaultSize = "(full screen)";

    private const string NoTunnel = "(none: connect directly)";

    /// <summary>
    /// Shows the session's fields in a dialog and writes them back on OK. Only the common fields are
    /// here; anything else (raw options, a base .rdp file, display overrides) is edited in the file.
    /// </summary>
    public static async Task<bool> EditAsync(XamlRoot root, RdpSession session, string title)
    {
        var name = new TextBox { Header = "Name", Text = session.Name };
        var host = new TextBox { Header = "Computer (host or host:port)", Text = session.Host ?? string.Empty };
        // Editable: pick one of the DevLauncher_ credentials, or type any other generic credential's name.
        var known = ListCredentials();
        var credential = new ComboBox
        {
            Header = $"Credential (generic credential in Credential Manager; {CredentialStore.SessionCredentialPrefix}* listed)",
            IsEditable = true,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            PlaceholderText = "Empty: mstsc asks for the password",
            ItemsSource = known.Select(item => item.Name).ToList()
        };
        // Not Text in the initializer: an editable ComboBox without a selected item clears its text when
        // it loads, so the box showed empty and OK then saved the session without its credential.
        var currentCredential = session.Credential ?? string.Empty;
        var listed = known.Select(item => item.Name)
            .FirstOrDefault(item => string.Equals(item, currentCredential, StringComparison.OrdinalIgnoreCase));
        if (listed is not null)
        {
            credential.SelectedItem = listed;
        }
        else
        {
            credential.Loaded += (_, _) => credential.Text = currentCredential;
        }
        var credentialUser = new TextBlock
        {
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
            Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"]
        };

        void ShowCredentialUser(string text)
        {
            text = text.Trim();
            var match = known.FirstOrDefault(item => string.Equals(item.Name, text, StringComparison.OrdinalIgnoreCase));
            credentialUser.Text = text.Length == 0 ? string.Empty
                : match.Name is not null ? $"Logs in as {match.UserName ?? "(no username)"}"
                : text.StartsWith(CredentialStore.SessionCredentialPrefix, StringComparison.OrdinalIgnoreCase)
                    ? "Not in Credential Manager yet."
                    : string.Empty;
        }

        credential.SelectionChanged += (_, _) => ShowCredentialUser(credential.SelectedItem as string ?? credential.Text);
        credential.TextSubmitted += (_, args) => ShowCredentialUser(args.Text);
        ShowCredentialUser(currentCredential);
        var username = new TextBox
        {
            Header = "Username (optional, overrides the credential's)",
            Text = session.Username ?? string.Empty
        };
        var size = new ComboBox { Header = "Size", HorizontalAlignment = HorizontalAlignment.Stretch };
        size.Items.Add(DefaultSize);
        foreach (var preset in RdpPresets.All(State.Config))
        {
            size.Items.Add(preset.Name);
        }

        size.SelectedItem = size.Items.FirstOrDefault(item => string.Equals((string)item, session.Size, StringComparison.OrdinalIgnoreCase))
            ?? DefaultSize;
        var monitor = new NumberBox
        {
            Header = "Monitor (empty: primary)",
            Value = session.Monitor ?? double.NaN,
            Minimum = 1,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Compact
        };
        var windowTitle = new TextBox
        {
            Header = "Window title (optional; %s = computer, %u = user)",
            Text = session.Title ?? string.Empty
        };
        var admin = new CheckBox { Content = "Admin / console session", IsChecked = session.Admin == true };
        // The SSH hosts in ~/.ssh/config; one that is no longer there stays listed, so OK keeps it.
        var tunnelChoices = new List<string> { NoTunnel };
        tunnelChoices.AddRange(State.SshHosts.Select(sshHost => sshHost.Alias));
        if (session.SshTunnel is { } currentTunnel
            && !tunnelChoices.Contains(currentTunnel, StringComparer.OrdinalIgnoreCase))
        {
            tunnelChoices.Add(currentTunnel);
        }

        var tunnel = new ComboBox
        {
            Header = "SSH tunnel (connect through this SSH host)",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = tunnelChoices,
            SelectedItem = tunnelChoices.FirstOrDefault(choice => string.Equals(choice, session.SshTunnel, StringComparison.OrdinalIgnoreCase)) ?? NoTunnel
        };
        // Hidden, and left as it is, while SSH tunnels are turned off in Settings.
        tunnel.Visibility = State.Config.SshTunnelsEnabled ? Visibility.Visible : Visibility.Collapsed;
        ToolTipService.SetToolTip(tunnel, "Remote Desktop then connects to a local port that ssh forwards to the computer above, as the SSH host sees it. ssh logs in with your key (Copy key on the SSH hosts tab).");
        var error = new TextBlock { Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SystemFillColorCriticalBrush"] };

        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = new StackPanel { Spacing = 8, MinWidth = 400, Children = { name, host, credential, credentialUser, username, size, monitor, windowTitle, tunnel, admin, error } },
            PrimaryButtonText = "OK",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary
        };

        dialog.PrimaryButtonClick += (_, args) =>
        {
            var newName = name.Text.Trim();
            var duplicate = State.Config.RdpSessions.Any(other => !ReferenceEquals(other, session)
                && string.Equals(other.Name, newName, StringComparison.OrdinalIgnoreCase));
            error.Text = newName.Length == 0 ? "Give the session a name."
                : duplicate ? $"There is already a session named '{newName}'."
                : host.Text.Trim().Length == 0 ? "Give the computer to connect to."
                : string.Empty;
            args.Cancel = error.Text.Length > 0;
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return false;
        }

        session.Name = name.Text.Trim();
        session.Host = host.Text.Trim();
        // Text, not SelectedItem: after picking an item and then typing, SelectedItem is stale.
        session.Credential = NullIfEmpty(credential.Text);
        session.Username = NullIfEmpty(username.Text);
        session.Size = size.SelectedItem as string is { } chosen && chosen != DefaultSize ? chosen : null;
        session.Monitor = double.IsNaN(monitor.Value) ? null : (int)monitor.Value;
        session.Title = NullIfEmpty(windowTitle.Text);
        session.Admin = admin.IsChecked == true ? true : null;
        if (State.Config.SshTunnelsEnabled)
        {
            session.SshTunnel = tunnel.SelectedItem as string is { } chosenTunnel && chosenTunnel != NoTunnel ? chosenTunnel : null;
        }

        return true;
    }

    /// <summary>The DevLauncher_ credentials, or none when Credential Manager cannot be read.</summary>
    private static IReadOnlyList<(string Name, string? UserName)> ListCredentials()
    {
        try
        {
            return CredentialStore.ListGeneric(CredentialStore.SessionCredentialPrefix);
        }
        catch (Exception ex)
        {
            State.LogMessage(LogCategory.Rdp, $"Could not list credentials: {ex.Message}");
            return [];
        }
    }

    private static string? NullIfEmpty(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
