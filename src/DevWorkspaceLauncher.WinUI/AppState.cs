using System.Collections.ObjectModel;

namespace DevWorkspaceLauncher.WinUI;

/// <summary>
/// What the window and its pages share: the configuration, the log and the busy flag. The pages, the
/// start page and the tray all run activities, actions and RDP sessions, so those runs live here rather
/// than on a page. The behaviour itself is Core's; this only wires it to the UI.
/// </summary>
public sealed class AppState
{
    private readonly ConfigurationSession _configuration;

    public AppState()
    {
        _configuration = new ConfigurationSession(Logger(LogCategory.Configuration));
        _configuration.Changed += (_, _) =>
        {
            UpdateSshTunnels();
            ConfigurationChanged?.Invoke(this, EventArgs.Empty);
        };
    }

    public ConfigurationFile Config => _configuration.Config;

    public string ConfigPath => _configuration.FilePath;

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

    /// <summary>Loads the configuration and ~/.ssh/config. Call on the UI thread; see <see cref="ConfigurationSession.Open"/>.</summary>
    public void Initialize()
    {
        _configuration.Open();

        // ~/.ssh/config is read again whenever the window comes to the front, so edits made elsewhere show.
        ReloadSshHosts();
        UpdateSshTunnels();
        WindowActivated += (_, _) => ReloadSshHosts();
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

    /// <summary>Writes the configuration back; see <see cref="ConfigurationSession.Save"/>.</summary>
    public void Save() => _configuration.Save();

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
        if (!await ActivityRunner.CheckNetworksAsync(activity, Config, AskAboutNetworkAsync, Logger(LogCategory.Network)))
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
        ActivityRunner.CheckNetworksAsync(workspaces, Config, AskAboutNetworkAsync, Logger(LogCategory.Network));

    private Task<bool> CheckNetworksAsync(IReadOnlyList<NetworkNeed> needs) =>
        NetworkGate.CheckAsync(Config, needs, AskAboutNetworkAsync, Logger(LogCategory.Network));

    private Task<bool> AskAboutNetworkAsync(string networkId, IReadOnlyList<string> items) =>
        NetworkPromptWindow.AskAsync(this, networkId, items);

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
        if (!await CheckNetworksAsync(needs))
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

    /// <summary>Passes the networks' SSH tunnel modes on to ssh itself, for VS Code; see <see cref="SshTunnelConfig"/>.</summary>
    private void UpdateSshTunnels()
    {
        // Our own Include line is no outside change: take it in, or the next edit of a host is refused.
        if (_configuration.IsLoaded && SshTunnelConfig.Update(Config, Logger(LogCategory.Ssh)))
        {
            _ssh = SshConfigStore.Load();
        }
    }

    /// <summary>Reads ~/.ssh/config again; the pages refresh when it changed.</summary>
    public void ReloadSshHosts()
    {
        try
        {
            var snapshot = SshConfigStore.Load();
            if (snapshot.Text != _ssh.Text)
            {
                _ssh = snapshot;
                UpdateSshTunnels();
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
            UpdateSshTunnels();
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
        if (!await CheckNetworksAsync(needs))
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
        if (!await CheckNetworksAsync(needs))
        {
            return;
        }

        foreach (var (host, publicKey) in hosts)
        {
            await SshCopyId.RunAsync(host.Alias, publicKey, Logger(LogCategory.Ssh));
        }
    }

    private void SetBusy(bool busy)
    {
        Busy = busy;
        BusyChanged?.Invoke(this, EventArgs.Empty);
    }
}
