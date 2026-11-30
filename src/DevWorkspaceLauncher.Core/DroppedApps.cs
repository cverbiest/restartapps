namespace DevWorkspaceLauncher;

/// <summary>Turns executables, shortcuts and PowerShell scripts dropped on the window into application actions.</summary>
public static class DroppedApps
{
    /// <summary>
    /// The command line that runs a PowerShell script: with PowerShell 7 (<c>pwsh</c>) when it is
    /// installed, else Windows PowerShell; no profile, and not blocked by the execution policy.
    /// </summary>
    public static string ScriptCommandline(string path, bool pwshInstalled) =>
        $"{(pwshInstalled ? "pwsh.exe" : "powershell.exe")} -NoProfile -ExecutionPolicy Bypass -File \"{path}\"";

    /// <summary>Whether <c>pwsh.exe</c> is on the PATH.</summary>
    public static bool IsPwshInstalled() =>
        (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Any(folder =>
            {
                try
                {
                    return File.Exists(Path.Combine(Environment.ExpandEnvironmentVariables(folder), "pwsh.exe"));
                }
                catch (ArgumentException)
                {
                    return false;
                }
            });

    /// <summary>
    /// Appends an entry per dropped file to <paramref name="config"/>, skipping folders, missing files and
    /// names already present. Returns the added entries; the caller saves.
    /// </summary>
    public static List<ApplicationAction> Add(ConfigurationFile config, IEnumerable<string> paths, Action<string> log)
    {
        var added = new List<ApplicationAction>();

        foreach (var path in paths)
        {
            var app = CreateEntry(path, log);
            if (app is null)
            {
                continue;
            }

            var isDuplicate = config.Actions.Concat(added).Any(existing =>
                string.Equals(existing.Name, app.Name, StringComparison.OrdinalIgnoreCase));
            if (isDuplicate)
            {
                log($"{app.Name} is already in the configuration.");
                continue;
            }

            added.Add(app);
            log($"Added {app.Name}: {app.Commandline}");
        }

        config.Actions.AddRange(added);
        return added;
    }

    private static ApplicationAction? CreateEntry(string path, Action<string> log)
    {
        if (Directory.Exists(path))
        {
            log($"Ignoring folder: {path}");
            return null;
        }

        if (!File.Exists(path))
        {
            log($"Ignoring missing file: {path}");
            return null;
        }

        var name = Path.GetFileNameWithoutExtension(path);
        var commandline = $"\"{path}\"";

        if (string.Equals(Path.GetExtension(path), ".ps1", StringComparison.OrdinalIgnoreCase))
        {
            // A script runs and ends; there is nothing to stop, and pwsh's process is any other script's too.
            return new ApplicationAction
            {
                Name = name,
                Commandline = ScriptCommandline(path, IsPwshInstalled()),
                Kill = false,
                Restart = true,
                StopMethod = StopMethod.None
            };
        }

        if (string.Equals(Path.GetExtension(path), ".lnk", StringComparison.OrdinalIgnoreCase))
        {
            var (target, arguments) = ShortcutResolver.Resolve(path);
            if (string.IsNullOrWhiteSpace(target))
            {
                log($"Could not resolve shortcut {Path.GetFileName(path)}; using the shortcut itself.");
            }
            else
            {
                commandline = string.IsNullOrWhiteSpace(arguments)
                    ? $"\"{target}\""
                    : $"\"{target}\" {arguments.Trim()}";
            }
        }

        return new ApplicationAction
        {
            Name = name,
            Commandline = commandline,
            Kill = true,
            Restart = true
        };
    }
}
