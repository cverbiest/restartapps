using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// How a host check tries its host - ping, a TCP port or an HTTP(S) request - and what it tries, for the
/// "Add host check" dialog and a host check's details window. It edits the one stored text
/// (<see cref="NetworkInterfaceSettings.Host"/>): <c>host</c>, <c>host:port</c> or a URL.
/// </summary>
internal sealed class HostCheckEditor
{
    private static readonly string[] MethodLabels =
    [
        "Ping",
        "TCP port - connects, no login (such as SSH on 22)",
        "HTTP(S) request - any response counts"
    ];

    private readonly ComboBox _method;
    private readonly TextBox _host;
    private readonly ComboBox _port;
    private readonly TextBlock _hint;

    public HostCheckEditor(string? target)
    {
        _method = new ComboBox
        {
            Header = "Check by",
            HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = MethodLabels
        };
        _host = new TextBox();
        _port = new ComboBox
        {
            Header = "Port",
            IsEditable = true,
            MinWidth = 160,
            ItemsSource = HostChecks.CommonPorts.Select(entry => $"{entry.Port} ({entry.Service})").ToList()
        };
        _hint = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],
            Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"]
        };

        var parsed = HostChecks.ParseTarget(target);
        _host.Text = parsed switch
        {
            null => target ?? string.Empty,
            { Method: HostCheckMethod.Http } => parsed.ToString(),
            _ => parsed.Host
        };
        _port.Text = parsed is { Method: HostCheckMethod.Tcp, Port: { } port } ? PortLabel(port) : PortLabel(22);
        _method.SelectedIndex = (int)(parsed?.Method ?? HostCheckMethod.Ping);
        _method.SelectionChanged += (_, _) => MethodChanged();
        Show();

        View = new StackPanel { Spacing = 8, Children = { _method, _host, _port, _hint } };
    }

    public FrameworkElement View { get; }

    private HostCheckMethod Method => (HostCheckMethod)Math.Max(0, _method.SelectedIndex);

    /// <summary>The text to store, or null with <paramref name="error"/> saying what is wrong.</summary>
    public string? Target(out string error)
    {
        error = string.Empty;
        var text = _host.Text.Trim();
        var parsed = HostChecks.ParseTarget(text);
        switch (Method)
        {
            case HostCheckMethod.Http:
                if (parsed is { Method: HostCheckMethod.Http })
                {
                    return parsed.ToString();
                }

                error = "Give a URL starting with http:// or https://.";
                return null;

            case HostCheckMethod.Tcp:
                if (parsed is not { Method: HostCheckMethod.Ping })
                {
                    error = "Give a host name or address, without a port: the port has its own box.";
                    return null;
                }

                if (ParsePort(_port.Text) is not { } port)
                {
                    error = "Give a port from 1 to 65535.";
                    return null;
                }

                return new HostCheckTarget(HostCheckMethod.Tcp, parsed.Host, port).ToString();

            default:
                if (parsed is { Method: HostCheckMethod.Ping })
                {
                    return parsed.ToString();
                }

                error = parsed is { Method: HostCheckMethod.Tcp }
                    ? "A ping has no port; choose TCP port to try one."
                    : "Give a host name or address.";
                return null;
        }
    }

    /// <summary>Carries the host over to the new method: a URL gets its host back, a host gets https:// in front.</summary>
    private void MethodChanged()
    {
        var parsed = HostChecks.ParseTarget(_host.Text);
        if (Method == HostCheckMethod.Http && parsed is { Method: not HostCheckMethod.Http })
        {
            _host.Text = $"https://{(parsed.Host.Contains(':') ? $"[{parsed.Host}]" : parsed.Host)}/";
        }
        else if (Method != HostCheckMethod.Http && parsed is { Method: HostCheckMethod.Http })
        {
            _host.Text = parsed.Host;
        }

        Show();
    }

    private void Show()
    {
        _port.Visibility = Method == HostCheckMethod.Tcp ? Visibility.Visible : Visibility.Collapsed;
        (_host.Header, _host.PlaceholderText, _hint.Text) = Method switch
        {
            HostCheckMethod.Http => ("URL", "https://intranet.example.com/",
                "Reachable when the server answers at all - a 401 or 404 too, and a self-signed certificate is fine. Goes through the system proxy."),
            HostCheckMethod.Tcp => ("Host", "server.example.com or 10.1.2.3",
                "Reachable when a TCP connection to the port is made; it is closed straight away. Works where ping is blocked."),
            _ => ("Host", "server.example.com or 10.1.2.3",
                "Reachable when the host answers a ping. Many firewalls block ping: use TCP port then.")
        };
    }

    private static string PortLabel(int port) =>
        HostChecks.CommonPorts.FirstOrDefault(entry => entry.Port == port) is { Service: not null } known && known.Port == port
            ? $"{port} ({known.Service})"
            : port.ToString(CultureInfo.InvariantCulture);

    /// <summary>The port at the start of the text, such as <c>22</c> from <c>22 (SSH)</c>.</summary>
    internal static int? ParsePort(string? text)
    {
        var digits = new string((text ?? string.Empty).Trim().TakeWhile(char.IsAsciiDigit).ToArray());
        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var port) && port is > 0 and <= 65535
            ? port
            : null;
    }
}
