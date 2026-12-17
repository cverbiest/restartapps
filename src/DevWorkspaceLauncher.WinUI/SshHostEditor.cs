using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>The dialog that adds or edits an SSH host in the ssh config file.</summary>
internal static class SshHostEditor
{
    private static AppState State => App.State;

    /// <summary>Shows the host's fields in a dialog; returns them on OK, null on Cancel.</summary>
    public static async Task<SshHostFields?> EditAsync(XamlRoot root, SshHostEntry? entry, string title)
    {
        var alias = new TextBox { Header = "Host (the alias you connect to)", Text = entry?.Alias ?? string.Empty };
        var hostName = new TextBox { Header = "Host name (empty: the alias itself)", Text = entry?.HostName ?? string.Empty };
        var user = new TextBox { Header = "User (empty: your Windows user name)", Text = entry?.User ?? string.Empty };
        var identityFile = new TextBox
        {
            Header = "Identity file (optional, e.g. ~/.ssh/id_ed25519)",
            Text = entry?.IdentityFile ?? string.Empty
        };
        // The SSH tunnel is ssh's ProxyJump: pick another host, or type user@host:port or a comma-separated chain.
        var tunnel = new ComboBox
        {
            Header = "SSH tunnel: connect through this SSH host (ProxyJump; empty: directly)",
            IsEditable = true,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = State.SshHosts.Select(host => host.Alias)
                .Where(other => !string.Equals(other, entry?.Alias, StringComparison.OrdinalIgnoreCase)).ToList(),
            Text = entry?.ProxyJump ?? string.Empty
        };
        var also = string.Join(", ", (entry?.OtherPatterns ?? []).Concat(entry?.MoreIdentityFiles ?? []));
        var note = new TextBlock
        {
            Text = also.Length == 0 ? string.Empty : $"Also in this entry, kept as is: {also}",
            TextWrapping = TextWrapping.Wrap,
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
            Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"]
        };
        var error = new TextBlock { Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["SystemFillColorCriticalBrush"] };

        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = title,
            Content = new StackPanel { Spacing = 8, MinWidth = 400, Children = { alias, hostName, user, identityFile, tunnel, note, error } },
            PrimaryButtonText = "OK",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary
        };

        dialog.PrimaryButtonClick += (_, args) =>
        {
            var newAlias = alias.Text.Trim();
            var through = tunnel.Text.Trim();
            var duplicate = State.SshHosts.Any(other => !string.Equals(other.Alias, entry?.Alias, StringComparison.OrdinalIgnoreCase)
                && string.Equals(other.Alias, newAlias, StringComparison.OrdinalIgnoreCase));
            error.Text = newAlias.Length == 0 ? "Give the host an alias."
                : !SshConfigDocument.IsValidAlias(newAlias) ? "The alias is one word, without * ? ! # or quotes."
                : duplicate ? $"There is already a host '{newAlias}'."
                : string.Equals(through, newAlias, StringComparison.OrdinalIgnoreCase) ? "A host cannot tunnel through itself."
                : through.Any(char.IsWhiteSpace) ? "The SSH tunnel is one host, or hosts separated by commas without spaces."
                : string.Empty;
            args.Cancel = error.Text.Length > 0;
        };

        if (await dialog.ShowAsync() != ContentDialogResult.Primary)
        {
            return null;
        }

        return new SshHostFields(alias.Text.Trim(), NullIfEmpty(hostName.Text), NullIfEmpty(user.Text), NullIfEmpty(identityFile.Text),
            NullIfEmpty(tunnel.Text));
    }

    private static string? NullIfEmpty(string text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
