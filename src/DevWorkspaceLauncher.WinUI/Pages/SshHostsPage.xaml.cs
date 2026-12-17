using System.Collections.ObjectModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Navigation;

namespace DevWorkspaceLauncher.WinUI.Pages;

/// <summary>
/// The hosts in ~/.ssh/config: connect, add, edit, delete, pin as favorite. The file is the list; edits
/// are written into it, leaving everything else in it as it was.
/// </summary>
public sealed partial class SshHostsPage : Page
{
    private readonly ObservableCollection<SshHostItem> _items = [];
    private readonly ColumnSort<SshHost> _sort;

    private static AppState State => App.State;

    public SshHostsPage()
    {
        InitializeComponent();
        List.ItemsSource = _items;
        CopyMenu.Attach<SshHostItem>(List, CopyMenuFlyout,
            [("host", item => item.Alias), ("host name", item => item.HostName.Length > 0 ? item.HostName : item.Alias),
             ("ssh command", item => $"ssh {item.Alias}")],
            [item => item.Alias, item => item.HostName, item => item.User, item => item.IdentityFile, item => item.SshTunnel, item => item.Also, item => item.Network]);
        Intro.Text = $"The hosts in {State.SshConfigPath}. Double-click a host to connect (in WezTerm or Windows Terminal, as chosen in Settings); pin it to put it on the start page and in the tray. Edit changes the host name, user, identity file and SSH tunnel (ProxyJump: connect through another host); anything else is edited in the file itself.";
        ItemActions.AttachActivityMenu(ActivityMenu, () => XamlRoot, () => Selected().Cast<object>().ToList());
        NetworkMenu.Attach(NetworkMenuFlyout, () => Selected().Cast<object>().ToList());
        _sort = new ColumnSort<SshHost>(Refresh,
            (FavHeader, host => host.Favorite ? 0 : 1),
            (AliasHeader, host => host.Alias),
            (HostNameHeader, host => host.HostName),
            (UserHeader, host => host.User),
            (IdentityHeader, host => host.IdentityFile),
            (TunnelHeader, host => host.SshTunnel),
            (AlsoHeader, host => host.Also),
            (NetworkHeader, host => NetworkMenu.Text(host.Network)));
        _filters = new ColumnFilters<SshHost>(Refresh,
            (FavHeader, "pin", host => ColumnFilter.Pinned(host.Favorite)),
            (UserHeader, "user", host => host.User),
            (IdentityHeader, "identity file", host => host.IdentityFile),
            (TunnelHeader, "SSH tunnel", host => host.SshTunnel),
            (NetworkHeader, "network", host => NetworkMenu.Text(host.Network)));
    }

