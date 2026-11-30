namespace DevWorkspaceLauncher.WinUI;

/// <summary>A <see cref="WorkspaceRow"/> as the VS Code workspaces list shows it.</summary>
public sealed class WorkspaceItem(WorkspaceRow row) : GridRow<WorkspaceItem>
{
    public WorkspaceRow Row { get; private set; } = row;

    public override string Key => Row.Uri;

    protected override void CopyFrom(WorkspaceItem fresh) => Row = fresh.Row;

    public string Name => Row.Name;

    /// <summary>The name with the remote host after it, so "develop" here and on a server differ.</summary>
    public string Title => VsCodeUri.Title(Row.Name, Row.Uri);

    public string Location => Row.Location;
    public string Uri => Row.Uri;
    public bool IsOpen => Row.IsOpen;
    public string Status => Row.IsOpen ? "Open" : string.Empty;

    /// <summary>The network it needs, by name: its own, else its SSH host's (said so); empty for none.</summary>
    public string Network => NetworkText(Row);

    public static string NetworkText(WorkspaceRow row)
    {
        var config = App.State.Config;
        if (NetworkRequirements.OwnForWorkspace(config, row.Uri) is { } own)
        {
            return NetworkMenu.Text(own);
        }

        return NetworkRequirements.ForWorkspace(config, row.Uri) is { } inherited
            ? $"{NetworkMenu.Text(inherited)} (SSH host)"
            : string.Empty;
    }

    public string NetworkTooltip => Network.Length == 0
        ? "Needs no particular network. Use Network on the toolbar to set one."
        : $"Needs {Network}: launching it while that is not there offers to connect it first.";

    public string LastUsedText => Row.LastUsed?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? string.Empty;

    /// <summary>Filled star for a preferred workspace, outline otherwise (Segoe Fluent Icons).</summary>
    public string PreferredGlyph => Row.Preferred ? "" : "";

    public Microsoft.UI.Xaml.Media.Brush PreferredBrush => LaunchItem.PinBrush(Row.Preferred);

    public string PreferredTooltip => Row.Preferred
        ? "Preferred. Click to remove it from the preferred list."
        : "Keep this workspace on the preferred list.";
}
