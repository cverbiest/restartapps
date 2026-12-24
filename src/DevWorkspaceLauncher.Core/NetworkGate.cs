namespace DevWorkspaceLauncher;

/// <summary>
/// Asks what to do about a network that is not there: its id, and the items that need it. True to go ahead.
/// </summary>
public delegate Task<bool> AskAboutNetwork(string networkId, IReadOnlyList<string> items);

/// <summary>
/// Checks the networks that what is about to be launched needs, and has the app ask about each one that
/// is not there, once per network. How it asks, and whether it offers to connect, is the app's.
/// </summary>
public static class NetworkGate
{
    /// <summary>True to go ahead with the launch, false when the user cancelled.</summary>
    public static Task<bool> CheckAsync(ConfigurationFile config, IReadOnlyList<NetworkNeed> needs, AskAboutNetwork ask, Action<string> log) =>
        CheckAsync(config, needs, ask, log, id => NetworkRequirements.IsAvailableAsync(config, id));

    internal static async Task<bool> CheckAsync(ConfigurationFile config, IReadOnlyList<NetworkNeed> needs, AskAboutNetwork ask, Action<string> log,
        Func<string, Task<bool>> isAvailable)
    {
        foreach (var network in needs.GroupBy(need => need.NetworkId, StringComparer.OrdinalIgnoreCase))
        {
            if (await isAvailable(network.Key))
            {
                continue;
            }

            var items = network.Select(need => need.Item).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (!await ask(network.Key, items))
            {
                log($"Cancelled {string.Join(", ", items)}: {NetworkRequirements.NameOf(config, network.Key)} is not available.");
                return false;
            }
        }

        return true;
    }
}