    private readonly ColumnFilters<SshHost> _filters;

    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        State.ConfigurationChanged += State_Changed;
        State.ReloadSshHosts();
        Refresh();
    }

    protected override void OnNavigatedFrom(NavigationEventArgs e)
    {
        State.ConfigurationChanged -= State_Changed;
    }

    private void State_Changed(object? sender, EventArgs e) => Refresh();

    private void Search_TextChanged(object sender, TextChangedEventArgs e) => Refresh();

    /// <summary>Reads ~/.ssh/config again, for changes made outside the launcher.</summary>
    private void Refresh_Click(object sender, RoutedEventArgs e)
    {
        State.ReloadSshHosts();
        Refresh();
    }

    /// <summary>Saving (a pin, an edit) refreshes the list; only the rows that changed are touched.</summary>
    private void Refresh()
    {
        var hosts = State.SshHosts;
        GridRows.Sync(List, _items, _sort.Apply(_filters.Apply(hosts).Where(host =>
                ItemActions.Matches(Search.Text, host.Alias, host.HostName, host.User, host.IdentityFile, host.SshTunnel, host.Also, NetworkMenu.Text(host.Network))))
            .Select(host => new SshHostItem(host)).ToList());

        Count.Text = ItemActions.CountText(_items.Count, hosts.Count, "host", "hosts");
    }

    private List<SshHost> Selected() => List.SelectedItems.OfType<SshHostItem>().Select(item => item.Host).ToList();

    private void Connect_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected();
        if (selected.Count == 0)
        {
            State.LogMessage(LogCategory.Ssh, "No SSH host selected.");
            return;
        }

        State.ConnectSsh(selected);
    }

    private void List_DoubleTapped(object sender, DoubleTappedRoutedEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is SshHostItem item
            && !LaunchItemsPage.IsInButton(e.OriginalSource as DependencyObject))
        {
            State.ConnectSsh(item.Host);
        }
    }

    private void Favorite_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: SshHostItem item })
        {
            FavoriteOrdering.Toggle(item.Host);
            State.Save();
        }
    }

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        if (await SshHostEditor.EditAsync(XamlRoot, null, "Add SSH host") is { } fields
            && State.EditSshConfig(document =>
            {
                document.Add(fields);
                return true;
            }))
        {
            State.LogMessage(LogCategory.Ssh, $"Added SSH host '{fields.Alias}'.");
        }
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected();
        if (selected.Count != 1)
        {
            State.LogMessage(LogCategory.Ssh, "Select one SSH host to edit.");
            return;
        }

        await ItemActions.EditAsync(XamlRoot, selected[0]);
    }

    /// <summary>
    /// Opens the editor on the selected host under a new alias; OK adds a copy of its whole entry just
    /// below it, with the edited fields, and gives the copy the same network.
    /// </summary>
    private async void Duplicate_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected();
        if (selected.Count != 1)
        {
            State.LogMessage(LogCategory.Ssh, "Select one SSH host to duplicate.");
            return;
        }

        var original = selected[0];
        var alias = DuplicateNames.ForAlias(original.Alias, State.SshHosts.Select(host => host.Alias));
        // The other patterns of the Host line are not copied, so the dialog does not mention them.
        if (await SshHostEditor.EditAsync(XamlRoot, original.Entry with { Alias = alias, OtherPatterns = [] }, "Duplicate SSH host") is not { } fields
            || !State.EditSshConfig(document => document.Duplicate(original.Alias, fields)))
        {
            return;
        }

        if (original.Network is { } network
            && State.SshHosts.FirstOrDefault(host => string.Equals(host.Alias, fields.Alias, StringComparison.OrdinalIgnoreCase)) is { } added)
        {
            added.Network = network;
            State.Save();
        }

        State.LogMessage(LogCategory.Ssh, $"Added SSH host '{fields.Alias}', a copy of '{original.Alias}'.");
    }

    private async void Delete_Click(object sender, RoutedEventArgs e) =>
        await ItemActions.DeleteAsync(XamlRoot, Selected().Cast<object>().ToList());

    /// <summary>ssh-copy-id: after saying which key goes where, copies it to each selected host.</summary>
    private async void CopyId_Click(object sender, RoutedEventArgs e)
    {
        var selected = Selected();
        if (selected.Count == 0)
        {
            State.LogMessage(LogCategory.Ssh, "No SSH host selected.");
            return;
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var withKey = new List<(SshHost Host, string PublicKey)>();
        foreach (var host in selected)
        {
            if (SshCopyId.FindPublicKey(host.IdentityFile, home, File.Exists) is { } key)
            {
                withKey.Add((host, key));
            }
            else
            {
                State.LogMessage(LogCategory.Ssh, host.IdentityFile.Length > 0
                    ? $"No public key for {host.Alias}: {host.IdentityFile}.pub is not there."
                    : $"No public key for {host.Alias}: create one with 'ssh-keygen -t ed25519', then try again.");
            }
        }

        if (withKey.Count == 0)
        {
            return;
        }

        var list = string.Join("\n", withKey.Select(entry => $"• {entry.PublicKey} → {entry.Host.Alias}"));
        if (!await Dialogs.ConfirmAsync(XamlRoot, "Copy SSH key",
                $"Add your public key to ~/.ssh/authorized_keys on the host, so ssh stops asking for the password?\n\n{list}\n\n" +
                "ssh asks for the password once per host, in a console window."))
        {
            return;
        }

        await State.CopySshIdAsync(withKey);
    }

    private void OpenFile_Click(object sender, RoutedEventArgs e) => ConfigFileOpener.Open(State.SshConfigPath, State.Logger(LogCategory.Ssh));
}
