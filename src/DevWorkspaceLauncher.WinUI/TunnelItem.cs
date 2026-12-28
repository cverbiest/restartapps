using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Media;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>An <see cref="ActiveTunnel"/> as the SSH tunnels list shows it.</summary>
public sealed class TunnelItem(ActiveTunnel tunnel) : GridRow<TunnelItem>
{
    public ActiveTunnel Tunnel { get; private set; } = tunnel;

    public override string Key => $"{Tunnel.ProcessId}/{Tunnel.Started.Ticks}";

    protected override void CopyFrom(TunnelItem fresh) => Tunnel = fresh.Tunnel;

    public string Target => Tunnel.Target;
    public string Through => Tunnel.Through;
    public string LocalPort => Tunnel.LocalPort;
    public string UsedBy => Tunnel.UsedBy;
    public string Since => Tunnel.Started.ToString("yyyy-MM-dd HH:mm");
    public string Status => StatusText(Tunnel);

    public static string StatusText(ActiveTunnel tunnel) => tunnel.State switch
    {
        ActiveTunnelState.InUse => "In use",
        ActiveTunnelState.LeftOver => "Left over",
        _ => "Idle"
    };

    public Brush StatusBrush => (Brush)Application.Current.Resources[Tunnel.State switch
    {
        ActiveTunnelState.InUse => "SystemFillColorSuccessBrush",
        ActiveTunnelState.LeftOver => "SystemFillColorCautionBrush",
        _ => "TextFillColorSecondaryBrush"
    }];

    public string StatusTooltip => Tunnel.State switch
    {
        ActiveTunnelState.InUse => "Something is connected through it; closing it drops that connection.",
        ActiveTunnelState.LeftOver => "The launcher that opened it was stopped before it could close it, and nothing uses it any more.",
        _ => "Open, but nothing is connected through it now."
    };
}
