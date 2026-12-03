namespace DevWorkspaceLauncher.Tests;

/// <summary>
/// The fictional configuration in docs/user/demo is what every screenshot in the user guide shows. These
/// tests keep it loadable and consistent, so a change to the file format shows up here instead of as a
/// broken screenshot run.
/// </summary>
public class UserGuideSampleTests
{
    private static string DemoFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "DevWorkspaceLauncher.slnx")))
        {
            directory = directory.Parent;
        }

        Assert.NotNull(directory);
        return Path.Combine(directory.FullName, "docs", "user", "demo");
    }

    private static ConfigurationFile LoadSample() =>
        AppConfigurationStore.Parse(File.ReadAllText(Path.Combine(DemoFolder(), "devworkspacelauncher.json")));

    [Fact]
    public void The_sample_configuration_loads()
    {
        var config = LoadSample();

        Assert.NotEmpty(config.Applications);
        Assert.NotEmpty(config.Activities);
        Assert.NotEmpty(config.RdpSessions);
        Assert.NotEmpty(config.NetworkInterfaces);
    }

    [Fact]
    public void Every_activity_in_the_sample_plans_without_notes()
    {
        var config = LoadSample();
        var aliases = SshConfigDocument.Parse(File.ReadAllText(Path.Combine(DemoFolder(), "ssh_config")))
            .Hosts.Select(host => host.Alias).ToList();

        foreach (var activity in config.Activities)
        {
            var plan = ActivityPlanner.Plan(activity, config, _ => false, aliases);

            Assert.True(plan.Notes.Count == 0, $"{activity.Name}: {string.Join(" ", plan.Notes)}");
        }
    }

    [Fact]
    public void Every_network_and_connect_action_in_the_sample_exists()
    {
        var config = LoadSample();
        var networkIds = config.NetworkInterfaces.Select(network => network.Id).ToHashSet();
        var actionNames = config.Actions.Select(action => action.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var needed = config.RdpSessions.Select(session => session.Network)
            .Concat(config.SshHosts.Select(host => host.Network))
            .Concat(config.Workspaces.Select(workspace => workspace.Network))
            .OfType<string>();
        Assert.All(needed, id => Assert.Contains(id, networkIds));

        Assert.All(
            config.NetworkInterfaces.Select(network => network.Connect).OfType<string>(),
            name => Assert.Contains(name, actionNames));
    }
}
