using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// Asks which SSH host to tunnel RDP sessions through, then connects them. It offers the sessions' own
/// SSH tunnel first (when they share one), else the host used last time.
/// </summary>
internal static class SshTunnelDialog
{
    private static AppState State => App.State;

    public static Task ConnectAsync(XamlRoot root, RdpSession session) => ConnectAsync(root, [session]);

    public static async Task ConnectAsync(XamlRoot root, IReadOnlyList<RdpSession> sessions)
    {
        if (sessions.Count == 0)
        {
            State.LogMessage(LogCategory.Rdp, "No RDP session selected.");
            return;
        }

        var aliases = State.SshHosts.Select(host => host.Alias).ToList();
        if (aliases.Count == 0)
        {
            State.LogMessage(LogCategory.Rdp, $"No SSH hosts to tunnel through; add one on the SSH hosts tab ({State.SshConfigPath}).");
            return;
        }

        var own = sessions.Select(session => session.SshTunnel).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var preferred = (own is [{ } shared] ? shared : null) ?? State.Config.LastSshTunnelHost;
        var hosts = new ComboBox
        {
            Header = "SSH host",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = aliases,
            SelectedItem = aliases.FirstOrDefault(alias => string.Equals(alias, preferred, StringComparison.OrdinalIgnoreCase)) ?? aliases[0]
        };
        var note = new TextBlock
        {
            Text = $"Remote Desktop connects to a local port that ssh forwards to {(sessions is [var one] ? one.Host : "each computer")}, as the SSH host sees it. " +
                   "ssh logs in with your key (Copy key on the SSH hosts tab); it does not ask for a password.",
            TextWrapping = TextWrapping.Wrap,
            Foreground = (Microsoft.UI.Xaml.Media.Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
            Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"]
        };

        var dialog = new ContentDialog
        {
            XamlRoot = root,
            Title = sessions is [var single] ? $"Connect {single.Name} through an SSH tunnel" : $"Connect {sessions.Count} sessions through an SSH tunnel",
            Content = new StackPanel { Spacing = 8, MinWidth = 400, Children = { hosts, note } },
            PrimaryButtonText = "Connect",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary
        };

        if (await dialog.ShowAsync() == ContentDialogResult.Primary && hosts.SelectedItem is string alias)
        {
            State.ConnectRdp(sessions, alias);
        }
    }
}
