namespace DevWorkspaceLauncher.Tests;

public class ActivityLogTests
{
    private static readonly DateTime Noon = new(2026, 12, 5, 12, 0, 0);

    [Theory]
    [InlineData("Failed to save configuration: denied.", true)]
    [InlineData("Could not connect to 'rds01': timeout.", true)]
    [InlineData("Error: boom", true)]
    [InlineData("Network status not read: busy", false)]
    public void Problems_are_worded_as_failures(string message, bool problem) =>
        Assert.Equal(problem, new LogEntry(Noon, LogCategory.General, message).IsProblem);

    [Fact]
    public void Filter_by_type_and_by_problems()
    {
        var network = new LogEntry(Noon, LogCategory.Network, "Host check rds01 is reachable.");
        var failed = new LogEntry(Noon, LogCategory.Rdp, "Could not connect to 'rds01'.");

        Assert.True(LogFilter.All.Includes(network));
        Assert.True(new LogFilter(LogCategory.Network).Includes(network));
        Assert.False(new LogFilter(LogCategory.Network).Includes(failed));
        Assert.True(new LogFilter(ProblemsOnly: true).Includes(failed));
        Assert.False(new LogFilter(ProblemsOnly: true).Includes(network));
    }

    [Fact]
    public void Filter_choices_offer_all_problems_and_every_type()
    {
        var labels = LogFilter.Choices.Select(choice => choice.Label).ToList();

        Assert.Equal(["All types", "Problems"], labels.Take(2));
        Assert.Contains("RDP", labels);
        Assert.Contains("SSH", labels);
        Assert.Equal(Enum.GetValues<LogCategory>().Length + 2, labels.Count);
    }

    [Fact]
    public void Export_has_a_header_and_dated_tab_separated_lines()
    {
        var text = LogExport.ToText([new LogEntry(Noon, LogCategory.Ssh, "Saved config.")]);

        Assert.Equal($"Time\tType\tMessage{Environment.NewLine}2026-12-05 12:00:00\tSSH\tSaved config.{Environment.NewLine}", text);
    }

    [Fact]
    public void Shown_text_has_time_and_type() =>
        Assert.Equal("12:00:00  Network        Host check up.", new LogEntry(Noon, LogCategory.Network, "Host check up.").Text);
}
