using System.Diagnostics;

namespace DevWorkspaceLauncher;

/// <summary>Stops, starts and checks the configured applications.</summary>
public static class AppController
{
    /// <summary>
    /// Whether the app is running now: for <see cref="StopMethod.Window"/>, whether a window with its
    /// AppUserModelID is open (a PWA has no process of its own); otherwise whether a process with the
    /// command line's executable name exists.
    /// </summary>
    public static bool IsRunning(ApplicationAction app)
    {
        if (!app.IsTracked)
        {
            return false;
        }

        if (app.StopMethod == StopMethod.Window)
        {
            return !string.IsNullOrWhiteSpace(app.WindowAumid) && WindowFinder.FindByAumid(app.WindowAumid).Count > 0;
        }

        var processName = CommandLineParser.GetProcessName(app.ExpandedCommandline);
        if (string.IsNullOrWhiteSpace(processName))
        {
            return false;
        }

        var processes = Process.GetProcessesByName(processName);
        foreach (var process in processes)
        {
            process.Dispose();
        }

        return processes.Length > 0;
    }

    /// <summary>
    /// Stops the apps ticked Kill (or, with <paramref name="stopOnlySelected"/>, the ones ticked Restart),
    /// waits a second, then starts the ones ticked Restart.
    /// </summary>
    public static async Task KillAndStartAsync(IReadOnlyList<ApplicationAction> visibleApps, bool stopOnlySelected, Action<string> log)
    {
        var appsToStart = visibleApps.Where(app => app.Restart).ToList();
        var appsToStop = stopOnlySelected
            ? appsToStart.Where(app => app.CanStop).ToList()
            : visibleApps.Where(app => app.Kill && app.CanStop).ToList();

        if (appsToStop.Count == 0 && appsToStart.Count == 0)
        {
            log(stopOnlySelected
                ? "No applications selected."
                : "Nothing to do: no application is ticked Kill or Restart.");
            return;
        }

        try
        {
            if (appsToStop.Count == 0)
            {
                log("Nothing to stop.");
            }
            else
            {
                log(stopOnlySelected ? "STOPPING selected applications..." : "STOPPING applications...");
                foreach (var app in appsToStop)
                {
                    await StopAsync(app, log);
                }

                await Task.Delay(TimeSpan.FromSeconds(1));
            }

            if (appsToStart.Count == 0)
            {
                log("No applications ticked Restart; nothing to start.");
            }
            else
            {
                log("STARTING selected applications...");
                foreach (var app in appsToStart)
                {
                    Start(app, log);
                }
            }

            log("Operation Complete.");
        }
        catch (Exception ex)
        {
            log($"Error: {ex.Message}");
        }
    }

    public static async Task StopAsync(ApplicationAction app, Action<string> log)
    {
        switch (app.StopMethod)
        {
            case StopMethod.None:
                log($"Skipping {app.Name}: StopMethod is None.");
                return;

            case StopMethod.Window:
                await CloseWindowsAsync(app, log);
                return;

            case StopMethod.Process when !app.IsTracked:
                log($"Skipping {app.Name}: it runs a script, and stopping {CommandLineParser.GetProcessName(app.ExpandedCommandline)} would stop every other one too.");
                return;

            default:
                var processName = CommandLineParser.GetProcessName(app.ExpandedCommandline);
                if (string.IsNullOrWhiteSpace(processName))
                {
                    log($"Skipping {app.Name}: no executable found in the command line.");
                    return;
                }

                log($"Stopping {app.Name} ({processName})...");
                StopProcesses(processName);
                return;
        }
    }

    /// <summary>
    /// The one-click app: brings its window to the front when it is running, starts it otherwise.
    /// Never stops anything.
    /// </summary>
    public static void StartOrFocus(ApplicationAction app, Action<string> log)
    {
        if (!IsRunning(app))
        {
            Start(app, log);
            return;
        }

        var windows = app.StopMethod == StopMethod.Window && !string.IsNullOrWhiteSpace(app.WindowAumid)
            ? WindowFinder.FindByAumid(app.WindowAumid)
            : WindowFinder.FindByProcessName(CommandLineParser.GetProcessName(app.ExpandedCommandline));
        if (windows.Count == 0)
        {
            log($"{app.Name} is running but has no window to bring to the front.");
            return;
        }

        log($"Bringing {app.Name} to the front.");
        WindowFinder.BringToFront(windows[0].Handle);
    }

