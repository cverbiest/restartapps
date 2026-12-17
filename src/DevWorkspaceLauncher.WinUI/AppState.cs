using System.Collections.ObjectModel;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// What the window and its pages share: the configuration, the log and the busy flag. The pages, the
/// start page and the tray all run activities, actions and RDP sessions, so those runs live here rather
/// than on a page. The behaviour itself is Core's; this only wires it to the UI.
/// </summary>
public sealed class AppState
{
    private ConfigurationWatcher? _watcher;

    /// <summary>Whether <see cref="Config"/> came from the file. Until it has, nothing may be saved.</summary>
    private bool _loaded;

    public ConfigurationFile Config { get; private set; } = new();

    public string ConfigPath => AppConfigurationStore.FilePath;

    /// <summary>Every log entry, oldest first.</summary>
    public ObservableCollection<LogEntry> Log { get; } = [];

    public bool Busy { get; private set; }

    /// <summary>Whether the Workspaces page shows every recent workspace rather than the preferred ones.</summary>
    public bool ShowAllWorkspaces { get; set; }

    /// <summary>Raised with each entry as it is logged.</summary>
    public event EventHandler<LogEntry>? MessageLogged;

    /// <summary>
    /// Raised after the configuration was reloaded from disk or saved from here - either way the rail
    /// and the pages show what is now in the file.
    /// </summary>
    public event EventHandler? ConfigurationChanged;

    public event EventHandler? BusyChanged;

    /// <summary>Raised when workspaces may have opened, closed or been re-ticked outside the Workspaces page.</summary>
    public event EventHandler? WorkspacesChanged;

    public event EventHandler? WindowActivated;

    public IReadOnlyList<ApplicationAction> VisibleApplications => Config.Applications.Where(app => !app.Disabled).ToList();

    /// <summary>
    /// Loads the configuration (migrating or creating it first) and starts watching it. Call on the UI
    /// thread. A file that fails to load is still watched, so fixing it brings the app back.
    /// </summary>
    public void Initialize()
    {
        var lastKnownJson = string.Empty;
        try
        {
            var setupMessage = AppConfigurationStore.EnsureExists();
            var snapshot = AppConfigurationStore.Load();
            Config = snapshot.Configuration;
            lastKnownJson = snapshot.Json;
            _loaded = true;
            if (setupMessage is not null)
            {
                LogMessage(LogCategory.Configuration, setupMessage);
            }

            if (ConvertToActivities() | ConvertToActions())
            {
                lastKnownJson = AppConfigurationStore.ToJson(Config);
            }
        }
        catch (Exception ex)
        {
            LogMessage(LogCategory.Configuration, $"Failed to load configuration: {ex.Message} Nothing will be saved until the file loads; fix it and it reloads.");
        }

        // ~/.ssh/config is read again whenever the window comes to the front, so edits made elsewhere show.
        ReloadSshHosts();
        WindowActivated += (_, _) => ReloadSshHosts();

        try
        {
            _watcher = new ConfigurationWatcher(ConfigPath) { LastKnownJson = lastKnownJson };
            _watcher.Reloaded += (_, reloaded) => ApplyReload(reloaded);
            _watcher.Failed += (_, message) => LogMessage(LogCategory.Configuration, message);
            _watcher.Start();
            LogMessage(LogCategory.Configuration, $"Watching {ConfigPath} for changes.");
        }
        catch (Exception ex)
        {
            LogMessage(LogCategory.Configuration, $"Could not watch the configuration file: {ex.Message}");
        }
    }

    public void LogMessage(string message) => LogMessage(LogCategory.General, message);

    public void LogMessage(LogCategory category, string message)
    {
        var entry = new LogEntry(DateTime.Now, category, message);
        Log.Add(entry);
        MessageLogged?.Invoke(this, entry);
    }

    /// <summary>A log callback for Core code that takes one, logging under <paramref name="category"/>.</summary>
    public Action<string> Logger(LogCategory category) => message => LogMessage(category, message);

    /// <summary>Empties the log.</summary>
    public void ClearLog() => Log.Clear();

