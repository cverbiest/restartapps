namespace DevWorkspaceLauncher.Tests;

public class SshConfigTests
{
    private const string Sample =
        "# my hosts\n" +
        "Include extra.conf\n" +
        "\n" +
        "Host dev03 dev03.contoso.local\n" +
        "  HostName dev-host-01\n" +
        "  user alex\n" +
        "  IdentityFile ~/.ssh/id_dev\n" +
        "  IdentityFile ~/.ssh/id_old\n" +
        "  ForwardAgent yes\n" +
        "\n" +
        "# the build box\n" +
        "Host=build\n" +
        "    HostName=\"build.example.com\"\n" +
        "\n" +
        "Host *\n" +
        "  ServerAliveInterval 30\n";

    private static SshHostFields Fields(SshHostEntry entry) => new(entry.Alias, entry.HostName, entry.User, entry.IdentityFile, entry.ProxyJump);

    [Fact]
    public void Reads_the_hosts_but_not_wildcard_entries()
    {
        var hosts = SshConfigDocument.Parse(Sample).Hosts;

        Assert.Equal(["dev03", "build"], hosts.Select(host => host.Alias));
        Assert.Equal(["dev03.contoso.local"], hosts[0].OtherPatterns);
        Assert.Equal("dev-host-01", hosts[0].HostName);
        Assert.Equal("alex", hosts[0].User);
        Assert.Equal("~/.ssh/id_dev", hosts[0].IdentityFile);
        Assert.Equal(["~/.ssh/id_old"], hosts[0].MoreIdentityFiles);
        Assert.Equal("build.example.com", hosts[1].HostName);
        Assert.Null(hosts[1].User);
    }

    [Theory]
    [InlineData(Sample)]
    [InlineData("Host a\r\n  HostName x\r\n# no newline at the end")]
    [InlineData("")]
    public void Writes_back_an_unchanged_file_exactly(string text)
    {
        Assert.Equal(text, SshConfigDocument.Parse(text).ToText());
    }

    [Fact]
    public void Edit_changes_only_the_value_and_keeps_the_rest_of_the_line()
    {
        var document = SshConfigDocument.Parse(Sample);

        document.Update("dev03", Fields(document.Hosts[0]) with { User = "root" });

        Assert.Equal(Sample.Replace("  user alex\n", "  user root\n"), document.ToText());
    }

    [Fact]
    public void Edit_keeps_the_equals_form_and_the_quotes()
    {
        var document = SshConfigDocument.Parse(Sample);

        document.Update("build", Fields(document.Hosts[1]) with { HostName = "other.example.com" });

        Assert.Contains("\nHost=build\n    HostName=\"other.example.com\"\n\n", document.ToText());
    }

    [Fact]
    public void A_value_with_spaces_is_quoted()
    {
        var document = SshConfigDocument.Parse(Sample);

        document.Update("build", Fields(document.Hosts[1]) with { IdentityFile = @"C:\Users\j doe\.ssh\id" });

        Assert.Contains("    HostName=\"build.example.com\"\n    IdentityFile \"C:\\Users\\j doe\\.ssh\\id\"\n\nHost *", document.ToText());
    }

    [Fact]
    public void A_missing_keyword_goes_after_the_last_setting_with_the_entry_indentation()
    {
        var document = SshConfigDocument.Parse(Sample);

        document.Update("build", Fields(document.Hosts[1]) with { User = "jenkins" });

        Assert.Contains("    HostName=\"build.example.com\"\n    User jenkins\n\nHost *", document.ToText());
    }

    [Fact]
    public void Clearing_a_field_removes_its_first_line_only()
    {
        var document = SshConfigDocument.Parse(Sample);

        document.Update("dev03", Fields(document.Hosts[0]) with { IdentityFile = null });

        var text = document.ToText();
        Assert.DoesNotContain("id_dev", text);
        Assert.Contains("  IdentityFile ~/.ssh/id_old\n", text);
    }

