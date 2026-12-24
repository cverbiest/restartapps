using System.Text.Json;
using System.Text.Json.Serialization;

namespace DevWorkspaceLauncher;

/// <summary>How an application is stopped.</summary>
public enum StopMethod
{
    /// <summary>Kill every process whose executable name matches the command line.</summary>
    Process,

    /// <summary>Close the top-level windows matching <see cref="ApplicationAction.WindowAumid"/>.</summary>
    Window,

    /// <summary>Never stop this application.</summary>
    None
}

/// <summary>
/// Reads an enum case-insensitively, so the configuration file can say "window" or "Window", and names
/// the valid values when a value is unknown.
/// </summary>
public abstract class CaseInsensitiveEnumConverter<TEnum>(string propertyName) : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        if (Enum.TryParse<TEnum>(value, ignoreCase: true, out var result))
        {
            return result;
        }

        var names = Enum.GetNames<TEnum>();
        var valid = string.Join(", ", names[..^1]) + " or " + names[^1];
        throw new JsonException($"Unknown {propertyName} '{value}'. Use {valid}.");
    }

    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

public sealed class StopMethodConverter() : CaseInsensitiveEnumConverter<StopMethod>("StopMethod");

/// <summary>A named set of Kill/Restart ticks.</summary>
public sealed class Profile
{
    public required string Name { get; set; }

    /// <summary>Shown on the start page and in the tray menu.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Favorite { get; set; }

    public List<ProfileEntry> Entries { get; set; } = [];
}

public sealed class ProfileEntry
{
    public required string Name { get; set; }
    public bool Kill { get; set; }
    public bool Restart { get; set; }
}

/// <summary>A VS Code workspace or folder kept on the Workspaces tab.</summary>
public sealed class WorkspaceFavorite
{
    /// <summary>Shown in the grid. Seeded from the workspace's own name and editable in the file.</summary>
    public required string Name { get; set; }

    /// <summary>The URI as VS Code stores it, which is what identifies and launches the workspace.</summary>
    public required string Uri { get; set; }

    /// <summary>
    /// Which window belongs to this workspace, with <c>*</c> and <c>?</c> wildcards. Only needed when
    /// the name alone is ambiguous - two workspaces called "develop", say - because closing refuses to
    /// guess between windows. Absent means match on the workspace name.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? WindowTitle { get; set; }

    /// <summary>
    /// The network it needs, by id. Absent means that of its SSH host, if it is on one; see
    /// <see cref="NetworkRequirements"/>.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Network { get; set; }
}

/// <summary>A named set of workspaces to open together. Opening only: profiles never close a window.</summary>
public sealed class WorkspaceProfile
{
    public required string Name { get; set; }

    /// <summary>Shown on the start page and in the tray menu.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool Favorite { get; set; }


    /// <summary>The URIs to open, in the order they are opened.</summary>
    public List<string> Workspaces { get; set; } = [];
}

public sealed class ConfigurationFile
{
    /// <summary>
    /// Applications and built-in actions. Every built-in action is in this list once loaded, but only
    /// the pinned ones and those used by an activity are written to the file; see <see cref="BuiltInActions"/>.
    /// </summary>
    public List<ActionConfiguration> Actions { get; set; } = [];

    /// <summary>The applications among <see cref="Actions"/>.</summary>
    [JsonIgnore]
    public IEnumerable<ApplicationAction> Applications => Actions.OfType<ApplicationAction>();

    /// <summary>The applications as files before actions had them; <see cref="ActionMigration"/> moves them into <see cref="Actions"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<ApplicationAction>? Apps { get; set; }

    /// <summary>App profiles of older files; <see cref="ActivityMigration"/> turns them into activities.</summary>
    public List<Profile> Profiles { get; set; } = [];

    /// <summary>The preferred VS Code workspaces, in the order they are shown.</summary>
    public List<WorkspaceFavorite> Workspaces { get; set; } = [];

    /// <summary>
    /// Workspace sessions of older files: named sets of workspaces to open together.
    /// <see cref="ActivityMigration"/> turns them into activities.
    /// </summary>
    public List<WorkspaceProfile> WorkspaceProfiles { get; set; } = [];

    /// <summary>One-click buttons that start and stop a set of linked apps and workspaces.</summary>
    public List<Activity> Activities { get; set; } = [];

    /// <summary>Saved RDP connections, in the order they are shown.</summary>
    public List<RdpSession> RdpSessions { get; set; } = [];

    /// <summary>
    /// The launcher's settings for SSH hosts (pins), by alias. The hosts themselves are in
    /// <c>~/.ssh/config</c>; see <see cref="SshConfigStore"/>.
    /// </summary>
    public List<SshHostSettings> SshHosts { get; set; } = [];

    /// <summary>Display names and hidden flags for network interfaces on the start page, by adapter id.</summary>
    public List<NetworkInterfaceSettings> NetworkInterfaces { get; set; } = [];

    /// <summary>The terminal SSH hosts open in. Absent means WezTerm when it is installed, else Windows Terminal.</summary>
    [JsonConverter(typeof(SshClientConverter))]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SshClient? SshClient { get; set; }

