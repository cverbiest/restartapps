namespace DevWorkspaceLauncher;

/// <summary>The name offered for a duplicate: the original's, marked as a copy, not yet taken.</summary>
public static class DuplicateNames
{
    /// <summary>"name (copy)", then "name (copy 2)" and so on.</summary>
    public static string ForName(string name, IEnumerable<string> taken) =>
        First(taken, $"{name} (copy)", number => $"{name} (copy {number})");

    /// <summary>"alias-copy", then "alias-copy2" and so on: an SSH alias is one word.</summary>
    public static string ForAlias(string alias, IEnumerable<string> taken) =>
        First(taken, $"{alias}-copy", number => $"{alias}-copy{number}");

    private static string First(IEnumerable<string> taken, string first, Func<int, string> numbered)
    {
        var names = taken.ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (!names.Contains(first))
        {
            return first;
        }

        var number = 2;
        while (names.Contains(numbered(number)))
        {
            number++;
        }

        return numbered(number);
    }
}