    [Fact]
    public void Renaming_keeps_the_other_patterns()
    {
        var document = SshConfigDocument.Parse(Sample);

        document.Update("dev03", Fields(document.Hosts[0]) with { Alias = "dev3" });

        Assert.Contains("\nHost dev3 dev03.contoso.local\n", document.ToText());
    }

    [Fact]
    public void Duplicate_copies_the_whole_entry_below_it_with_the_new_alias_and_fields()
    {
        var document = SshConfigDocument.Parse(Sample);

        Assert.True(document.Duplicate("dev03", Fields(document.Hosts[0]) with { Alias = "dev03-root", User = "root" }));

        Assert.Equal(Sample.Replace(
            "  ForwardAgent yes\n\n",
            "  ForwardAgent yes\n\nHost dev03-root\n  HostName dev-host-01\n  user root\n  IdentityFile ~/.ssh/id_dev\n  IdentityFile ~/.ssh/id_old\n  ForwardAgent yes\n\n"),
            document.ToText());
    }

    [Fact]
    public void Duplicate_the_last_entry_keeps_the_original_comment_and_form()
    {
        var document = SshConfigDocument.Parse("# the build box\nHost=build\n    HostName=\"build.example.com\"");

        document.Duplicate("build", new SshHostFields("build2", "build2.example.com", null, null));

        Assert.Equal("# the build box\nHost=build\n    HostName=\"build.example.com\"\n\nHost=build2\n    HostName=\"build2.example.com\"", document.ToText());
        Assert.False(document.Duplicate("missing", new SshHostFields("x", null, null, null)));
    }

    [Fact]
    public void Duplicate_names_are_marked_as_a_copy_and_not_taken()
    {
        Assert.Equal("dev03-copy", DuplicateNames.ForAlias("dev03", ["dev03"]));
        Assert.Equal("dev03-copy3", DuplicateNames.ForAlias("dev03", ["dev03", "DEV03-copy", "dev03-copy2"]));
        Assert.Equal("rds01 (copy)", DuplicateNames.ForName("rds01", ["rds01"]));
        Assert.Equal("rds01 (copy 2)", DuplicateNames.ForName("rds01", ["rds01", "rds01 (copy)"]));
    }

    [Fact]
    public void Add_goes_before_the_trailing_defaults_indented_like_the_file()
    {
        var document = SshConfigDocument.Parse(Sample);

        document.Add(new SshHostFields("new", "new.example.com", "alex", null));

        Assert.EndsWith(
            "    HostName=\"build.example.com\"\n\nHost new\n  HostName new.example.com\n  User alex\n\nHost *\n  ServerAliveInterval 30\n",
            document.ToText());
    }

    [Fact]
    public void Remove_the_last_entry_leaves_no_blank_line_behind()
    {
        var document = SshConfigDocument.Parse("Host a\n  HostName x\n\nHost b\n  HostName y\n");

        document.Remove("b");

        Assert.Equal("Host a\n  HostName x\n", document.ToText());
    }

    [Fact]
    public void Ssh_tunnel_is_read_set_and_removed_as_ProxyJump()
    {
        var document = SshConfigDocument.Parse("Host a\n  HostName x\n  proxyjump jump01\n\nHost b\n  HostName y\n");
        Assert.Equal("jump01", document.Hosts[0].ProxyJump);
        Assert.Null(document.Hosts[1].ProxyJump);

        document.Update("b", Fields(document.Hosts[1]) with { ProxyJump = "a" });
        document.Update("a", Fields(document.Hosts[0]) with { ProxyJump = null });

        Assert.Equal("Host a\n  HostName x\n\nHost b\n  HostName y\n  ProxyJump a\n", document.ToText());
    }

    [Fact]
    public void Add_to_an_empty_file()
    {
        var document = SshConfigDocument.Parse(string.Empty);

        document.Add(new SshHostFields("a", "a.example", null, null));

        Assert.Equal("Host a\n    HostName a.example\n", document.ToText());
    }

