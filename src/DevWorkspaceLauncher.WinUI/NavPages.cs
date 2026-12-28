using DevWorkspaceLauncher.WinUI.Pages;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Markup;
using Microsoft.UI.Xaml.Media;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>A tab of the main window: its id in <see cref="NavigationLayout"/>, name, icon and page.</summary>
internal sealed record NavPage(string Id, string Text, Func<IconElement> Icon, Type Page, string? Parameter = null);

/// <summary>The main window's tabs, which the user can reorder and hide (<see cref="NavigationLayout"/>).</summary>
internal static class NavPages
{
    /// <summary>
    /// A ribbon folded into a "&lt;", after the VS Code icon, in a 16 x 16 box; the inner triangle is a hole.
    /// </summary>
    private const string VsCodeGeometry =
        "F0 M11.3,0.8 L15.2,2.6 L15.2,13.4 L11.3,15.2 L4.6,9.1 L1.8,11.2 L0.8,10.7 L0.8,5.3 L1.8,4.8 L4.6,6.9 Z " +
        "M11.3,4.7 L6.6,8 L11.3,11.3 Z";

    public static readonly IReadOnlyList<NavPage> All =
    [
        new(NavigationLayout.Start, "Start", () => Glyph(""), typeof(StartPage)),
        new("activities", "Activities", () => Glyph(""), typeof(LaunchItemsPage), LaunchItemsPage.ActivitiesOnly),
        new("workspaces", "VS Code workspaces", VsCodeIcon, typeof(WorkspacesPage)),
        new("rdp", "RDP sessions", () => Glyph(""), typeof(RdpSessionsPage)),
        new("ssh", "SSH hosts", () => Glyph(""), typeof(SshHostsPage)),
        new("actions", "Actions", () => Glyph(""), typeof(ActionsPage)),
        new("networks", "Networks", () => Glyph(""), typeof(NetworksPage)),
        new("tunnels", "SSH tunnels", () => Glyph("\uE71B"), typeof(TunnelsPage)),
        new("all", "All items", () => Glyph(""), typeof(LaunchItemsPage)),
        new("log", "Activity log", () => Glyph(""), typeof(LogPage))
    ];

    public static NavPage Get(string id) => All.First(page => page.Id == id);

    private static FontIcon Glyph(string glyph) => new() { Glyph = glyph };

    private static PathIcon VsCodeIcon() =>
        new() { Data = (Geometry)XamlBindingHelper.ConvertValue(typeof(Geometry), VsCodeGeometry) };
}
