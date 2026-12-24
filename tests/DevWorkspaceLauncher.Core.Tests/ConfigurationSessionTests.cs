namespace DevWorkspaceLauncher.Tests;

public class ConfigurationSessionTests : IDisposable
{
    private const string App = """{ "Name": "Editor", "Commandline": "x.exe" }""";

    private readonly string _temp = Directory.CreateTempSubdirectory("dwl-session-").FullName;
    private readonly string _path;
    private readonly List<string> _log = [];

    public ConfigurationSessionTests() => _path = Path.Combine(_temp, "devworkspacelauncher.json");

    public void Dispose() => Directory.Delete(_temp, recursive: true);

    private ConfigurationSession Open(string? json)
    {
        if (json is not null)
        {
            File.WriteAllText(_path, json);
        }

        var session = new ConfigurationSession(new ConfigurationLocation(_path, null), Log);
        session.Open();
        return session;
    }

    private void Log(string message)
    {
        lock (_log)
        {
            _log.Add(message);
        }
    }

    private string[] Backups(string suffix) => Directory.GetFiles(_temp, $"*.{suffix}");

    [Fact]
    public void Creates_a_missing_file()
    {
        using var session = Open(null);

        Assert.True(File.Exists(_path));
        Assert.True(session.Save());
    }

    [Fact]
    public void Converts_profiles_and_sessions_once_and_keeps_a_copy()
    {
        const string old = $$"""
            {
              "Actions": [ {{App}} ],
              "Profiles": [ { "Name": "Docking", "Entries": [ { "Name": "Editor", "Kill": true, "Restart": true } ] } ],
              "WorkspaceProfiles": [ { "Name": "Portal", "Workspaces": [ "file:///c%3A/src/portal" ] } ]
            }
            """;
        using (var session = Open(old))
        {
            Assert.Equal(["Docking", "Portal"], session.Config.Activities.Select(activity => activity.Name));
        }

        Assert.Equal(old, File.ReadAllText(Assert.Single(Backups("before-activities"))));
        var saved = AppConfigurationStore.Load(_path).Configuration;
        Assert.Empty(saved.Profiles);
        Assert.Empty(saved.WorkspaceProfiles);
        Assert.Equal(2, saved.Activities.Count);

        using var again = Open(null);
        Assert.Equal(2, again.Config.Activities.Count);
        Assert.Single(Backups("before-activities"));
    }

    [Fact]
    public void Converts_the_original_list_of_apps()
    {
        using var session = Open($"[ {App} ]");

        Assert.Equal("Editor", Assert.Single(session.Config.Applications).Name);
        Assert.Single(Backups("before-actions"));
        Assert.Equal("Editor", Assert.Single(AppConfigurationStore.Load(_path).Configuration.Applications).Name);
    }

    [Fact]
    public async Task Never_saves_over_a_file_that_did_not_load_until_it_is_fixed()
    {
        const string broken = """{ "Actions": [ """;
        using var session = Open(broken);

        Assert.False(session.Save());
        Assert.Equal(broken, File.ReadAllText(_path));

        var changed = NextChange(session);
        File.WriteAllText(_path, $$"""{ "Actions": [ {{App}} ] }""");
        await changed.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Equal("Editor", Assert.Single(session.Config.Applications).Name);
        Assert.True(session.Save());
    }

    [Fact]
    public void Saving_raises_Changed()
    {
        using var session = Open("{}");
        var raised = 0;
        session.Changed += (_, _) => raised++;

        Assert.True(session.Save());

        Assert.Equal(1, raised);
    }

    [Fact]
    public async Task Two_apps_see_each_others_saves_but_not_their_own()
    {
        using var one = Open("{}");
        using var other = Open(null);
        var ownChanges = 0;
        one.Changed += (_, _) => Interlocked.Increment(ref ownChanges);
        var changed = NextChange(other);

        one.Config.Activities.Add(new Activity { Name = "Morning" });
        Assert.True(one.Save());

        await changed.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal("Morning", Assert.Single(other.Config.Activities).Name);
        await Task.Delay(1000);
        Assert.Equal(1, ownChanges);
    }

    [Fact]
    public async Task A_reload_with_profiles_is_converted_too()
    {
        using var session = Open("{}");
        var changed = NextChange(session);

        File.WriteAllText(_path, """{ "Profiles": [ { "Name": "Docking", "Entries": [] } ] }""");

        await changed.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal("Docking", Assert.Single(session.Config.Activities).Name);
        Assert.Empty(AppConfigurationStore.Load(_path).Configuration.Profiles);
    }

    private static Task NextChange(ConfigurationSession session)
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        session.Changed += (_, _) => completion.TrySetResult();
        return completion.Task;
    }
}
