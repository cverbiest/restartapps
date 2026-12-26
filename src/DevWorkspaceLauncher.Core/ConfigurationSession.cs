namespace DevWorkspaceLauncher;

/// <summary>
/// The configuration as a running app holds it: loads the file, converts older layouts (keeping a copy
/// first), saves, and reloads when something else writes it. Every front end uses this, so they all
/// treat the file the same way; an app only shows <see cref="Config"/> and listens to <see cref="Changed"/>.
/// </summary>
public sealed class ConfigurationSession : IDisposable
{
    private readonly ConfigurationLocation _location;
    private readonly Action<string> _log;
    private ConfigurationWatcher? _watcher;
    private string _lastKnownJson = string.Empty;

    /// <summary>Whether <see cref="Config"/> came from the file. Until it has, nothing may be saved.</summary>
    private bool _loaded;

    public ConfigurationSession(Action<string> log)
        : this(AppConfigurationStore.Location, log)
    {
    }

    internal ConfigurationSession(ConfigurationLocation location, Action<string> log)
    {
        _location = location;
        _log = log;
    }

    /// <summary>What the file holds; empty until <see cref="Open"/>, and a new object after each reload.</summary>
    public ConfigurationFile Config { get; private set; } = new();

    public string FilePath => _location.Path;

    /// <summary>Whether <see cref="Config"/> came from the file, rather than being an empty stand-in.</summary>
    public bool IsLoaded => _loaded;

    /// <summary>Raised after the configuration was reloaded from disk or saved from here.</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Loads the file (migrating or creating it first) and starts watching it. Call on the UI thread:
    /// reloads are raised there. A file that fails to load is still watched, so fixing it brings the app back.
    /// </summary>
    public void Open()
    {
        try
        {
            var setupMessage = AppConfigurationStore.EnsureExists(_location);
            var snapshot = AppConfigurationStore.Load(FilePath);
            if (setupMessage is not null)
            {
                _log(setupMessage);
            }

            Use(snapshot);
        }
        catch (Exception ex)
        {
            _log($"Failed to load configuration: {ex.Message} Nothing will be saved until the file loads; fix it and it reloads.");
        }

        try
        {
            _watcher = new ConfigurationWatcher(FilePath) { LastKnownJson = _lastKnownJson };
            _watcher.Reloaded += (_, snapshot) => Reload(snapshot);
            _watcher.Failed += (_, message) => _log(message);
            _watcher.Start();
            _log($"Watching {FilePath} for changes.");
        }
        catch (Exception ex)
        {
            _log($"Could not watch the configuration file: {ex.Message}");
        }
    }

    /// <summary>
    /// Writes the configuration back; false when it was not written (the log says why). Refused while the
    /// file has never loaded: what is in memory then is an empty stand-in, and saving it would wipe
    /// everything in the file.
    /// </summary>
    public bool Save()
    {
        if (!_loaded)
        {
            _log($"Not saved: {FilePath} did not load. Fix the file - it reloads automatically - and try again.");
            return false;
        }

        if (!Write())
        {
            return false;
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void Dispose() => _watcher?.Dispose();

    private bool Write()
    {
        try
        {
            SshHost.Prune(Config);
            SetLastKnown(AppConfigurationStore.Save(Config, FilePath));
            _log($"Saved {FilePath}.");
            return true;
        }
        catch (Exception ex)
        {
            _log($"Failed to save configuration: {ex.Message}");
            return false;
        }
    }

    private void Reload(ConfigurationSnapshot snapshot)
    {
        Use(snapshot);
        Changed?.Invoke(this, EventArgs.Empty);

        var applications = Config.Applications.ToList();
        var hidden = applications.Count(app => app.Disabled);
        var hiddenText = hidden == 0 ? string.Empty : $", {hidden} disabled";
        _log($"Configuration reloaded ({applications.Count - hidden} application(s){hiddenText}, {Config.Activities.Count} activity(ies), {Config.RdpSessions.Count} RDP session(s)).");
    }

    private void Use(ConfigurationSnapshot snapshot)
    {
        Config = snapshot.Configuration;
        SetLastKnown(snapshot.Json);
        _loaded = true;

        Convert(ActivityMigration.IsNeeded, ActivityMigration.Convert, "before-activities", "profiles and sessions into activities");
        Convert(ActionMigration.IsNeeded, ActionMigration.Convert, "before-actions", "apps into actions");
    }

    /// <summary>
    /// Converts an older layout and saves the result, once, after keeping a copy of the file next to it.
    /// Without the copy nothing is converted. Also catches a file edited by hand that has the old layout again.
    /// </summary>
    private void Convert(Func<ConfigurationFile, bool> isNeeded, Func<ConfigurationFile, List<string>> convert, string suffix, string what)
    {
        if (!isNeeded(Config))
        {
            return;
        }

        try
        {
            var backup = $"{FilePath}.{DateTime.Now:yyyyMMdd-HHmmss}.{suffix}";
            File.Copy(FilePath, backup, overwrite: false);
            foreach (var message in convert(Config))
            {
                _log(message);
            }

            _log($"Kept the configuration from before the conversion as {backup}.");
            Write();
        }
        catch (Exception ex)
        {
            _log($"Failed to convert {what}: {ex.Message}");
        }
    }

    private void SetLastKnown(string json)
    {
        _lastKnownJson = json;
        if (_watcher is not null)
        {
            _watcher.LastKnownJson = json;
        }
    }
}
