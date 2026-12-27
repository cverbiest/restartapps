using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// What every grid offers on its selected rows - quick search, delete, add to activity - for whatever
/// the rows are: an <see cref="Activity"/>, <see cref="ActionConfiguration"/>, <see cref="RdpSession"/>,
/// <see cref="SshHost"/> or <see cref="WorkspaceRow"/>.
/// </summary>
internal static class ItemActions
{
    private static AppState State => App.State;

    /// <summary>Whether a row matches the quick search: every word appears in one of its fields.</summary>
    public static bool Matches(string query, params string?[] fields) =>
        query.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(word =>
            fields.Any(field => field?.Contains(word, StringComparison.CurrentCultureIgnoreCase) == true));

    /// <summary>The row count next to the search box: "12 hosts", or "3 of 12 hosts" while searching.</summary>
    public static string CountText(int shown, int total, string singular, string plural)
    {
        var noun = total == 1 ? singular : plural;
        return shown == total ? $"{total} {noun}" : $"{shown} of {total} {noun}";
    }

    public static string NameOf(object item) => item switch
    {
        Activity activity => activity.Name,
        ActionConfiguration action => action.Name,
        RdpSession session => session.Name,
        SshHost host => host.Alias,
        WorkspaceRow row => row.Name,
        _ => item.ToString() ?? string.Empty
    };

    /// <summary>
    /// Asks, then deletes the items. Actions and RDP sessions also leave the activities that use them; a
    /// workspace leaves the preferred list (VS Code's own recent list is not ours to change). Built-in
    /// actions cannot be deleted.
    /// </summary>
    public static async Task DeleteAsync(XamlRoot root, IReadOnlyList<object> items)
    {
        if (items.Count == 0)
        {
            State.LogMessage("Nothing selected.");
            return;
        }

        if (items.Any(item => item is BuiltInAction))
        {
            State.LogMessage("Built-in actions cannot be deleted; unpin them or take them out of their activities instead.");
            items = items.Where(item => item is not BuiltInAction).ToList();
            if (items.Count == 0)
            {
                return;
            }
        }

        var workspaces = items.OfType<WorkspaceRow>().ToList();
        if (workspaces.Count > 0 && workspaces.All(row => !row.Preferred))
        {
            State.LogMessage("Only preferred workspaces can be removed; the others are VS Code's recent list.");
            return;
        }

        var names = string.Join(", ", items.Take(10).Select(item => $"'{NameOf(item)}'"))
            + (items.Count > 10 ? $" and {items.Count - 10} more" : string.Empty);
        var usedIn = items.Any(item => item is ApplicationAction or RdpSession or SshHost)
            ? " Actions, RDP sessions and SSH hosts are also taken out of the activities that use them."
            : string.Empty;
        var sshHosts = items.OfType<SshHost>().ToList();
        var fromFile = sshHosts.Count > 0 ? $" SSH hosts are removed from {State.SshConfigPath}." : string.Empty;
        if (!await Dialogs.ConfirmAsync(root, "Delete", $"Delete {names}?{usedIn}{fromFile}"))
        {
            return;
        }

        // The file first: when it cannot be written, the hosts stay, pins and activities included.
        if (sshHosts.Count > 0 && !State.EditSshConfig(document => sshHosts.Aggregate(false, (any, host) => document.Remove(host.Alias) | any)))
        {
            items = items.Where(item => item is not SshHost).ToList();
            if (items.Count == 0)
            {
                return;
            }

            names = string.Join(", ", items.Select(item => $"'{NameOf(item)}'"));
        }

        var config = State.Config;
        foreach (var item in items)
        {
            switch (item)
            {
                case Activity activity:
                    config.Activities.Remove(activity);
                    break;

                case ApplicationAction app:
                    config.Actions.Remove(app);
                    ActivityOperations.RemoveAction(config, app.Name);
                    break;

                case RdpSession session:
                    config.RdpSessions.Remove(session);
                    ActivityOperations.RemoveRdpSession(config, session.Name);
                    break;

                case SshHost host:
                    ActivityOperations.RemoveSshHost(config, host.Alias);
                    break;

                case WorkspaceRow { Preferred: true } row:
                    config.Workspaces.RemoveAll(workspace => string.Equals(workspace.Uri, row.Uri, StringComparison.OrdinalIgnoreCase));
                    break;
            }
        }

        State.Save();
        State.LogMessage($"Deleted {names}.");
    }

    /// <summary>Whether <see cref="EditAsync"/> has a dialog for the item: built-in actions have nothing to edit.</summary>
    public static bool CanEdit(object item) => item is Activity or ApplicationAction or RdpSession or SshHost or WorkspaceRow;