    /// <summary>
    /// Writes the configuration back. Refused while the file has never loaded: what is in memory then is
    /// an empty stand-in, and saving it would wipe every app, profile, session and activity in the file.
    /// </summary>
    public void Save()
    {
        if (!_loaded)
        {
            LogMessage(LogCategory.Configuration, $"Not saved: {ConfigPath} did not load. Fix the file - it reloads automatically - and try again.");
            return;
        }

        try
        {
            SshHost.Prune(Config);
            var json = AppConfigurationStore.Save(Config);
            if (_watcher is not null)
            {
                _watcher.LastKnownJson = json;
            }

            LogMessage(LogCategory.Configuration, $"Saved {ConfigPath}.");
            ConfigurationChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            LogMessage(LogCategory.Configuration, $"Failed to save configuration: {ex.Message}");
        }
    }

    public void RaiseWindowActivated() => WindowActivated?.Invoke(this, EventArgs.Empty);

    public void RaiseWorkspacesChanged() => WorkspacesChanged?.Invoke(this, EventArgs.Empty);

    /// <summary>Runs <paramref name="work"/> unless something else is running, with <see cref="Busy"/> set meanwhile.</summary>
    public async Task RunBusyAsync(Func<Task> work)
    {
        if (Busy)
        {
            return;
        }

        SetBusy(true);
        try
        {
            await work();
        }
        finally
        {
            SetBusy(false);
        }
    }

    // ----------------------------------------------------------------- actions

    /// <summary>Starts the apps that are not running.</summary>
    public Task StartAppsAsync(IReadOnlyList<ApplicationAction> apps) =>
        RunBusyAsync(() =>
        {
            foreach (var app in apps)
            {
                if (AppController.IsRunning(app))
                {
                    LogMessage(LogCategory.Actions, $"{app.Name} is already running.");
                }
                else
                {
                    AppController.Start(app, Logger(LogCategory.Actions));
                }
            }

            return Task.CompletedTask;
        });

    public Task StopAppsAsync(IReadOnlyList<ApplicationAction> apps) =>
        RunBusyAsync(async () =>
        {
            foreach (var app in apps)
            {
                await AppController.StopAsync(app, Logger(LogCategory.Actions));
            }
        });

    /// <summary>Stops the apps, waits a second, starts them again - the same shape as an activity's Restart.</summary>
    public Task RestartAppsAsync(IReadOnlyList<ApplicationAction> apps) =>
        RunBusyAsync(async () =>
        {
            foreach (var app in apps.Where(app => app.CanStop))
            {
                await AppController.StopAsync(app, Logger(LogCategory.Actions));
            }

            await Task.Delay(TimeSpan.FromSeconds(1));
            foreach (var app in apps)
            {
                // One that cannot be stopped is still running; starting it again would make a second one.
                if (!app.CanStop && AppController.IsRunning(app))
                {
                    LogMessage(LogCategory.Actions, $"{app.Name} cannot be stopped (StopMethod None) and is already running.");
                }
                else
                {
                    AppController.Start(app, Logger(LogCategory.Actions));
                }
            }
        });

    /// <summary>
    /// The one-click action: an application starts, or comes to the front when it is running; a built-in
    /// action runs.
    /// </summary>
    public void RunAction(ActionConfiguration action)
    {
        switch (action)
        {
            case ApplicationAction app:
                StartOrFocusApp(app);
                break;

            case BuiltInAction builtIn:
                BuiltInActionRunner.Run(builtIn, Logger(LogCategory.Actions));
                break;
        }
    }

    private void StartOrFocusApp(ApplicationAction app)
    {
        try
        {
            AppController.StartOrFocus(app, Logger(LogCategory.Actions));
        }
        catch (Exception ex)
        {
            LogMessage(LogCategory.Actions, $"Could not start {app.Name}: {ex.Message}");
        }
    }

    // -------------------------------------------------------------- activities

    /// <summary>Runs the activity, after asking about the networks its connects and opens need (<see cref="NetworkGate"/>).</summary>
    public async Task RunActivityAsync(Activity activity)
    {
        var sshHosts = SshHosts;
        if (!await NetworkGate.CheckAsync(this, NetworkRequirements.ForActivity(Config, activity, alias =>
                sshHosts.FirstOrDefault(host => string.Equals(host.Alias, alias, StringComparison.OrdinalIgnoreCase))?.Entry.ProxyJump)))
        {
            return;
        }

        await RunBusyAsync(async () =>
        {
            await ActivityRunner.RunAsync(activity, Config, Logger(LogCategory.Activities), session => RdpConnectWindow.Connect(this, session));
            RaiseWorkspacesChanged();
        });
    }

    // ---------------------------------------------------------------- networks

