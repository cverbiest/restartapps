using System.ComponentModel;
using System.Diagnostics;
using Krypton.Navigator;
using Krypton.Toolkit;

namespace DevWorkspaceLauncher;

internal static class Program
{
    private static readonly KryptonManager ThemeManager = new() { GlobalPaletteMode = PaletteMode.Microsoft365Blue };

    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        try
        {
            Application.Run(new MainForm());

            // Sessions still open need this process: it closes their SSH tunnel and removes their temporary
            // credential when they end. It has no window by then.
            RdpConnection.WhenSessionsEndAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            KryptonMessageBox.Show(
                ex.Message,
                "Error",
                KryptonMessageBoxButtons.OK,
                KryptonMessageBoxIcon.Error);
        }
    }
}

internal sealed class MainForm : KryptonForm
{
    private readonly ConfigurationSession _configuration;

    private ConfigurationFile Config => _configuration.Config;

    /// <summary>The rows shown in the grid: the enabled apps, by reference into <see cref="Config"/>.</summary>
    private readonly BindingList<ApplicationAction> _visible = [];

    private readonly KryptonDataGridView _grid = new();
    private readonly KryptonTextBox _txtLog = new();
    private readonly KryptonButton _btnRestart = new();
    private readonly KryptonButton _btnRestartSelected = new();
    private readonly KryptonButton _btnEdit = new();

    private readonly KryptonNavigator _tabs = new();
    private readonly KryptonPage _workspacesPage = new();
    private readonly KryptonDataGridView _workspaceGrid = new();
    private readonly KryptonCheckBox _showAllWorkspaces = new();
    private readonly KryptonLabel _workspaceCount = new();
    private readonly KryptonButton _btnRefreshWorkspaces = new();
    private readonly KryptonButton _btnCloseWorkspaces = new();
    private readonly KryptonButton _btnOpenWorkspaces = new();
    private readonly FlowLayoutPanel _activityQuickRun = new();
    private readonly List<KryptonButton> _activityButtons = [];
    private readonly System.Windows.Forms.Timer _workspaceRefreshTimer = new() { Interval = 300 };

    /// <summary>
    /// The Close and Open ticks, by workspace URI. Held outside the grid so a refresh - which happens
    /// whenever the window is activated - does not wipe a selection the user is still building.
    /// </summary>
    private readonly Dictionary<string, (bool Close, bool Open)> _workspaceTicks = new(StringComparer.OrdinalIgnoreCase);

    private bool _dropTargetsEnabled;
    private bool _busy;

