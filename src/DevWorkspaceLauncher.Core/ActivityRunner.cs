namespace DevWorkspaceLauncher;

/// <summary>Runs an activity: plans it against what is running now, then carries the plan out.</summary>
public static class ActivityRunner
{
    /// <param name="connectRdp">
    /// Connects one RDP session, for a caller that shows the connection's progress itself. Without it the
    /// session is launched here and a failure is only logged.
    /// </param>
    public static async Task RunAsync(Activity activity, ConfigurationFile config, Action<string> log, Action<RdpSession>? connectRdp = null)
    {
        log($"Running activity '{activity.Name}'...");

        try
        {
            var plan = ActivityPlanner.Plan(activity, config, AppController.IsRunning, SshAliases(activity, log));
            foreach (var note in plan.Notes)
            {
                log(note);
            }

            foreach (var step in plan.Steps.Where(step => step.Kind is not (ActivityStepKind.OpenWorkspace or ActivityStepKind.ConnectRdp or ActivityStepKind.ConnectSsh or ActivityStepKind.RunBuiltIn)))
            {
                switch (step.Kind)
                {
                    case ActivityStepKind.StopApp:
                        await AppController.StopAsync(step.App!, log);
                        break;

                    case ActivityStepKind.CloseWorkspace:
                        await WorkspaceController.CloseAsync(step.Name, step.WindowTitle, log);
                        break;

                    case ActivityStepKind.Wait:
                        await Task.Delay(TimeSpan.FromSeconds(1));
                        break;

                    case ActivityStepKind.StartApp:
                        AppController.Start(step.App!, log);
                        break;
                }
            }

            // Opens come after the app steps, and go together so VS Code gets its pause between windows.
            var opens = plan.Steps
                .Where(step => step.Kind == ActivityStepKind.OpenWorkspace)
                .Select(step => (step.Uri!, step.Name))
                .ToList();
            if (opens.Count > 0)
            {
                await WorkspaceController.OpenAsync(opens, config.VsCodeExecutable, log);
            }

            // The connection's clean-up (temporary .rdp file and credential) runs on after the activity.
            foreach (var step in plan.Steps.Where(step => step.Kind == ActivityStepKind.ConnectRdp))
            {
                if (connectRdp is not null)
                {
                    connectRdp(step.RdpSession!);
                    continue;
                }

                try
                {
                    RdpLauncher.Launch(RdpResolver.Resolve(config, step.RdpSession), step.Name, log);
                }
                catch (Exception ex)
                {
                    log($"Could not connect to '{step.Name}': {ex.Message}");
                }
            }

            var sshSteps = plan.Steps.Where(step => step.Kind == ActivityStepKind.ConnectSsh).ToList();
            var sshHosts = sshSteps.Count > 0 ? SshHostEntries(log) : [];
            foreach (var step in sshSteps)
            {
                var own = sshHosts.FirstOrDefault(host => string.Equals(host.Alias, step.Name, StringComparison.OrdinalIgnoreCase))?.ProxyJump;
                await SshLauncher.ConnectAsync(step.Name, config.SshClient, log, NetworkRequirements.SshJumpFor(config, step.Name, own));
            }

            foreach (var step in plan.Steps.Where(step => step.Kind == ActivityStepKind.RunBuiltIn))
            {
                BuiltInActionRunner.Run(step.BuiltIn!, log);
            }

            log($"Activity '{activity.Name}' complete.");
        }
        catch (Exception ex)
        {
            log($"Error: {ex.Message}");
        }
    }

    /// <summary>The hosts in ~/.ssh/config, for their own ProxyJump; none when it cannot be read.</summary>
    private static IReadOnlyList<SshHostEntry> SshHostEntries(Action<string> log)
    {
        try
        {
            return SshConfigStore.Load().Document.Hosts;
        }
        catch (Exception ex)
        {
            log($"Could not read {SshConfigStore.FilePath}: {ex.Message}");
            return [];
        }
    }

    /// <summary>The aliases in ~/.ssh/config, read only when the activity connects to SSH hosts.</summary>
    private static IReadOnlyCollection<string>? SshAliases(Activity activity, Action<string> log)
    {
        if (activity.SshHosts.Count == 0)
        {
            return null;
        }

        try
        {
            return SshConfigStore.Load().Document.Hosts.Select(host => host.Alias).ToList();
        }
        catch (Exception ex)
        {
            log($"Could not read {SshConfigStore.FilePath}: {ex.Message}");
            return [];
        }
    }
}
