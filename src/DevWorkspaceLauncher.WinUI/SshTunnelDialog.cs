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

    /// <summary>
    /// The tunnel icon, a portal on a ground line drawn on 16x16 (Segoe Fluent Icons has no tunnel
    /// glyph). The XAML pages use the same path data.
    /// </summary>
    public const string IconData = "F0 M1,14 L1,8 A7,7 0 0 1 15,8 L15,14 Z M4,14 L4,8 A4,4 0 0 1 12,8 L12,14 Z M0,14 L16,14 L16,16 L0,16 Z";

    /// <summary>The tunnel icon at <paramref name="size"/> pixels.</summary>
    public static FrameworkElement CreateIcon(double size) => new Viewbox
    {
        Width = size,
        Height = size,
        Child = new PathIcon
        {
            Data = (Microsoft.UI.Xaml.Media.Geometry)Microsoft.UI.Xaml.Markup.XamlBindingHelper.ConvertValue(
                typeof(Microsoft.UI.Xaml.Media.Geometry), IconData)
        }
    };

    public static Task ConnectAsync(XamlRoot root, RdpSession session) => ConnectAsync(root, [session]);

    public static async Task ConnectAsync(XamlRoot root, IReadOnlyList<RdpSession> sessions)
    {
        if (!State.Config.SshTunnelsEnabled)
        {
            State.LogMessage(LogCategory.Rdp, "SSH tunnels are turned off; turn them on in Settings.");
            return;
        }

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