    /// <summary>
    /// Asks about the networks the workspaces need that are not there; true to go ahead. Open ones are
    /// left out: focusing a window needs no network.
    /// </summary>
    public Task<bool> CheckWorkspaceNetworksAsync(IEnumerable<(string Uri, string Name)> workspaces) =>
        NetworkGate.CheckAsync(this, workspaces
            .Select(workspace => (workspace.Name, Network: NetworkRequirements.ForWorkspace(Config, workspace.Uri)))
            .Where(need => need.Network is not null)
            .Select(need => new NetworkNeed(need.Name, need.Network!))
            .ToList());

    // ------------------------------------------------------------ RDP sessions

    /// <summary>
    /// Starts mstsc for a saved session, with a window that shows the connection until it is made, or
    /// why it failed. The clean-up runs on after it, while this app lives.
    /// </summary>
    public void ConnectRdp(RdpSession session) => ConnectRdp([session]);

    /// <summary>
    /// Connects the sessions, after asking about the networks they need (one question per network).
    /// With <paramref name="sshTunnel"/> they go through that SSH host, whatever their own setting.
    /// A tunnelled session - also one whose network is in SSH tunnel mode - needs its SSH host's network rather than its own.
    /// </summary>
    public async void ConnectRdp(IReadOnlyList<RdpSession> sessions, string? sshTunnel = null)
    {
        var needs = sessions.Select(session => (session.Name, Network: NetworkRequirements.ForRdpConnection(Config, session, sshTunnel)))
            .Where(need => need.Network is not null)
            .Select(need => new NetworkNeed(need.Name, need.Network!)).ToList();
        if (!await NetworkGate.CheckAsync(this, needs))
        {
            return;
        }

        if (sshTunnel is not null)
        {
            RememberSshTunnel(sshTunnel);
        }

        foreach (var session in sessions)
        {
            RdpConnectWindow.Connect(this, session, sshTunnel);
        }
    }

    /// <summary>Keeps the SSH host picked for a tunnel, which the next pick offers first.</summary>
    public void RememberSshTunnel(string alias)
    {
        if (!string.Equals(Config.LastSshTunnelHost, alias, StringComparison.Ordinal))
        {
            Config.LastSshTunnelHost = alias;
            Save();
        }
    }

    // --------------------------------------------------------------- SSH hosts

    /// <summary>~/.ssh/config as last read or written here.</summary>
    private SshConfigSnapshot _ssh = new(SshConfigDocument.Parse(string.Empty), string.Empty);

    public string SshConfigPath => SshConfigStore.FilePath;

    /// <summary>The connectable hosts in ~/.ssh/config, with their pins from the configuration.</summary>
    public IReadOnlyList<SshHost> SshHosts => _ssh.Document.Hosts.Select(entry => new SshHost(entry, Config)).ToList();