    public MainForm()
    {
        _configuration = new ConfigurationSession(LogMessage);
        _configuration.Changed += (_, _) => ApplyConfiguration();

        Text = AppIdentity.DisplayName;
        MinimumSize = new Size(660, 740);
        Size = new Size(740, 840);
        StartPosition = FormStartPosition.CenterScreen;
        MaximizeBox = false;
        Padding = new Padding(16);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            BackColor = Color.Transparent
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 60));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 40));
        Controls.Add(layout);

        layout.Controls.Add(BuildHeader(), 0, 0);

        // The one-click buttons sit outside the tabs so they stay reachable from either tab.
        _activityQuickRun.Dock = DockStyle.Fill;
        _activityQuickRun.BackColor = Color.Transparent;
        _activityQuickRun.WrapContents = false;
        _activityQuickRun.AutoScroll = true;
        _activityQuickRun.Padding = new Padding(0, 2, 0, 2);
        layout.Controls.Add(_activityQuickRun, 0, 1);

        layout.Controls.Add(BuildTabs(), 0, 2);
        layout.Controls.Add(BuildActionBar(), 0, 3);

        _txtLog.Dock = DockStyle.Fill;
        _txtLog.Multiline = true;
        _txtLog.ScrollBars = ScrollBars.Vertical;
        _txtLog.ReadOnly = true;
        _txtLog.WordWrap = false;
        _txtLog.StateCommon.Content.Font = new Font("Consolas", 9F);
        layout.Controls.Add(_txtLog, 0, 4);

        _workspaceRefreshTimer.Tick += (_, _) =>
        {
            _workspaceRefreshTimer.Stop();
            RefreshWorkspaces();
        };

        _tabs.SelectedPageChanged += (_, _) =>
        {
            if (_tabs.SelectedPage == _workspacesPage)
            {
                RefreshWorkspaces();
            }
        };

        // Coming back to the window is the moment the open/closed state is most likely stale.
        Activated += (_, _) =>
        {
            if (_tabs.SelectedPage == _workspacesPage)
            {
                _workspaceRefreshTimer.Stop();
                _workspaceRefreshTimer.Start();
            }
        };

        Shown += (_, _) =>
        {
            Activate();
            _configuration.Open();
            ApplyConfiguration();
            EnableDropTarget(this);
            _dropTargetsEnabled = true;
        };

        FormClosed += (_, _) =>
        {
            _workspaceRefreshTimer.Stop();
            _configuration.Dispose();
        };
    }

    // ------------------------------------------------------------------ chrome

    private KryptonPanel BuildHeader()
    {
        var header = new KryptonPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 0, 0, 10) };
        var title = new KryptonLabel
        {
            Dock = DockStyle.Top,
            Text = AppIdentity.DisplayName,
            Values =
            {
                ExtraText = "Tick Kill to stop an app, Restart to start it again.\nDrop an executable or shortcut here to add it."
            }
        };
        title.StateCommon.ShortText.Font = new Font(Font.FontFamily, 15F, FontStyle.Bold);
        title.StateCommon.LongText.Color1 = Color.FromArgb(92, 102, 112);
        header.Controls.Add(title);
        return header;
    }

    private KryptonNavigator BuildTabs()
    {
        _tabs.Dock = DockStyle.Fill;
        _tabs.NavigatorMode = NavigatorMode.BarTabGroup;
        _tabs.Button.CloseButtonDisplay = ButtonDisplay.Hide;
        _tabs.AllowPageDrag = false;
        _tabs.Pages.Add(BuildWorkspacesPage());
        _tabs.Pages.Add(BuildAppsPage());
        _tabs.SelectedIndex = 0;
        return _tabs;
    }

    private KryptonPage BuildAppsPage()
    {
        var page = new KryptonPage
        {
            Text = "Apps",
            TextTitle = string.Empty,
            TextDescription = string.Empty,
            Padding = new Padding(4)
        };

        BuildGrid();
        page.Controls.Add(_grid);
        return page;
    }

    private KryptonPage BuildWorkspacesPage()
    {
        _workspacesPage.Text = "Workspaces";
        _workspacesPage.TextTitle = string.Empty;
        _workspacesPage.TextDescription = string.Empty;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2,
            BackColor = Color.Transparent,
            Padding = new Padding(4)
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        layout.Controls.Add(BuildWorkspaceBar(), 0, 0);

        BuildWorkspaceGrid();
        layout.Controls.Add(_workspaceGrid, 0, 1);

        _workspacesPage.Controls.Add(layout);
        return _workspacesPage;
    }

    private TableLayoutPanel BuildWorkspaceBar()
    {
        var bar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 5,
            RowCount = 1,
            BackColor = Color.Transparent
        };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 84));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));

        _showAllWorkspaces.Text = "Show all recent";
        _showAllWorkspaces.Dock = DockStyle.Fill;
        _showAllWorkspaces.Margin = new Padding(0, 2, 6, 2);
        _showAllWorkspaces.CheckedChanged += (_, _) => RefreshWorkspaces();
        bar.Controls.Add(_showAllWorkspaces, 0, 0);

        _workspaceCount.Dock = DockStyle.Fill;
        _workspaceCount.Margin = new Padding(0, 2, 6, 2);
        bar.Controls.Add(_workspaceCount, 1, 0);

        _btnCloseWorkspaces.Text = "Close Selected";
        _btnCloseWorkspaces.Dock = DockStyle.Fill;
        _btnCloseWorkspaces.Margin = new Padding(0, 2, 6, 2);
        _btnCloseWorkspaces.ToolTipValues.EnableToolTips = true;
        _btnCloseWorkspaces.ToolTipValues.Description =
            "Ask the windows ticked Close to close. Never forced, so unsaved work still prompts.";
        _btnCloseWorkspaces.Click += CloseWorkspacesButton_Click;
        bar.Controls.Add(_btnCloseWorkspaces, 2, 0);

        _btnOpenWorkspaces.Text = "Open Selected";
        _btnOpenWorkspaces.Dock = DockStyle.Fill;
        _btnOpenWorkspaces.Margin = new Padding(0, 2, 6, 2);
        _btnOpenWorkspaces.ToolTipValues.EnableToolTips = true;
        _btnOpenWorkspaces.ToolTipValues.Description = "Open every workspace ticked Open.";
        _btnOpenWorkspaces.Click += OpenWorkspacesButton_Click;
        bar.Controls.Add(_btnOpenWorkspaces, 3, 0);

        _btnRefreshWorkspaces.Text = "Refresh";
        _btnRefreshWorkspaces.Dock = DockStyle.Fill;
        _btnRefreshWorkspaces.Margin = new Padding(0, 2, 0, 2);
        _btnRefreshWorkspaces.ToolTipValues.EnableToolTips = true;
        _btnRefreshWorkspaces.ToolTipValues.Description = "Re-read the workspace list and check which ones are open.";
        _btnRefreshWorkspaces.Click += (_, _) => RefreshWorkspaces();
        bar.Controls.Add(_btnRefreshWorkspaces, 4, 0);

        return bar;
    }

    private void BuildWorkspaceGrid()
    {
        _workspaceGrid.Dock = DockStyle.Fill;
        _workspaceGrid.AutoGenerateColumns = false;
        _workspaceGrid.AllowUserToAddRows = false;
        _workspaceGrid.AllowUserToDeleteRows = false;
        _workspaceGrid.AllowUserToResizeRows = false;
        _workspaceGrid.AllowUserToOrderColumns = false;
        _workspaceGrid.RowHeadersVisible = false;
        _workspaceGrid.MultiSelect = false;
        _workspaceGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _workspaceGrid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

        _workspaceGrid.Columns.Add(CreateWorkspaceFlagColumn(
            "Preferred",
            "Pref",
            42,
            "Keep this workspace on the preferred list."));

        _workspaceGrid.Columns.Add(CreateWorkspaceFlagColumn(
            "Close",
            "Close",
            50,
            "Include this window in Close Selected."));

        _workspaceGrid.Columns.Add(CreateWorkspaceFlagColumn(
            "Open",
            "Open",
            48,
            "Include this workspace in Open Selected."));

        _workspaceGrid.Columns.Add(new KryptonDataGridViewTextBoxColumn
        {
            Name = "Workspace",
            HeaderText = "Workspace",
            Width = 140,
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });

        _workspaceGrid.Columns.Add(new KryptonDataGridViewTextBoxColumn
        {
            Name = "Location",
            HeaderText = "Location",
            ReadOnly = true,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });

        _workspaceGrid.Columns.Add(new KryptonDataGridViewTextBoxColumn
        {
            Name = "Status",
            HeaderText = "Status",
            Width = 56,
            ReadOnly = true,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });

        _workspaceGrid.Columns.Add(new KryptonDataGridViewButtonColumn
        {
            Name = "Action",
            HeaderText = string.Empty,
            Width = 76,
            UseColumnTextForButtonValue = false,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });

        _workspaceGrid.CellContentClick += WorkspaceGrid_CellContentClick;

        // Tick boxes otherwise only commit when the cell loses focus.
        _workspaceGrid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_workspaceGrid.IsCurrentCellDirty && _workspaceGrid.CurrentCell is DataGridViewCheckBoxCell)
            {
                _workspaceGrid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        };

        _workspaceGrid.CellValueChanged += WorkspaceGrid_CellValueChanged;
    }

    private static KryptonDataGridViewCheckBoxColumn CreateWorkspaceFlagColumn(
        string name,
        string header,
        int width,
        string tooltip)
    {
        return new KryptonDataGridViewCheckBoxColumn
        {
            Name = name,
            HeaderText = header,
            Width = width,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            Resizable = DataGridViewTriState.False,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            ToolTipText = tooltip,
            DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter }
        };
    }

    private TableLayoutPanel BuildActionBar()
    {
        var buttonLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 4)
        };
        buttonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        buttonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 35));
        buttonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        _btnRestart.Dock = DockStyle.Fill;
        _btnRestart.Margin = new Padding(0, 0, 6, 0);
        _btnRestart.Text = "Kill && Start Selected";
        _btnRestart.Click += RestartButton_Click;
        buttonLayout.Controls.Add(_btnRestart, 0, 0);

        _btnRestartSelected.Dock = DockStyle.Fill;
        _btnRestartSelected.Margin = new Padding(6, 0, 6, 0);
        _btnRestartSelected.Text = "Restart Selected";
        _btnRestartSelected.Click += RestartSelectedButton_Click;
        buttonLayout.Controls.Add(_btnRestartSelected, 1, 0);

        _btnEdit.Dock = DockStyle.Fill;
        _btnEdit.Margin = new Padding(6, 0, 0, 0);
        _btnEdit.Text = "Edit Config";
        _btnEdit.Click += EditButton_Click;
        buttonLayout.Controls.Add(_btnEdit, 2, 0);
        return buttonLayout;
    }

    private void BuildGrid()
    {
        _grid.Dock = DockStyle.Fill;
        _grid.AutoGenerateColumns = false;
        _grid.AllowUserToAddRows = false;
        _grid.AllowUserToDeleteRows = false;
        _grid.AllowUserToResizeRows = false;
        _grid.AllowUserToOrderColumns = false;
        _grid.RowHeadersVisible = false;
        _grid.MultiSelect = false;
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _grid.EditMode = DataGridViewEditMode.EditOnEnter;

        _grid.Columns.Add(new KryptonDataGridViewTextBoxColumn
        {
            HeaderText = "Application",
            DataPropertyName = nameof(ApplicationAction.Name),
            ReadOnly = true,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });
        _grid.Columns.Add(CreateFlagColumn("Kill", nameof(ApplicationAction.Kill)));
        _grid.Columns.Add(CreateFlagColumn("Restart", nameof(ApplicationAction.Restart)));

        _grid.DataSource = _visible;

        // Check box edits are only committed when the cell loses focus otherwise.
        _grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (_grid.IsCurrentCellDirty && _grid.CurrentCell is DataGridViewCheckBoxCell)
            {
                _grid.CommitEdit(DataGridViewDataErrorContexts.Commit);
            }
        };

        _grid.DataBindingComplete += (_, _) => StyleRows();
    }

    private static KryptonDataGridViewCheckBoxColumn CreateFlagColumn(string header, string property)
    {
        return new KryptonDataGridViewCheckBoxColumn
        {
            Name = header,
            HeaderText = header,
            DataPropertyName = property,
            Width = 64,
            AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
            Resizable = DataGridViewTriState.False,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleCenter }
        };
    }

    /// <summary>Locks the Kill box for apps whose StopMethod is None, so the rule is visible.</summary>
    private void StyleRows()
    {
        foreach (DataGridViewRow row in _grid.Rows)
        {
            if (row.DataBoundItem is not ApplicationAction app)
            {
                continue;
            }

            var cell = row.Cells["Kill"];
            cell.ReadOnly = !app.CanStop;
            cell.Style.BackColor = app.CanStop ? Color.Empty : Color.FromArgb(240, 240, 240);
            cell.ToolTipText = app.CanStop
                ? string.Empty
                : "StopMethod is None: this application is never stopped.";
        }
    }

    // --------------------------------------------------------------- binding

    /// <summary>Rebinds everything that comes from the configuration file.</summary>
    private void ApplyConfiguration()
    {
        if (_configuration.IsLoaded)
        {
            SshTunnelConfig.Update(Config, LogMessage);
        }

        _visible.RaiseListChangedEvents = false;
        _visible.Clear();
        foreach (var app in Config.Applications.Where(app => !app.Disabled))
        {
            _visible.Add(app);
        }

        _visible.RaiseListChangedEvents = true;
        _visible.ResetBindings();

        RebuildActivityControls();
        RefreshWorkspaces();
    }

    // --------------------------------------------------------------- restart

    private async void RestartButton_Click(object? sender, EventArgs e)
    {
        await RestartAppsAsync(stopOnlySelected: false);
    }

    private async void RestartSelectedButton_Click(object? sender, EventArgs e)
    {
        await RestartAppsAsync(stopOnlySelected: true);
    }

    private async Task RestartAppsAsync(bool stopOnlySelected)
    {
        if (_busy)
        {
            return;
        }

        _grid.EndEdit();
        SetBusy(true);

        try
        {
            await AppController.KillAndStartAsync(_visible.ToList(), stopOnlySelected, LogMessage);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        _btnRestart.Enabled = !busy;
        _btnRestartSelected.Enabled = !busy;
        _btnEdit.Enabled = !busy;
        foreach (var button in _activityButtons)
        {
            button.Enabled = !busy;
        }
    }

    // ------------------------------------------------------------------ edit

    private void EditButton_Click(object? sender, EventArgs e) => ConfigFileOpener.Open(_configuration.FilePath, LogMessage);

    // ------------------------------------------------------------- drag/drop

    private void EnableDropTarget(Control control)
    {
        control.AllowDrop = true;
        control.DragEnter += DropTarget_DragEnter;
        control.DragDrop += DropTarget_DragDrop;

        foreach (Control child in control.Controls)
        {
            EnableDropTarget(child);
        }
    }

    private static void DropTarget_DragEnter(object? sender, DragEventArgs e)
    {
        e.Effect = e.Data?.GetDataPresent(DataFormats.FileDrop) == true
            ? DragDropEffects.Copy
            : DragDropEffects.None;
    }

    private void DropTarget_DragDrop(object? sender, DragEventArgs e)
    {
        if (e.Data?.GetData(DataFormats.FileDrop) is not string[] paths || paths.Length == 0)
        {
            return;
        }

        _grid.EndEdit();

        var added = DroppedApps.Add(Config, paths, LogMessage);
        if (added.Count == 0)
        {
            return;
        }

        // Saving shows them; when it fails they are still in use until the next reload.
        if (!_configuration.Save())
        {
            ApplyConfiguration();
        }
    }

    // ------------------------------------------------------------ workspaces

    private void RefreshWorkspaces()
    {
        // A tick box left mid-edit would otherwise throw when the rows are replaced.
        _workspaceGrid.EndEdit();

        var rows = WorkspaceController.LoadRows(Config, _showAllWorkspaces.Checked, _workspaceTicks);

        _workspaceGrid.Rows.Clear();
        foreach (var row in rows)
        {
            var index = _workspaceGrid.Rows.Add(
                row.Preferred,
                row.Close,
                row.Open,
                row.Name,
                row.Location,
                row.IsOpen ? "Open" : string.Empty,
                row.IsOpen ? "Focus" : "Launch");

            var gridRow = _workspaceGrid.Rows[index];
            gridRow.Tag = row;
            gridRow.Cells["Location"].ToolTipText = row.Uri;

            // Closing needs a window to act on, so the tick is meaningless for a closed workspace.
            var close = gridRow.Cells["Close"];
            close.ReadOnly = !row.IsOpen;
            close.Style.BackColor = row.IsOpen ? Color.Empty : Color.FromArgb(240, 240, 240);
        }

        _workspaceCount.Text = _showAllWorkspaces.Checked
            ? $"{rows.Count} recent"
            : $"{rows.Count} preferred";
    }

    private void WorkspaceGrid_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || _workspaceGrid.Rows[e.RowIndex].Tag is not WorkspaceRow row)
        {
            return;
        }

        var ticked = _workspaceGrid.Rows[e.RowIndex].Cells[e.ColumnIndex].Value is true;

        switch (_workspaceGrid.Columns[e.ColumnIndex].Name)
        {
            case "Close":
                row.Close = ticked;
                break;

            case "Open":
                row.Open = ticked;
                break;

            default:
                return;
        }

        _workspaceTicks[row.Uri] = (row.Close, row.Open);
    }

    private List<WorkspaceRow> WorkspaceRowsInGrid()
    {
        return _workspaceGrid.Rows
            .Cast<DataGridViewRow>()
            .Select(gridRow => gridRow.Tag)
            .OfType<WorkspaceRow>()
            .ToList();
    }

    private async void OpenWorkspacesButton_Click(object? sender, EventArgs e)
    {
        var ticked = WorkspaceRowsInGrid().Where(row => row.Open).ToList();
        if (ticked.Count == 0)
        {
            LogMessage("No workspace is ticked Open.");
            return;
        }

        await OpenWorkspacesAsync(ticked.Select(row => (row.Uri, row.Name)).ToList());
    }

    private async Task OpenWorkspacesAsync(IReadOnlyList<(string Uri, string Name)> workspaces)
    {
        var closed = WorkspaceRowsInGrid().Where(row => row.Open && !row.IsOpen).Select(row => (row.Uri, row.Name));
        if (!await CheckNetworksAsync(closed))
        {
            return;
        }

        await WorkspaceController.OpenAsync(workspaces, Config.VsCodeExecutable, LogMessage);
        RefreshWorkspaces();
    }

    private async void CloseWorkspacesButton_Click(object? sender, EventArgs e)
    {
        var ticked = WorkspaceRowsInGrid().Where(row => row.Close && row.IsOpen).ToList();
        if (ticked.Count == 0)
        {
            LogMessage("No open workspace is ticked Close.");
            return;
        }

        foreach (var row in ticked)
        {
            await CloseWorkspaceAsync(row);
        }

        RefreshWorkspaces();
    }

    private Task CloseWorkspaceAsync(WorkspaceRow row) => WorkspaceController.CloseAsync(row.Name, row.Uri, row.WindowTitle, LogMessage);

    // ------------------------------------------------------------ activities

    private void RebuildActivityControls()
    {
        foreach (var button in _activityButtons)
        {
            _activityQuickRun.Controls.Remove(button);
            button.Dispose();
        }

        _activityButtons.Clear();
        _activityQuickRun.Controls.Clear();

        _activityQuickRun.Controls.Add(new KryptonLabel
        {
            Text = Config.Activities.Count == 0 ? "No activities yet - add them in the WinUI app or the configuration file." : "One click activities:",
            Margin = new Padding(0, 8, 8, 0),
            AutoSize = true
        });

        foreach (var activity in Config.Activities)
        {
            var button = new KryptonButton
            {
                Text = activity.Name,
                AutoSize = true,
                Margin = new Padding(0, 4, 6, 4),
                Tag = activity,
                Enabled = !_busy
            };
            button.ToolTipValues.EnableToolTips = true;
            button.ToolTipValues.Description = $"Run '{activity.Name}'.";
            button.Click += ActivityButton_Click;

            if (_dropTargetsEnabled)
            {
                EnableDropTarget(button);
            }

            _activityButtons.Add(button);
            _activityQuickRun.Controls.Add(button);
        }
    }

    private async void ActivityButton_Click(object? sender, EventArgs e)
    {
        if (_busy || sender is not KryptonButton { Tag: Activity activity })
        {
            return;
        }

        SetBusy(true);
        try
        {
            if (await ActivityRunner.CheckNetworksAsync(activity, Config, AskAboutNetworkAsync, LogMessage))
            {
                await ActivityRunner.RunAsync(activity, Config, LogMessage);
            }
        }
        finally
        {
            SetBusy(false);
        }

        RefreshWorkspaces();
    }

    private void WorkspaceGrid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0 || _workspaceGrid.Rows[e.RowIndex].Tag is not WorkspaceRow row)
        {
            return;
        }

        switch (_workspaceGrid.Columns[e.ColumnIndex].Name)
        {
            case "Action":
                LaunchWorkspace(row);
                return;

            case "Preferred":
                TogglePreferred(row);
                return;
        }
    }

    private void TogglePreferred(WorkspaceRow row)
    {
        WorkspaceController.TogglePreferred(Config, row, LogMessage);
        if (!_configuration.Save())
        {
            RefreshWorkspaces();
        }
    }

    private async void LaunchWorkspace(WorkspaceRow row)
    {
        if (row.IsOpen || await CheckNetworksAsync([(row.Uri, row.Name)]))
        {
            WorkspaceController.Launch(row, Config.VsCodeExecutable, LogMessage);
        }
    }

    // -------------------------------------------------------------- networks

    private Task<bool> CheckNetworksAsync(IEnumerable<(string Uri, string Name)> workspaces) =>
        ActivityRunner.CheckNetworksAsync(workspaces, Config, AskAboutNetworkAsync, LogMessage);

    private Task<bool> AskAboutNetworkAsync(string networkId, IReadOnlyList<string> items)
    {
        var name = NetworkRequirements.NameOf(Config, networkId);
        var answer = KryptonMessageBox.Show(
            $"{string.Join(", ", items)} {(items.Count == 1 ? "needs" : "need")} {name}, which is not connected now.\n\nContinue anyway?",
            $"{name} - network needed",
            KryptonMessageBoxButtons.YesNo,
            KryptonMessageBoxIcon.Warning);
        return Task.FromResult(answer == DialogResult.Yes);
    }

    // ------------------------------------------------------------------ misc

    protected override void WndProc(ref Message m)
    {
        if (UserEnvironment.IsEnvironmentChange((uint)m.Msg, m.LParam))
        {
            try
            {
                UserEnvironment.Refresh();
                LogMessage("Environment variables changed; apps started from now on get the new values.");
            }
            catch (Exception ex)
            {
                LogMessage($"Failed to reload environment variables: {ex.Message}");
            }
        }

        base.WndProc(ref m);
    }

    private void LogMessage(string message)
    {
        _txtLog.AppendText($"{DateTime.Now:HH:mm:ss}: {message}{Environment.NewLine}");
        Refresh();
    }
}