    public static void Start(ApplicationAction app, Action<string> log)
    {
        log($"Starting {app.Name}...");
        try
        {
            if (app.Output != OutputCapture.None)
            {
                CapturedOutput.Start(app)?.Dispose();
            }
            else if (app.RunAsAdministrator)
            {
                StartElevated(app.ExpandedCommandline);
            }
            else
            {
                StartCommand(app.ExpandedCommandline);
            }
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            log($"{app.Name} was not started: the administrator prompt was cancelled.");
        }
        catch (Exception ex)
        {
            log($"Failed to start {app.Name}: {ex.Message}");
        }
    }

    /// <summary>
    /// Starts the app directly (not through <c>cmd /c start</c>) and returns its process, for a caller that
    /// waits for it to end - a script that sets something up. Elevated when it runs as administrator.
    /// Null when it did not start; the reason is logged. The caller disposes the process.
    /// </summary>
    public static Process? StartAndReturnProcess(ApplicationAction app, Action<string> log)
    {
        log($"Starting {app.Name}...");
        try
        {
            if (app.Output != OutputCapture.None)
            {
                // The wrapper ends when the program does, so it is the process to wait for.
                return CapturedOutput.Start(app);
            }

            var (fileName, arguments) = CommandLineParser.Split(app.ExpandedCommandline);
            var process = Process.Start(new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                Verb = app.RunAsAdministrator ? "runas" : string.Empty,
                UseShellExecute = true
            });
            if (process is null)
            {
                log($"{app.Name} started, but Windows gave no process to wait for.");
            }

            return process;
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            log($"{app.Name} was not started: the administrator prompt was cancelled.");
        }
        catch (Exception ex)
        {
            log($"Failed to start {app.Name}: {ex.Message}");
        }

        return null;
    }

    /// <summary>
    /// Closes the windows matching the app's AppUserModelID. Used for browser-hosted PWAs, which
    /// share their process with every other window of that browser.
    /// </summary>
    private static async Task CloseWindowsAsync(ApplicationAction app, Action<string> log)
    {
        if (string.IsNullOrWhiteSpace(app.WindowAumid))
        {
            log($"Skipping {app.Name}: StopMethod is Window but WindowAumid is not set.");
            return;
        }

        var windows = WindowFinder.FindByAumid(app.WindowAumid);
        if (windows.Count == 0)
        {
            log($"{app.Name}: no window matching '{app.WindowAumid}' is open.");
            return;
        }

        log($"Closing {app.Name} ({windows.Count} window(s) matching '{app.WindowAumid}')...");
        foreach (var window in windows)
        {
            WindowFinder.Close(window.Handle);
        }

        // Give the app a moment to take the close down cleanly.
        for (var attempt = 0; attempt < 20; attempt++)
        {
            if (windows.All(window => !WindowFinder.StillOpen(window.Handle)))
            {
                log($"{app.Name}: closed.");
                return;
            }

            await Task.Delay(150);
        }

        var remaining = windows.Count(window => WindowFinder.StillOpen(window.Handle));
        log($"{app.Name}: {remaining} window(s) did not close within 3 seconds.");
    }

    private static void StopProcesses(string processName)
    {
        foreach (var process in Process.GetProcessesByName(processName))
        {
            try
            {
                process.Kill(entireProcessTree: true);
            }
            catch
            {
                // Match the PowerShell prototype's SilentlyContinue behavior.
            }
            finally
            {
                process.Dispose();
            }
        }
    }

    /// <summary>ShellExecute's error when the user answers No to the UAC prompt.</summary>
    private const int ErrorCancelled = 1223;

    /// <summary>Starts the command line elevated: Windows shows the UAC prompt first.</summary>
    private static void StartElevated(string commandline)
    {
        var (fileName, arguments) = CommandLineParser.Split(commandline);
        Process.Start(new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            Verb = "runas",
            UseShellExecute = true
        })?.Dispose();
    }

    private static void StartCommand(string commandline)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c start \"\" {commandline}",
            WindowStyle = ProcessWindowStyle.Hidden,
            CreateNoWindow = true,
            UseShellExecute = false
        });
    }
}