    /// <summary>
    /// Opens the item's own edit dialog - an activity, application, RDP session, SSH host or workspace - and on OK
    /// saves it. A new name is carried into the activities that use the item.
    /// </summary>
    public static async Task EditAsync(XamlRoot root, object item)
    {
        var config = State.Config;
        switch (item)
        {
            case Activity activity:
                if (await ActivityEditor.EditAsync(root, activity))
                {
                    State.Save();
                    State.LogMessage(LogCategory.Activities, $"Updated activity '{activity.Name}'.");
                }

                return;

            case ApplicationAction app:
                var oldName = app.Name;
                if (await ApplicationEditor.EditAsync(root, app, "Edit application"))
                {
                    if (!string.Equals(oldName, app.Name, StringComparison.Ordinal))
                    {
                        ActivityOperations.RenameAction(config, oldName, app.Name);
                    }

                    State.Save();
                    State.LogMessage(LogCategory.Actions, $"Updated application '{app.Name}'.");
                }

                return;

            case BuiltInAction builtIn:
                State.LogMessage(LogCategory.Actions, $"'{builtIn.Name}' is built in; it has nothing to edit.");
                return;

            case RdpSession session:
                var oldSessionName = session.Name;
                if (await RdpSessionEditor.EditAsync(root, session, "Edit RDP session"))
                {
                    if (!string.Equals(oldSessionName, session.Name, StringComparison.Ordinal))
                    {
                        ActivityOperations.RenameRdpSession(config, oldSessionName, session.Name);
                    }

                    State.Save();
                    State.LogMessage(LogCategory.Rdp, $"Updated RDP session '{session.Name}'.");
                }

                return;

            case SshHost host:
                var oldAlias = host.Alias;
                if (await SshHostEditor.EditAsync(root, host.Entry, "Edit SSH host") is not { } fields
                    || !State.EditSshConfig(document => document.Update(oldAlias, fields)))
                {
                    return;
                }

                if (!string.Equals(oldAlias, fields.Alias, StringComparison.Ordinal))
                {
                    ActivityOperations.RenameSshHost(config, oldAlias, fields.Alias);
                    State.Save();
                }

                State.LogMessage(LogCategory.Ssh, $"Updated SSH host '{fields.Alias}'.");
                return;

            case WorkspaceRow row:
                if (await WorkspaceEditor.EditAsync(root, "Edit VS Code workspace", row.Name, row.Uri,
                        NetworkRequirements.OwnForWorkspace(config, row.Uri), row.Uri) is not { } workspace)
                {
                    return;
                }

                // State.Config, not config: the file may have been reloaded while the dialog was open.
                var updated = WorkspaceOperations.Update(State.Config, row.Uri, workspace);
                NetworkRequirements.Tidy(State.Config);
                State.Save();
                State.LogMessage(LogCategory.Workspaces, $"Updated workspace '{updated.Name}'.");
                return;
        }
    }

    /// <summary>
    /// Fills an "Add to activity" menu each time it opens: the activities, then New activity. The
    /// chosen activity gets the rows <paramref name="selected"/> returns at that moment.
    /// </summary>
    public static void AttachActivityMenu(MenuFlyout menu, Func<XamlRoot> root, Func<IReadOnlyList<object>> selected)
    {
        menu.Opening += (_, _) =>
        {
            menu.Items.Clear();
            foreach (var activity in State.Config.Activities)
            {
                var item = new MenuFlyoutItem { Text = activity.Name };
                item.Click += (_, _) => AddTo(activity, selected());
                menu.Items.Add(item);
            }

            if (menu.Items.Count > 0)
            {
                menu.Items.Add(new MenuFlyoutSeparator());
            }

            var create = new MenuFlyoutItem { Text = "New activity…", Icon = new FontIcon { Glyph = "" } };
            create.Click += async (_, _) =>
            {
                var items = selected();
                if (items.Count == 0)
                {
                    State.LogMessage("Nothing selected.");
                    return;
                }

                var name = await Dialogs.PromptAsync(root(), "New activity", "Activity name:", string.Empty);
                if (string.IsNullOrWhiteSpace(name))
                {
                    return;
                }

                var activity = new Activity { Name = ActivityOperations.UniqueName(State.Config.Activities, name.Trim()) };
                State.Config.Activities.Add(activity);
                AddTo(activity, items);
            };
            menu.Items.Add(create);
        };
    }

    private static void AddTo(Activity activity, IReadOnlyList<object> items)
    {
        if (items.Count == 0)
        {
            State.LogMessage("Nothing selected.");
            return;
        }

        var added = 0;
        foreach (var item in items)
        {
            switch (item)
            {
                case ActionConfiguration action when ActivityOperations.AddAction(activity, action):
                case RdpSession session when ActivityOperations.AddRdpSession(activity, session.Name):
                case SshHost host when ActivityOperations.AddSshHost(activity, host.Alias):
                case WorkspaceRow row when ActivityOperations.AddWorkspace(activity, row.Uri):
                    added++;
                    break;

                case Activity:
                    State.LogMessage($"'{NameOf(item)}' is an activity; activities inside activities are not supported yet.");
                    break;
            }
        }

        State.Save();
        var already = items.Count(item => item is not Activity) - added;
        var suffix = already > 0 ? $" ({already} already in it)" : string.Empty;
        State.LogMessage($"Added {added} item(s) to activity '{activity.Name}'.{suffix}");
    }
}