    /// <summary>Reads ~/.ssh/config again; the pages refresh when it changed.</summary>
    public void ReloadSshHosts()
    {
        try
        {
            var snapshot = SshConfigStore.Load();
            if (snapshot.Text != _ssh.Text)
            {
                _ssh = snapshot;
                ConfigurationChanged?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception ex)
        {
            LogMessage(LogCategory.Ssh, $"Could not read {SshConfigPath}: {ex.Message}");
        }
    }

    /// <summary>
    /// Changes ~/.ssh/config with <paramref name="edit"/> and writes it, unless the file changed since it
    /// was last read here: then it is only read again, and the edit has to be redone on what it now holds.
    /// </summary>
    public bool EditSshConfig(Func<SshConfigDocument, bool> edit)
    {
        try
        {
            var current = SshConfigStore.Load();
            if (current.Text != _ssh.Text)
            {
                _ssh = current;
                ConfigurationChanged?.Invoke(this, EventArgs.Empty);
                LogMessage(LogCategory.Ssh, $"Not saved: {SshConfigPath} changed outside the launcher. It has been read again; please redo the change.");
                return false;
            }

            if (!edit(current.Document))
            {
                return false;
            }

            var text = current.Document.ToText();
            SshConfigStore.Save(SshConfigPath, current.Text, text);
            _ssh = new SshConfigSnapshot(SshConfigDocument.Parse(text), text);
            LogMessage(LogCategory.Ssh, $"Saved {SshConfigPath}.");
            ConfigurationChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }
        catch (Exception ex)
        {
            LogMessage(LogCategory.Ssh, $"Failed to save {SshConfigPath}: {ex.Message}");
            ReloadSshHosts();
            return false;
        }
    }

    public void ConnectSsh(SshHost host) => ConnectSsh([host]);

    /// <summary>
    /// Connects to the hosts, after asking about the networks they need (one question per network). A host
    /// whose network is in SSH tunnel mode goes through that network's SSH host (ssh -J), and needs what
    /// that host needs instead.
    /// </summary>
    public async void ConnectSsh(IReadOnlyList<SshHost> hosts)
    {
        var needs = hosts.Select(host => (host.Alias, Network: NetworkRequirements.ForSshConnection(Config, host.Alias, host.Entry.ProxyJump)))
            .Where(need => need.Network is not null)
            .Select(need => new NetworkNeed(need.Alias, need.Network!)).ToList();
        if (!await NetworkGate.CheckAsync(this, needs))
        {
            return;
        }

        foreach (var host in hosts)
        {
            await SshLauncher.ConnectAsync(host.Alias, Config.SshClient, Logger(LogCategory.Ssh),
                NetworkRequirements.SshJumpFor(Config, host.Alias, host.Entry.ProxyJump));
        }
    }

    /// <summary>
    /// Adds a public key to each host's authorized keys (ssh-copy-id), one host after the other, after
    /// asking about the networks they need.
    /// </summary>
    public async Task CopySshIdAsync(IReadOnlyList<(SshHost Host, string PublicKey)> hosts)
    {
        var needs = hosts.Where(entry => entry.Host.Network is not null)
            .Select(entry => new NetworkNeed(entry.Host.Alias, entry.Host.Network!)).ToList();
        if (!await NetworkGate.CheckAsync(this, needs))
        {
            return;
        }

        foreach (var (host, publicKey) in hosts)
        {
            await SshCopyId.RunAsync(host.Alias, publicKey, Logger(LogCategory.Ssh));
        }
    }

    /// <summary>
    /// Turns app profiles and workspace sessions into activities, once: after a copy of the file is
    /// kept next to it, the converted configuration is saved. Also catches a file edited by hand, or by
    /// the WinForms app, that has them again.
    /// </summary>
    private bool ConvertToActivities()
    {
        if (!ActivityMigration.IsNeeded(Config))
        {
            return false;
        }

        try
        {
            var backup = $"{ConfigPath}.{DateTime.Now:yyyyMMdd-HHmmss}.before-activities";
            File.Copy(ConfigPath, backup, overwrite: false);
            foreach (var message in ActivityMigration.Convert(Config))
            {
                LogMessage(LogCategory.Configuration, message);
            }

            LogMessage(LogCategory.Configuration, $"Kept the configuration from before the conversion as {backup}.");
            Save();
            return true;
        }
        catch (Exception ex)
        {
            LogMessage(LogCategory.Configuration, $"Failed to convert profiles and sessions into activities: {ex.Message}");
            return false;
        }
    }

    /// <summary>
    /// Turns the apps of a file from before actions into application actions, once, keeping a copy of
    /// the file first as <see cref="ConvertToActivities"/> does.
    /// </summary>
    private bool ConvertToActions()
    {
        if (!ActionMigration.IsNeeded(Config))
        {
            return false;
        }

        try
        {
            var backup = $"{ConfigPath}.{DateTime.Now:yyyyMMdd-HHmmss}.before-actions";
            File.Copy(ConfigPath, backup, overwrite: false);
            foreach (var message in ActionMigration.Convert(Config))
            {
                LogMessage(LogCategory.Configuration, message);
            }

            LogMessage(LogCategory.Configuration, $"Kept the configuration from before the conversion as {backup}.");
            Save();
            return true;
        }
        catch (Exception ex)
        {
            LogMessage(LogCategory.Configuration, $"Failed to convert apps into actions: {ex.Message}");
            return false;
        }
    }

    private void ApplyReload(ConfigurationSnapshot snapshot)
    {
        Config = snapshot.Configuration;
        _loaded = true;
        ConvertToActivities();
        ConvertToActions();
        ConfigurationChanged?.Invoke(this, EventArgs.Empty);

        var visible = VisibleApplications.Count;
        var hidden = Config.Applications.Count() - visible;
        var hiddenText = hidden == 0 ? string.Empty : $", {hidden} disabled";
        LogMessage(LogCategory.Configuration, $"Configuration reloaded ({visible} application(s){hiddenText}, {Config.Activities.Count} activity(ies), {Config.RdpSessions.Count} RDP session(s)).");
    }

    private void SetBusy(bool busy)
    {
        Busy = busy;
        BusyChanged?.Invoke(this, EventArgs.Empty);
    }
}
