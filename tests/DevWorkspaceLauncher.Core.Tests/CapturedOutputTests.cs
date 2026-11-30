using System.Diagnostics;

namespace DevWorkspaceLauncher.Tests;

public class CapturedOutputTests : IDisposable
{
    private readonly string _temp = Directory.CreateTempSubdirectory("dwl-output-").FullName;

    public void Dispose() => Directory.Delete(_temp, recursive: true);

    [Fact]
    public void Tail_returns_complete_lines_and_keeps_a_partial_one_until_the_end()
    {
        var path = Path.Combine(_temp, "out.log");
        File.WriteAllText(path, "one\r\ntw");
        var tail = new OutputTail(path);

        Assert.Equal(["one"], tail.ReadNew());

        File.AppendAllText(path, "o\r\nthree");
        Assert.Equal(["two"], tail.ReadNew());
        Assert.Empty(tail.ReadNew());
        Assert.Equal(["three"], tail.ReadNew(final: true));
    }

    [Fact]
    public void Tail_of_a_missing_file_is_empty()
    {
        Assert.Empty(new OutputTail(Path.Combine(_temp, "none.log")).ReadNew(final: true));
    }

    [Fact]
    public async Task Wrapper_copies_output_and_errors_and_writes_the_exit_code()
    {
        // A folder with a space and a quote, as a script path may have.
        var folder = Directory.CreateDirectory(Path.Combine(_temp, "it's here")).FullName;
        var script = Path.Combine(folder, "say.cmd");
        File.WriteAllText(script, "@echo hello %1\r\n@echo oops 1>&2\r\n@exit /b 3\r\n");
        var output = Path.Combine(folder, "out.log");
        var exitCode = Path.Combine(folder, "out.exit");
        var wrapper = Path.Combine(folder, "wrapper.ps1");
        File.WriteAllText(output, string.Empty);
        File.WriteAllText(wrapper, CapturedOutput.WrapperScript($"\"{script}\" world", output, exitCode));

        using var process = Process.Start(new ProcessStartInfo("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -File \"{wrapper}\"")
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            CreateNoWindow = true
        })!;
        var console = await process.StandardOutput.ReadToEndAsync();
        await process.WaitForExitAsync();

        Assert.Equal(["hello world", "oops "], File.ReadAllLines(output));
        Assert.Contains("hello world", console);
        Assert.Equal("3", File.ReadAllText(exitCode));
        Assert.Equal(3, process.ExitCode);
    }
}
