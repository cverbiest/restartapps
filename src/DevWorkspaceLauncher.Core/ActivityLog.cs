using System.Globalization;
using System.Text;

namespace DevWorkspaceLauncher;

/// <summary>What an activity log entry is about, for the log's type filter.</summary>
public enum LogCategory
{
    General,
    Network,
    Actions,
    Activities,
    Workspaces,
    Rdp,
    Ssh,
    Configuration
}

/// <summary>One line of the activity log.</summary>
public sealed record LogEntry(DateTime Time, LogCategory Category, string Message)
{
    /// <summary>A failure: worded "Failed", "Error" or "Could not". The tray warns about these.</summary>
    public bool IsProblem => IsProblemMessage(Message);

    public string CategoryText => CategoryName(Category);

    /// <summary>As the log page shows it: time, type, message.</summary>
    public string Text => $"{Time:HH:mm:ss}  {CategoryText,-13}  {Message}";

    /// <summary>As an export writes it: with the date, tab-separated.</summary>
    public string ExportText => $"{Time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}\t{CategoryText}\t{Message}";

    public override string ToString() => Text;

    public static bool IsProblemMessage(string message) =>
        message.StartsWith("Failed", StringComparison.Ordinal)
        || message.StartsWith("Error", StringComparison.Ordinal)
        || message.StartsWith("Could not", StringComparison.Ordinal);

    public static string CategoryName(LogCategory category) => category switch
    {
        LogCategory.Rdp => "RDP",
        LogCategory.Ssh => "SSH",
        _ => category.ToString()
    };
}

/// <summary>The log page's type filter: every entry, one category, or only the problems.</summary>
public sealed record LogFilter(LogCategory? Category = null, bool ProblemsOnly = false)
{
    public static readonly LogFilter All = new();

    public bool Includes(LogEntry entry) =>
        (Category is null || entry.Category == Category) && (!ProblemsOnly || entry.IsProblem);

    /// <summary>The choices the filter offers, in order, with their labels.</summary>
    public static IReadOnlyList<(string Label, LogFilter Filter)> Choices { get; } =
    [
        ("All types", All),
        ("Problems", new LogFilter(ProblemsOnly: true)),
        .. Enum.GetValues<LogCategory>().Select(category => (LogEntry.CategoryName(category), new LogFilter(category)))
    ];
}

public static class LogExport
{
    /// <summary>The entries as a text file: a header line, then one tab-separated line per entry.</summary>
    public static string ToText(IEnumerable<LogEntry> entries)
    {
        var text = new StringBuilder("Time\tType\tMessage").AppendLine();
        foreach (var entry in entries)
        {
            text.AppendLine(entry.ExportText);
        }

        return text.ToString();
    }

    /// <summary>The file name an export suggests, such as <c>activity-log-2026-12-05-1430</c>.</summary>
    public static string SuggestedName(DateTime now) =>
        $"activity-log-{now.ToString("yyyy-MM-dd-HHmm", CultureInfo.InvariantCulture)}";
}