    [Fact]
    public void Add_keeps_the_line_endings()
    {
        var document = SshConfigDocument.Parse("Host a\r\n  HostName x\r\n");

        document.Add(new SshHostFields("b", "y", null, null));

        Assert.Equal("Host a\r\n  HostName x\r\n\r\nHost b\r\n  HostName y\r\n", document.ToText());
    }

    [Fact]
    public void Remove_takes_the_entry_with_its_comment_and_leaves_the_others()
    {
        var document = SshConfigDocument.Parse(Sample);

        Assert.True(document.Remove("build"));

        Assert.Equal(Sample.Replace("# the build box\nHost=build\n    HostName=\"build.example.com\"\n\n", string.Empty), document.ToText());
    }

    [Fact]
    public void Remove_the_first_entry_keeps_the_header_comment()
    {
        var document = SshConfigDocument.Parse(Sample);

        document.Remove("dev03");

        Assert.StartsWith("# my hosts\nInclude extra.conf\n\n# the build box\nHost=build\n", document.ToText());
    }

    [Fact]
    public void Save_refuses_a_file_changed_since_it_was_read_and_keeps_line_endings()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, ".ssh", "config");
            SshConfigStore.Save(path, string.Empty, "Host a\r\n");
            var snapshot = SshConfigStore.Load(path);
            Assert.Equal("Host a\r\n", snapshot.Text);

            File.WriteAllText(path, "Host b\r\n");
            Assert.Throws<SshConfigChangedException>(() => SshConfigStore.Save(path, snapshot.Text, "Host c\r\n"));
            Assert.Equal("Host b\r\n", File.ReadAllText(path));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void Pinning_a_host_adds_its_settings_and_unpinning_prunes_them()
    {
        var config = new ConfigurationFile();
        var host = new SshHost(SshConfigDocument.Parse(Sample).Hosts[0], config);

        FavoriteOrdering.Toggle(host);
        Assert.Equal("dev03", Assert.Single(config.SshHosts).Alias);
        Assert.True(new SshHost(host.Entry, config).Favorite);

        FavoriteOrdering.Toggle(host);
        SshHost.Prune(config);
        Assert.Empty(config.SshHosts);
    }

    [Fact]
    public void Renaming_follows_in_activities_and_settings()
    {
        var config = new ConfigurationFile
        {
            SshHosts = [new SshHostSettings { Alias = "dev03", Favorite = true }],
            Activities = [new Activity { Name = "X", SshHosts = [new ActivitySshHost { Name = "DEV03" }] }]
        };

        ActivityOperations.RenameSshHost(config, "dev03", "dev3");

        Assert.Equal("dev3", config.SshHosts[0].Alias);
        Assert.Equal("dev3", config.Activities[0].SshHosts[0].Name);

        ActivityOperations.RemoveSshHost(config, "dev3");

        Assert.Empty(config.SshHosts);
        Assert.Empty(config.Activities[0].SshHosts);
    }

    [Fact]
    public void The_client_setting_reads_any_case_and_is_left_out_when_automatic()
    {
        Assert.Equal(SshClient.WindowsTerminal, AppConfigurationStore.Parse("""{ "SshClient": "windowsterminal" }""").SshClient);
        Assert.DoesNotContain("SshClient", AppConfigurationStore.ToJson(new ConfigurationFile()));
        Assert.Contains("\"SshClient\": \"WezTerm\"", AppConfigurationStore.ToJson(new ConfigurationFile { SshClient = SshClient.WezTerm }));
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("a b", false)]
    [InlineData("dev*", false)]
    [InlineData("!dev", false)]
    [InlineData("dev-host-01_alex", true)]
    public void Alias_rules(string alias, bool valid)
    {
        Assert.Equal(valid, SshConfigDocument.IsValidAlias(alias));
    }
}
