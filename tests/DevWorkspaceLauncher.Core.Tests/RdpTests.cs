namespace DevWorkspaceLauncher.Tests;

public class RdpCommandLineTests
{
    [Fact]
    public void Parses_target_credential_display_and_flags()
    {
        var parsed = RdpCommandLine.Parse(["/v:srv01:3390", "/cred:DWL:admin", "/fit:68%", "/mon:2", "/zoom:150", "/admin", "/wait"]);

        Assert.Equal("srv01:3390", parsed.Settings.Host);
        Assert.Equal("DWL:admin", parsed.Settings.Credential);
        Assert.Equal(RdpDisplayMode.Fit, parsed.Settings.Mode);
        Assert.Equal(68, parsed.Settings.Fit);
        Assert.Equal(2, parsed.Settings.Monitor);
        Assert.Equal(150, parsed.Settings.Zoom);
        Assert.True(parsed.Settings.Admin);
        Assert.True(parsed.Wait);
    }

    [Fact]
    public void Fit_without_a_number_uses_the_default()
    {
        Assert.Equal(RdpCommandLine.DefaultFit, RdpCommandLine.Parse(["/fit"]).Settings.Fit);
    }

    [Fact]
    public void First_rdp_argument_is_the_base_file()
    {
        Assert.Equal(@"c:\x\base.rdp", RdpCommandLine.Parse([@"c:\x\base.rdp", "/f"]).Settings.RdpFile);
    }

    [Theory]
    [InlineData("/nonsense")]
    [InlineData("/v")]
    [InlineData("/w:wide")]
    [InlineData("loose")]
    public void Bad_arguments_are_invalid_parameters(string arg)
    {
        var error = Assert.Throws<RdpLaunchException>(() => RdpCommandLine.Parse([arg]));
        Assert.Equal(RdpExitCode.InvalidParameters, error.ExitCode);
    }

    [Fact]
    public void Raw_options_split_on_commas_with_escapes()
    {
        Assert.Equal(
            ["audiomode:i:2", "alternate shell:s:a,b"],
            RdpCommandLine.SplitOptions(@"audiomode:i:2, alternate shell:s:a\,b"));
    }
}

public class RdpResolverTests
{
    private static ConfigurationFile Config() => new()
    {
        RdpSessions =
        [
            new RdpSession { Name = "Build server", Host = "build01", Credential = "DWL:build", Size = "fit68", Monitor = 2 }
        ]
    };

    // A laptop screen as the primary monitor, a 4K one as the second.
    private static readonly MonitorInfo Laptop = new(
        new PixelRect(0, 0, 1920, 1200), new PixelRect(0, 0, 1920, 1152), Primary: true, Dpi: 120);

    private static readonly MonitorInfo FourK = new(
        new PixelRect(1920, 0, 5760, 2160), new PixelRect(1920, 0, 5760, 2112), Primary: false, Dpi: 144);

    private static IReadOnlyList<MonitorInfo> Monitors() => [Laptop, FourK];

    [Fact]
    public void Session_sits_on_its_preset_and_the_command_line_on_the_session()
    {
        var parsed = RdpCommandLine.Parse(["/session:build SERVER", "/mon:1"]);

        var resolved = RdpResolver.Resolve(Config(), parsed, Monitors);

        Assert.Equal("build01", resolved.Host);
        Assert.Equal(RdpDisplayMode.Fit, resolved.Mode);
        Assert.Equal(68, resolved.Fit);
        Assert.Equal(1, resolved.Monitor);
    }

    [Theory]
    [InlineData(null, 150)] // the session's own monitor 2, the 4K one
    [InlineData("/mon:2", 150)]
    [InlineData("/mon:1", 100)]
    public void Fit68_zooms_to_150_only_on_a_high_resolution_monitor(string? monitorSwitch, int zoom)
    {
        string[] args = monitorSwitch is null ? ["/session:Build server"] : ["/session:Build server", monitorSwitch];

        var resolved = RdpResolver.Resolve(Config(), RdpCommandLine.Parse(args), Monitors);

        Assert.Equal(68, resolved.Fit);
        Assert.Equal(zoom, resolved.Zoom);
    }

    [Fact]
    public void A_zoom_on_the_session_wins_over_the_presets_variant()
    {
        var config = Config();
        config.RdpSessions[0].Zoom = 125;

        Assert.Equal(125, RdpResolver.Resolve(config, RdpCommandLine.Parse(["/session:Build server"]), Monitors).Zoom);
    }

