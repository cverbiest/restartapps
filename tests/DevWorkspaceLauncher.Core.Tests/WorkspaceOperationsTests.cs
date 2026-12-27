using DevWorkspaceLauncher;
using Xunit;

namespace DevWorkspaceLauncher.Core.Tests;

public sealed class WorkspaceOperationsTests
{
    // {"hostName":"dev-host-02.contoso.local","user":"alex"}
    private static readonly string HexHost = Convert.ToHexString(
        """{"hostName":"dev-host-02.contoso.local","user":"alex"}"""u8.ToArray()).ToLowerInvariant();

    [Theory]
    [InlineData("file:///c%3A/development/restartapps", @"c:\development\restartapps")]
    [InlineData("file:///c%3A/Program%20Files/x.code-workspace", @"c:\Program Files\x.code-workspace")]
    [InlineData("file:///d%3A/", @"d:\")]
    [InlineData("file://server01/share/my%20work", @"\\server01\share\my work")]
    [InlineData("vscode-remote://ssh-remote%2Bdev-host-01/home/alex%40contoso.local/develop", "/home/alex@contoso.local/develop")]
    [InlineData("vscode-remote://ssh-remote%2Bdev-host-01/", "/")]
    [InlineData("vscode-remote://ssh-remote%2Balex@contoso.local%40dev-host-01/home/alex", "/home/alex")]
    [InlineData("vscode-remote://wsl%2Bubuntu/home/alex", "/home/alex")]
    public void An_address_survives_being_taken_apart(string uri, string path)
    {
        var address = WorkspaceAddress.Parse(uri)!;
        Assert.Equal(path, address.Path);
        Assert.Null(address.Problem());
        Assert.Equal(uri, address.ToUri());
    }

    [Fact]
    public void An_encoded_ssh_host_is_kept_and_shown_readably()
    {
        var uri = $"vscode-remote://ssh-remote%2B{HexHost}/usr2/build";
        var address = WorkspaceAddress.Parse(uri)!;
        Assert.Equal(uri, address.ToUri());
        Assert.Equal("SSH: alex@dev-host-02.contoso.local", address.Place.Label);
        Assert.Equal("dev-host-02.contoso.local", NetworkRequirements.SshAlias(uri));
    }

    [Theory]
    [InlineData("dev-host-01")]
    [InlineData("Dev-Host-01")]
    public void An_ssh_place_leads_back_to_its_alias(string alias)
    {
        var uri = new WorkspaceAddress(WorkspacePlace.Ssh(alias), "/home/alex/develop").ToUri();
        Assert.Equal(alias, NetworkRequirements.SshAlias(uri));
        // VS Code lower-cases the authority.
        Assert.Equal(alias, NetworkRequirements.SshAlias(uri.Replace("%2B", "%2b").ToLowerInvariant()));
    }

    [Theory]
    [InlineData("\"C:\\work\\develop\\\"", "file:///c%3A/work/develop")]
    [InlineData("C:/work/develop", "file:///c%3A/work/develop")]
    public void A_typed_path_is_written_as_VS_Code_does(string typed, string uri) =>
        Assert.Equal(uri, new WorkspaceAddress(WorkspacePlace.ThisPc, typed).ToUri());

    [Fact]
    public void A_path_must_be_full()
    {
        Assert.NotNull(new WorkspaceAddress(WorkspacePlace.ThisPc, "develop").Problem());
        Assert.NotNull(new WorkspaceAddress(WorkspacePlace.ThisPc, "/home/alex").Problem());
        Assert.NotNull(new WorkspaceAddress(WorkspacePlace.ThisPc, " ").Problem());
        Assert.NotNull(new WorkspaceAddress(WorkspacePlace.Ssh("dev-host-01"), "~/develop").Problem());
        Assert.NotNull(new WorkspaceAddress(WorkspacePlace.Ssh("dev-host-01"), @"C:\work").Problem());
    }

    private const string Develop = "vscode-remote://ssh-remote%2Bdev-host-01/home/alex/develop";

    private static ConfigurationFile Config() => new()
    {
        Workspaces = [new WorkspaceFavorite { Name = "develop", Uri = Develop, WindowTitle = "develop*" }]
    };

    private static WorkspaceFields On(string alias, string name = "") =>
        new(name, new WorkspaceAddress(WorkspacePlace.Ssh(alias), "/home/alex/develop"), null);

    [Fact]
    public void Adding_the_same_address_twice_is_refused()
    {
        var config = Config();
        Assert.Contains("already", WorkspaceOperations.Problem(config, On("dev-host-01"), null));
        Assert.Null(WorkspaceOperations.Problem(config, On("dev-host-02"), null));
        Assert.Null(WorkspaceOperations.Problem(config, On("dev-host-01"), Develop));
    }

    [Fact]
    public void An_added_workspace_is_named_after_its_folder_and_listed()
    {
        var config = Config();
        var added = WorkspaceOperations.Add(config, On("dev-host-02"));
        Assert.Equal("develop", added.Name);
        Assert.Contains(WorkspaceRows.Build([], config.Workspaces, showAll: true), row => row.Uri == added.Uri);
    }

    [Fact]
    public void A_new_address_is_carried_into_the_activities()
    {
        var config = Config();
        var other = WorkspaceOperations.Add(config, On("dev-host-03")).Uri;
        config.Workspaces.RemoveAt(1);
        config.Activities.Add(new Activity { Name = "one", Workspaces = [new ActivityWorkspace { Uri = Develop }] });
        config.Activities.Add(new Activity { Name = "both", Workspaces = [new ActivityWorkspace { Uri = Develop }, new ActivityWorkspace { Uri = other }] });

        var updated = WorkspaceOperations.Update(config, Develop, On("dev-host-03", "Third"));

        Assert.Equal(("Third", other, "develop*"), (updated.Name, updated.Uri, updated.WindowTitle));
        Assert.Single(config.Workspaces);
        Assert.All(config.Activities, activity => Assert.Equal(other, Assert.Single(activity.Workspaces).Uri));
    }

    [Fact]
    public void Renaming_leaves_the_address_exactly_as_it_was()
    {
        const string Odd = "vscode-remote://ssh-remote+dev-host-01/home/alex/develop";
        var config = new ConfigurationFile();

        // Not preferred yet: editing it makes it so.
        var updated = WorkspaceOperations.Update(config, Odd, new WorkspaceFields("Mine", WorkspaceAddress.Parse(Odd)!, "vpn:contoso-vpn"));

        Assert.Equal(("Mine", Odd, "vpn:contoso-vpn"), (updated.Name, updated.Uri, updated.Network));
        Assert.Same(updated, Assert.Single(config.Workspaces));
    }

    [Theory]
    [InlineData("Third", 1)]
    [InlineData("develop", 1)]
    public void A_renamed_workspace_still_finds_its_window(string name, int expected) =>
        Assert.Equal(expected, VsCodeWindows.MatchAll(["develop [SSH: dev-host-01] - Visual Studio Code", "other"], name, null, Develop).Count);
}
