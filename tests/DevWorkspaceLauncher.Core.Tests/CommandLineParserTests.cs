namespace DevWorkspaceLauncher.Tests;

public class CommandLineParserTests
{
    [Theory]
    [InlineData("\"C:\\Program Files\\App\\app.exe\" --flag \"x y\"", "C:\\Program Files\\App\\app.exe", "--flag \"x y\"")]
    [InlineData("pwsh.exe -NoProfile -File \"C:\\s\\a.ps1\"", "pwsh.exe", "-NoProfile -File \"C:\\s\\a.ps1\"")]
    [InlineData("  notepad.exe  ", "notepad.exe", "")]
    [InlineData("\"C:\\app.exe\"", "C:\\app.exe", "")]
    public void Splits_program_from_arguments(string commandline, string fileName, string arguments)
    {
        Assert.Equal((fileName, arguments), CommandLineParser.Split(commandline));
    }

    [Theory]
    [InlineData("pwsh.exe -File x.ps1", true)]
    [InlineData("\"C:\\Program Files\\PowerShell\\7\\pwsh.exe\" -File x.ps1", true)]
    [InlineData("powershell -File x.ps1", true)]
    [InlineData("cmd /c x.bat", true)]
    [InlineData("\"C:\\Program Files\\App\\app.exe\"", false)]
    public void Knows_script_hosts(string commandline, bool expected)
    {
        Assert.Equal(expected, CommandLineParser.IsScriptHost(commandline));
    }

    [Fact]
    public void A_script_is_never_running()
    {
        var app = new ApplicationAction { Name = "Routes", Commandline = "pwsh.exe -File C:\\routes.ps1" };

        Assert.False(app.IsTracked);
        Assert.False(AppController.IsRunning(app));
    }
}