    [Fact]
    public void Variants_of_a_preset_in_the_file_are_configurable()
    {
        var config = Config();
        config.RdpSizes.Add(new RdpSizePreset
        {
            Name = "fit68",
            Mode = RdpDisplayMode.Fit,
            Fit = 80,
            Variants =
            [
                new RdpSizeVariant { MinWidth = 3840, Fit = 68, Zoom = 175 },
                new RdpSizeVariant { MinWidth = 1920, Zoom = 125 }
            ]
        });

        var onFourK = RdpResolver.Resolve(config, RdpCommandLine.Parse(["/session:Build server"]), Monitors);
        var onLaptop = RdpResolver.Resolve(config, RdpCommandLine.Parse(["/session:Build server", "/mon:1"]), Monitors);

        Assert.Equal((68, 175), (onFourK.Fit, onFourK.Zoom));
        Assert.Equal((80, 125), (onLaptop.Fit, onLaptop.Zoom));
    }

    [Fact]
    public void Variants_survive_a_round_trip_through_the_file()
    {
        var json = System.Text.Json.JsonSerializer.Serialize(RdpPresets.Fit68);
        var preset = System.Text.Json.JsonSerializer.Deserialize<RdpSizePreset>(json)!;

        Assert.Equal(150, preset.For(FourK).Zoom);
        Assert.Equal(100, preset.For(Laptop).Zoom);
    }

    [Fact]
    public void A_size_on_the_command_line_replaces_the_sessions_display()
    {
        var resolved = RdpResolver.Resolve(Config(), RdpCommandLine.Parse(["/session:Build server", "/size:full"]), Monitors);

        Assert.Equal(RdpDisplayMode.FullScreen, resolved.Mode);
        Assert.Null(resolved.Zoom);
        Assert.Null(resolved.Monitor);
    }

    [Fact]
    public void A_preset_in_the_file_replaces_the_built_in_one()
    {
        var config = Config();
        config.RdpSizes.Add(new RdpSizePreset { Name = "FIT68", Mode = RdpDisplayMode.Max });

        var resolved = RdpResolver.Resolve(config, RdpCommandLine.Parse(["/session:Build server"]), Monitors);

        Assert.Equal(RdpDisplayMode.Max, resolved.Mode);
        Assert.Equal(["FIT68", "full"], RdpPresets.All(config).Select(preset => preset.Name));
    }

    [Fact]
    public void The_signing_certificate_comes_from_the_configuration()
    {
        var config = Config();
        config.RdpSigningCertificate = "C890FB18";

        var resolved = RdpResolver.Resolve(config, RdpCommandLine.Parse(["/session:Build server"]), Monitors);

        Assert.Equal("C890FB18", resolved.SigningCertificate);
    }

    [Fact]
    public void Unknown_session_is_profile_not_found()
    {
        var error = Assert.Throws<RdpLaunchException>(() => RdpResolver.Resolve(Config(), RdpCommandLine.Parse(["/session:nope"])));
        Assert.Equal(RdpExitCode.ProfileNotFound, error.ExitCode);
    }

    [Fact]
    public void No_host_is_invalid_parameters()
    {
        var error = Assert.Throws<RdpLaunchException>(() => RdpResolver.Resolve(Config(), RdpCommandLine.Parse(["/f"])));
        Assert.Equal(RdpExitCode.InvalidParameters, error.ExitCode);
    }

    [Theory]
    [InlineData("srv", "srv", 3389)]
    [InlineData("srv:3390", "srv", 3390)]
    [InlineData("10.0.0.5:4000", "10.0.0.5", 4000)]
    [InlineData("fe80::1", "fe80::1", 3389)]
    public void SplitHost(string input, string host, int port)
    {
        Assert.Equal((host, port), RdpResolver.SplitHost(input));
    }
}

public class RdpLayoutTests
{
    // A 1920x1080 monitor to the right of the primary one, with a 40 px taskbar at the bottom.
    private static readonly MonitorInfo Second = new(
        new PixelRect(1920, 0, 3840, 1080), new PixelRect(1920, 0, 3840, 1040), Primary: false, Dpi: 96);

    private static readonly MonitorInfo Primary = new(
        new PixelRect(0, 0, 1920, 1080), new PixelRect(0, 0, 1920, 1040), Primary: true, Dpi: 96);

    private static readonly WindowChrome Chrome = new(Horizontal: 8, Caption: 31, Bottom: 8);

