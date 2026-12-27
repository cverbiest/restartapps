namespace DevWorkspaceLauncher;

/// <summary>What the workspace editor returns. An empty name means that of the folder or file.</summary>
public sealed record WorkspaceFields(string Name, WorkspaceAddress Address, string? Network);

/// <summary>Adding and editing the preferred workspaces.</summary>
public static class WorkspaceOperations
{
    /// <summary>What is wrong with the fields, or null.</summary>
    /// <param name="editedUri">The workspace being edited; null when adding one.</param>
    public static string? Problem(ConfigurationFile config, WorkspaceFields fields, string? editedUri)
    {
        if (fields.Address.Problem() is { } problem)
        {
            return problem;
        }

        var uri = UriOf(fields, editedUri);
        return !Same(uri, editedUri) && Find(config, uri) is { } existing
            ? $"'{existing.Name}' already has this place and path. VS Code sees that as the same workspace, so change one of them."
            : null;
    }

    public static WorkspaceFavorite Add(ConfigurationFile config, WorkspaceFields fields)
    {
        var uri = fields.Address.ToUri();
        var added = new WorkspaceFavorite { Name = NameOf(fields, uri), Uri = uri, Network = fields.Network };
        config.Workspaces.Add(added);
        return added;
    }

    /// <summary>
    /// Changes a workspace; one that was only on VS Code's recent list becomes preferred. A new address is
    /// carried into the activities that use the workspace.
    /// </summary>
    public static WorkspaceFavorite Update(ConfigurationFile config, string editedUri, WorkspaceFields fields)
    {
        var uri = UriOf(fields, editedUri);
        var favorite = Find(config, editedUri);
        if (favorite is null)
        {
            favorite = new WorkspaceFavorite { Name = string.Empty, Uri = uri };
            config.Workspaces.Add(favorite);
        }

        favorite.Name = NameOf(fields, uri);
        favorite.Uri = uri;
        favorite.Network = fields.Network;

        if (!Same(uri, editedUri))
        {
            foreach (var activity in config.Activities)
            {
                if (activity.Workspaces.Any(item => Same(item.Uri, uri)))
                {
                    activity.Workspaces.RemoveAll(item => Same(item.Uri, editedUri));
                }

                foreach (var item in activity.Workspaces.Where(item => Same(item.Uri, editedUri)))
                {
                    item.Uri = uri;
                }
            }
        }

        return favorite;
    }

    /// <summary>An untouched address keeps the exact spelling VS Code gave it.</summary>
    private static string UriOf(WorkspaceFields fields, string? editedUri) =>
        editedUri is not null && WorkspaceAddress.Parse(editedUri) is { } before
            && before.Place.IsSame(fields.Address.Place) && before.Path == fields.Address.Path
            ? editedUri
            : fields.Address.ToUri();

    private static string NameOf(WorkspaceFields fields, string uri) =>
        string.IsNullOrWhiteSpace(fields.Name) ? VsCodeUri.Describe(uri).DisplayName : fields.Name.Trim();

    private static WorkspaceFavorite? Find(ConfigurationFile config, string uri) =>
        config.Workspaces.FirstOrDefault(favorite => Same(favorite.Uri, uri));

    private static bool Same(string? one, string? other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);
}
