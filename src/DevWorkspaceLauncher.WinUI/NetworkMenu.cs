using Microsoft.UI.Xaml.Controls;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// The "Network" menu on the RDP sessions, SSH hosts and VS Code workspaces tabs: which network the
/// selected rows need, so launching them asks to connect it first when it is not there (<see cref="NetworkGate"/>).
/// </summary>
internal static class NetworkMenu
{
    private static AppState State => App.State;

    /// <summary>
    /// Fills <paramref name="menu"/> each time it opens. <paramref name="selected"/> gives the selected
    /// <see cref="RdpSession"/>, <see cref="SshHost"/> or <see cref="WorkspaceRow"/> objects.
    /// </summary>
    public static void Attach(MenuFlyout menu, Func<IReadOnlyList<object>> selected) =>
        menu.Opening += (_, _) => Fill(menu, selected());

    /// <summary>The network's name for a grid's Network column; empty for none.</summary>
    public static string Text(string? id) => id is null ? string.Empty : NetworkRequirements.NameOf(State.Config, id);

    /// <summary>A network to pick in a dialog; no status when it is only known by its id.</summary>
    public sealed record Choice(string Id, string Text, NetworkInterfaceStatus? Status);

    /// <summary>The networks to pick from in a dialog, with <paramref name="current"/> always among them.</summary>
    public static List<Choice> Choices(string? current)
    {
        var choices = Listed(current).Select(network => new Choice(network.Status.Id, network.Text, network.Status)).ToList();
        if (current is not null && !choices.Any(choice => string.Equals(choice.Id, current, StringComparison.OrdinalIgnoreCase)))
        {
            choices.Add(new Choice(current, Text(current), null));
        }

        return choices;
    }

    /// <summary>The networks by kind and name, without the hidden ones unless it is <paramref name="current"/>.</summary>
    private static IEnumerable<(NetworkInterfaceStatus Status, string Text)> Listed(string? current) =>
        NetworkStatus.Listed(State.Config.NetworkInterfaces.ToList())
            .Where(status => NetworkInterfaceSettings.Find(State.Config, status.Id)?.Hidden != true
                || string.Equals(status.Id, current, StringComparison.OrdinalIgnoreCase))
            .Select(status => (Status: status, Name: status.DisplayName(NetworkInterfaceSettings.Find(State.Config, status.Id))))
            .OrderBy(network => network.Status.Kind)
            .ThenBy(network => network.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select(network => (network.Status, $"{network.Name} ({network.Status.KindText})"));

    private static void Fill(MenuFlyout menu, IReadOnlyList<object> selected)
    {
        menu.Items.Clear();
        if (selected.Count == 0)
        {
            menu.Items.Add(new MenuFlyoutItem { Text = "Select the rows that need a network first", IsEnabled = false });
            return;
        }

        var current = selected.Select(OwnNetwork).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var shared = current.Count == 1 ? current[0] : "\n(mixed)";

        var none = new ToggleMenuFlyoutItem { Text = "No network needed", IsChecked = shared is null };
        none.Click += (_, _) => Apply(selected, null);
        menu.Items.Add(none);
        menu.Items.Add(new MenuFlyoutSeparator());

        foreach (var (status, text) in Listed(shared))
        {
            var item = new ToggleMenuFlyoutItem
            {
                Text = text,
                IsChecked = string.Equals(status.Id, shared, StringComparison.OrdinalIgnoreCase)
            };
            item.Click += (_, _) => Apply(selected, status);
            menu.Items.Add(item);
        }

        if (selected.Any(target => target is WorkspaceRow row && NetworkRequirements.SshAlias(row.Uri) is not null))
        {
            menu.Items.Add(new MenuFlyoutSeparator());
            menu.Items.Add(new MenuFlyoutItem
            {
                Text = "A workspace on an SSH host needs the host's network unless set here",
                IsEnabled = false
            });
        }
    }

    private static string? OwnNetwork(object target) => target switch
    {
        RdpSession session => session.Network,
        SshHost host => host.Network,
        WorkspaceRow row => NetworkRequirements.OwnForWorkspace(State.Config, row.Uri),
        _ => null
    };

    private static void Apply(IReadOnlyList<object> selected, NetworkInterfaceStatus? network)
    {
        var id = network?.Id;
        foreach (var target in selected)
        {
            switch (target)
            {
                case RdpSession session:
                    session.Network = id;
                    break;

                case SshHost host:
                    host.Network = id;
                    break;

                case WorkspaceRow row:
                    var favorite = State.Config.Workspaces.FirstOrDefault(candidate =>
                        string.Equals(candidate.Uri, row.Uri, StringComparison.OrdinalIgnoreCase));
                    if (favorite is null && id is not null)
                    {
                        // Only preferred workspaces have settings; this makes it one.
                        favorite = new WorkspaceFavorite { Name = row.Name, Uri = row.Uri };
                        State.Config.Workspaces.Add(favorite);
                        State.LogMessage(LogCategory.Network, $"Added {row.Name} to the preferred workspaces, to remember its network.");
                    }

                    if (favorite is not null)
                    {
                        favorite.Network = id;
                    }

                    break;
            }
        }

        if (network is not null)
        {
            NetworkRequirements.Remember(State.Config, network);
        }

        NetworkRequirements.Tidy(State.Config);
        State.Save();
        State.LogMessage(LogCategory.Network, network is null
            ? $"{selected.Count} item(s) need no network."
            : $"{selected.Count} item(s) need {NetworkRequirements.NameOf(State.Config, network.Id)}.");
    }
}