    [Fact]
    public void Full_screen_covers_the_whole_monitor()
    {
        var geometry = RdpLayout.Compute(new RdpDisplay { Mode = RdpDisplayMode.FullScreen }, Second, Chrome);

        Assert.Equal(new RdpGeometry(2, 1920, 1080, Second.Bounds), geometry);
    }

    [Fact]
    public void Max_fills_the_working_area_less_the_frame()
    {
        var geometry = RdpLayout.Compute(new RdpDisplay { Mode = RdpDisplayMode.Max }, Second, Chrome);

        Assert.Equal(new RdpGeometry(1, 1904, 1001, Second.WorkingArea), geometry);
    }

    [Fact]
    public void Fit_percentage_is_centred_in_the_working_area()
    {
        var geometry = RdpLayout.Compute(new RdpDisplay { Mode = RdpDisplayMode.Fit, Fit = 50 }, Second, Chrome);

        Assert.Equal(new PixelRect(2400, 260, 3360, 780), geometry.Window);
        Assert.Equal((944, 481), (geometry.DesktopWidth, geometry.DesktopHeight));
    }

    [Fact]
    public void A_zoom_in_a_window_keeps_the_window_size_with_a_smaller_desktop()
    {
        var plain = RdpLayout.Compute(new RdpDisplay { Mode = RdpDisplayMode.Fit, Fit = 50 }, Second, Chrome);
        var zoomed = RdpLayout.Compute(new RdpDisplay { Mode = RdpDisplayMode.Fit, Fit = 50, Zoom = 150 }, Second, Chrome);

        Assert.Equal(plain.Window, zoomed.Window);
        Assert.Equal((944 * 100 / 150, 481 * 100 / 150), (zoomed.DesktopWidth, zoomed.DesktopHeight));
        Assert.Equal(150, zoomed.WindowZoom);
        Assert.Null(plain.WindowZoom);
    }

    [Theory]
    [InlineData(RdpDisplayMode.FullScreen, 150)]
    [InlineData(RdpDisplayMode.Max, 100)]
    public void Full_screen_or_zoom_100_needs_no_window_zoom(RdpDisplayMode mode, int zoom)
    {
        Assert.Null(RdpLayout.Compute(new RdpDisplay { Mode = mode, Zoom = zoom }, Second, Chrome).WindowZoom);
    }

    [Fact]
    public void A_window_zoom_writes_no_remote_scale_factor()
    {
        var settings = new RdpSettings { Host = "rds01", Zoom = 150 };
        var lines = RdpFileWriter.Build(settings, new RdpGeometry(1, 800, 600, new PixelRect(0, 0, 1216, 939), WindowZoom: 150))
            .Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Contains("smart sizing:i:0", lines);
        Assert.DoesNotContain(lines, line => line.StartsWith("desktopscalefactor", StringComparison.Ordinal));
    }

    [Fact]
    public void Fit_above_100_is_a_pixel_margin()
    {
        var geometry = RdpLayout.Compute(new RdpDisplay { Mode = RdpDisplayMode.Fit, Fit = 120 }, Primary, Chrome);

        Assert.Equal(new PixelRect(120, 120, 1800, 920), geometry.Window);
    }

    [Fact]
    public void Fixed_size_is_the_client_area()
    {
        var geometry = RdpLayout.Compute(new RdpDisplay { Mode = RdpDisplayMode.Size, Width = 1280, Height = 720 }, Primary, Chrome);

        Assert.Equal((1280, 720), (geometry.DesktopWidth, geometry.DesktopHeight));
        Assert.Equal(1280 + 16, geometry.Window.Width);
        Assert.Equal(720 + 39, geometry.Window.Height);
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(3, true)]
    [InlineData(null, true)]
    public void Monitor_past_the_last_falls_back_to_the_primary(int? number, bool primary)
    {
        Assert.Equal(primary, RdpLayout.PickMonitor([Primary, Second], number).Primary);
    }
}

public class RdpFileWriterTests
{
    private static readonly RdpGeometry Geometry = new(1, 1280, 720, new PixelRect(10, 20, 1306, 779));