    /// <summary>
    /// Window size presets for RDP sessions. One named like a built-in preset replaces it; see
    /// <see cref="RdpPresets"/>.
    /// </summary>
    public List<RdpSizePreset> RdpSizes { get; set; } = [];

    /// <summary>
    /// The thumbprint of a code-signing certificate in the user's certificate store. When set, every
    /// generated <c>.rdp</c> file is signed with it, so mstsc skips its "Unknown remote connection"
    /// warning - provided Windows trusts the certificate and the trusted .rdp publishers policy lists it.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? RdpSigningCertificate { get; set; }

    /// <summary>The SSH host last used to tunnel an RDP session; the next "Connect through SSH tunnel" offers it first.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LastSshTunnelHost { get; set; }

    /// <summary>
    /// False turns the SSH tunnel feature off: its commands and fields are hidden and sessions connect
    /// directly, keeping their <see cref="RdpSession.SshTunnel"/> for when it is turned on again.
    /// Absent means on.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? SshTunnels { get; set; }

    [JsonIgnore]
    public bool SshTunnelsEnabled => SshTunnels != false;

    /// <summary>
    /// The SSH host <paramref name="session"/> connects through: <paramref name="chosen"/> for this
    /// connection, else its own setting, else that of the network it needs when that is in SSH tunnel
    /// mode; null when tunnels are off or none applies.
    /// </summary>
    public string? SshTunnelFor(RdpSession session, string? chosen = null) =>
        SshTunnelsEnabled ? chosen ?? session.SshTunnel ?? NetworkTunnel(session.Network) : null;

    /// <summary>The SSH host the network <paramref name="networkId"/> is reached through, when it is in SSH tunnel mode and tunnels are on.</summary>
    public string? NetworkTunnel(string? networkId) =>
        SshTunnelsEnabled && networkId is not null ? NetworkInterfaceSettings.Find(this, networkId)?.ActiveSshTunnel : null;

    /// <summary>The main window's tabs in the user's order, by page id; see <see cref="NavigationLayout"/>. Absent means the default order.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? NavigationOrder { get; set; }

    /// <summary>The tabs the user hid, by page id; they stay reachable through Settings.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<string>? HiddenPages { get; set; }

    /// <summary>Overrides where VS Code is looked for. Absent means the usual install locations.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? VsCodeExecutable { get; set; }
}

public sealed record ConfigurationSnapshot(ConfigurationFile Configuration, string Json);

public static class AppConfigurationStore
{
    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    internal static readonly ConfigurationLocation Location = ConfigurationLocator.ResolveForCurrentProcess();

    public static string FilePath => Location.Path;

    /// <summary>
    /// Makes sure <see cref="FilePath"/> exists, migrating the pre-rename file or starting an empty one.
    /// Returns a line for the log when it did either, null when the file was already there.
    /// </summary>
    public static string? EnsureExists() => EnsureExists(Location);

    internal static string? EnsureExists(ConfigurationLocation location)
    {
        if (File.Exists(location.Path))
        {
            return null;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(location.Path)!);

        if (location.MigrateFrom is not null)
        {
            File.Copy(location.MigrateFrom, location.Path, overwrite: false);
            return $"Migrated configuration from {location.MigrateFrom} to {location.Path}.";
        }

        File.WriteAllText(location.Path, ToJson(new ConfigurationFile()));
        return $"Created a new configuration at {location.Path}.";
    }

    public static ConfigurationSnapshot Load() => Load(FilePath);

    public static ConfigurationSnapshot Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Configuration file not found: {path}", path);
        }

        var json = File.ReadAllText(path);
        var configuration = Parse(json);

        foreach (var app in configuration.Applications.Concat(configuration.Apps ?? []))
        {
            // An app that can never be stopped must not show a ticked Kill box.
            if (!app.CanStop)
            {
                app.Kill = false;
            }
        }

        return new ConfigurationSnapshot(configuration, json);
    }

    public static ConfigurationFile Parse(string json)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        });

        // The original format was a bare array of applications; keep reading it.
        var configuration = document.RootElement.ValueKind == JsonValueKind.Array
            ? new ConfigurationFile { Apps = JsonSerializer.Deserialize<List<ApplicationAction>>(json, ReadOptions) ?? [] }
            : JsonSerializer.Deserialize<ConfigurationFile>(json, ReadOptions)
                ?? throw new InvalidOperationException($"Configuration file is empty: {FilePath}");
        BuiltInActions.AddMissing(configuration);
        return configuration;
    }

    /// <summary>Writes the configuration back to disk and returns the JSON that was written.</summary>
    internal static string Save(ConfigurationFile configuration, string path)
    {
        var json = ToJson(configuration);
        File.WriteAllText(path, json);
        return json;
    }

    /// <summary>The file's text: everything but the built-in actions nothing uses.</summary>
    public static string ToJson(ConfigurationFile configuration)
    {
        var actions = configuration.Actions;
        configuration.Actions = actions.Where(action => BuiltInActions.IsKept(action, configuration)).ToList();
        try
        {
            return JsonSerializer.Serialize(configuration, WriteOptions);
        }
        finally
        {
            configuration.Actions = actions;
        }
    }
}