    [Fact]
    public void Writes_the_explicit_settings_and_never_a_password()
    {
        var settings = new RdpSettings { Host = "srv:3390", Username = "alex", Domain = "CONTOSO", Zoom = 150 };

        var lines = RdpFileWriter.Build(settings, Geometry).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Contains("full address:s:srv:3390", lines);
        Assert.Contains("username:s:CONTOSO\\alex", lines);
        Assert.Contains("winposstr:s:0,1,10,20,1306,779", lines);
        Assert.Contains("desktopscalefactor:i:150", lines);
        Assert.Contains("smart sizing:i:0", lines);
        Assert.DoesNotContain(lines, line => line.StartsWith("password", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Base_file_then_raw_options_then_own_settings_win()
    {
        var settings = new RdpSettings { Host = "srv", Options = ["audiomode:i:2", "desktopwidth:i:99"] };
        const string baseFile = "audiomode:i:0\r\nredirectprinters:i:1\r\nnot a setting\r\n";

        var lines = RdpFileWriter.Build(settings, Geometry, baseFile).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Contains("redirectprinters:i:1", lines);
        Assert.Contains("audiomode:i:2", lines);
        Assert.DoesNotContain("audiomode:i:0", lines);
        Assert.Contains("desktopwidth:i:1280", lines);
        Assert.DoesNotContain("desktopwidth:i:99", lines);
        Assert.DoesNotContain("not a setting", lines);
    }

    [Theory]
    [InlineData(null, null, "redirectclipboard:i:1")]
    [InlineData("redirectclipboard:i:0\r\n", null, "redirectclipboard:i:0")]
    [InlineData(null, "redirectclipboard:i:0", "redirectclipboard:i:0")]
    public void Clipboard_is_shared_unless_the_base_file_or_an_option_says_otherwise(string? baseFile, string? option, string expected)
    {
        var settings = new RdpSettings { Host = "srv", Options = option is null ? null : [option] };

        var lines = RdpFileWriter.Build(settings, Geometry, baseFile).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Single(lines, line => line.StartsWith("redirectclipboard:", StringComparison.Ordinal));
        Assert.Contains(expected, lines);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("keyboardhook:i:2\r\n", null)]
    [InlineData(null, "keyboardhook:i:0")]
    public void Windows_key_combinations_always_go_to_the_session(string? baseFile, string? option)
    {
        var settings = new RdpSettings { Host = "srv", Options = option is null ? null : [option] };

        var lines = RdpFileWriter.Build(settings, Geometry, baseFile).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

        Assert.Single(lines, line => line.StartsWith("keyboardhook:", StringComparison.Ordinal));
        Assert.Contains("keyboardhook:i:1", lines);
    }

    [Fact]
    public void Configuration_round_trips_sessions_without_nulls()
    {
        var config = new ConfigurationFile
        {
            RdpSessions = [new RdpSession { Name = "S", Host = "h", Size = "fit68" }]
        };

        var json = AppConfigurationStore.ToJson(config);
        var session = Assert.Single(AppConfigurationStore.Parse(json).RdpSessions);

        Assert.DoesNotContain("\"Credential\"", json);
        Assert.Equal(("S", "h", "fit68"), (session.Name, session.Host, session.Size));
    }
}

public class RdpPlusImportTests
{
    private const string Listing = """
        init failed: Parameter count mismatch.
        rds01_alex | secure=False | /v:rds01.contoso.local /i:contoso_alex /title:"%s (%u) – RDP"  /fit:65%
        demo01 customers_alex | secure=False | /v:demo01.contoso.local /i:customers_alex /title:"%s (%u) " /drives /w:1865 /h:1050
        web | secure=False | /v:web01 /fit:90%  /i:customers_admin /o:"gatewayhostname:s:remote.example,gatewayusagemethod:i:1" /sound
        f  rds-dev01_alex | secure=False | /v:rds-dev01 /admin
        """;

    [Fact]
    public void Listing_becomes_sessions_with_options_and_credential_references()
    {
        var entries = RdpPlusImport.ParseListing(Listing);

        Assert.Equal(["rds01_alex", "demo01 customers_alex", "web", "f rds-dev01_alex"], entries.Select(entry => entry.Name));

        var first = entries[0].Settings;
        Assert.Equal(("rds01.contoso.local", "contoso_alex", "%s (%u) – RDP"), (first.Host, first.Credential, first.Title));
        Assert.Equal((RdpDisplayMode.Fit, 65), (first.Mode, first.Fit));

        var second = entries[1].Settings;
        Assert.Equal((RdpDisplayMode.Size, 1865, 1050, "*"), (second.Mode, second.Width, second.Height, second.Drives));

        Assert.Equal(["gatewayhostname:s:remote.example", "gatewayusagemethod:i:1"], entries[2].Settings.Options);
        Assert.Equal(["/sound"], entries[2].Unsupported);
        Assert.True(entries[3].Settings.Admin);
    }

    [Fact]
    public void Existing_names_are_skipped_not_overwritten()
    {
        var config = new ConfigurationFile { RdpSessions = [new RdpSession { Name = "WEB", Host = "keep" }] };

        var result = RdpPlusImport.AddTo(config, RdpPlusImport.ParseListing(Listing));

        Assert.Equal(["web"], result.Skipped);
        Assert.Equal(3, result.Added.Count);
        Assert.Equal("keep", config.RdpSessions[0].Host);
    }

    [Theory]
    [InlineData("rds01", "TERMSRV/rds01")]
    [InlineData("rds01:3390", "TERMSRV/rds01")]
    [InlineData("rds01.localhost:50123", "TERMSRV/rds01.localhost")]
    public void The_credential_is_saved_under_the_computer_without_the_port(string address, string expected)
    {
        Assert.Equal(expected, RdpLauncher.CredentialTarget(address));
    }

    [Theory]
    [InlineData(null, "rds01:3389", null, null)]
    [InlineData(null, "127.0.0.1:50123", "SSH tunnel via jump01", "rds01 - rds01:3389 (SSH tunnel via jump01) - Remote Desktop Connection")]
    [InlineData(null, "rds01:3389", "via contoso-vpn", "rds01 - rds01:3389 (via contoso-vpn) - Remote Desktop Connection")]
    [InlineData("%s as %u", "127.0.0.1:50123", "SSH tunnel via jump01", @"rds01:3389 as CONTOSO\alex (SSH tunnel via jump01)")]
    public void Window_title_shows_the_computer_and_how_it_is_reached(string? template, string connectedHost, string? via, string? expected)
    {
        Assert.Equal(expected, RdpLauncher.WindowTitle(template, "rds01", "rds01:3389", @"CONTOSO\alex", via, connectedHost));
    }

    [Theory]
    [InlineData("%s (%u) – RDP", @"srv (CONTOSO\alex) – RDP")]
    [InlineData("Michielssen %s", "Michielssen srv")]
    [InlineData("%systemroot%", @"C:\WINDOWS")]
    public void Title_expands_host_user_and_variables(string template, string expected)
    {
        Assert.Equal(expected, RdpLauncher.ExpandTitle(template, "srv", @"CONTOSO\alex"), ignoreCase: true);
    }

    [Theory]
    [InlineData("*", "*")]
    [InlineData("fixed,-c:", @"D:\")]
    [InlineData("c,dynamic", @"C:\;DynamicDrives")]
    public void Drive_specs_become_drivestoredirect(string spec, string expected)
    {
        (string, DriveType)[] drives = [("C:", DriveType.Fixed), ("D:", DriveType.Fixed), ("E:", DriveType.CDRom)];
        Assert.Equal(expected, RdpFileWriter.DriveList(spec, drives));
    }
}

public class RdpSessionDuplicateTests
{
    [Fact]
    public void Duplicate_copies_every_setting_but_the_name_and_the_pin()
    {
        var original = new RdpSession
        {
            Name = "rds01", Host = "rds01.contoso.local:3390", Credential = "DevLauncher_alex", Username = @"CONTOSO\alex",
            Size = "half", Monitor = 2, Admin = true, Options = ["audiomode:i:2"], Network = "contoso-vpn",
            SshTunnel = "dev-host-01", Favorite = true, FavoriteOrder = 3
        };

        var copy = original.Duplicate("rds01 (copy)");

        Assert.Equal("rds01 (copy)", copy.Name);
        Assert.False(copy.Favorite);
        Assert.Equal(0, copy.FavoriteOrder);
        Assert.Equal(original.Host, copy.Host);
        Assert.Equal(original.Credential, copy.Credential);
        Assert.Equal(original.Username, copy.Username);
        Assert.Equal(original.Size, copy.Size);
        Assert.Equal(original.Monitor, copy.Monitor);
        Assert.Equal(original.Admin, copy.Admin);
        Assert.Equal(original.Network, copy.Network);
        Assert.Equal(original.SshTunnel, copy.SshTunnel);
        Assert.Equal(["audiomode:i:2"], copy.Options);
        Assert.NotSame(original.Options, copy.Options);
        Assert.Equal("rds01", original.Name);
    }
}
