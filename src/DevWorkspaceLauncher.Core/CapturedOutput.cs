using System.Diagnostics;
using System.Text;

namespace DevWorkspaceLauncher;

/// <summary>Where an application's output goes; see <see cref="ApplicationAction.Output"/>.</summary>
public enum OutputCapture
{
    /// <summary>Not captured: it stays in the program's own window, if it has one.</summary>
    None,

    /// <summary>Each line also goes to the activity log.</summary>
    Log,

    /// <summary>Shown live in a window of its own, which stays open after the program ends.</summary>
    Window
}

public sealed class OutputCaptureConverter() : CaseInsensitiveEnumConverter<OutputCapture>("Output");

/// <summary>One run whose output is captured: the files the wrapper writes, which the launcher reads.</summary>
public sealed record CapturedRun(ApplicationAction App, string OutputPath, string ExitCodePath, string WrapperPath);

/// <summary>
/// Runs an application with its output captured. The launcher cannot read the pipes of an elevated
/// process, so the command runs inside a small PowerShell wrapper that copies every line to its console
/// window (the program keeps a console, so it can still ask for a key) and to a file. The launcher reads
/// that file as it grows (<see cref="OutputTail"/>); the wrapper writes the exit code to a second file
/// when the program ends. Works the same elevated or not.
/// </summary>
public static class CapturedOutput
{
    /// <summary>Raised when a captured run has started, for the front end to show its output.</summary>
    public static event Action<CapturedRun>? Started;

    public static string Folder => Path.Combine(Path.GetTempPath(), AppIdentity.CodeName, "output");

    /// <summary>Starts the application inside the wrapper and returns the wrapper's process; the caller disposes it.</summary>
    public static Process? Start(ApplicationAction app)
    {
        Directory.CreateDirectory(Folder);
        var stem = Path.Combine(Folder, $"{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}");
        var run = new CapturedRun(app, stem + ".log", stem + ".exit", stem + ".ps1");
        File.WriteAllText(run.OutputPath, string.Empty);
        File.WriteAllText(run.WrapperPath, WrapperScript(app.ExpandedCommandline, run.OutputPath, run.ExitCodePath), Encoding.UTF8);

        var process = Process.Start(new ProcessStartInfo
        {
            // Windows PowerShell is always there; the program it runs can be anything, pwsh included.
            FileName = "powershell.exe",
            Arguments = $"-NoProfile -ExecutionPolicy Bypass -File \"{run.WrapperPath}\"",
            Verb = app.RunAsAdministrator ? "runas" : string.Empty,
            UseShellExecute = true
        });

        Started?.Invoke(run);
        return process;
    }

    /// <summary>
    /// The wrapper: runs <paramref name="commandline"/> through <c>cmd /c</c> exactly as written, with its
    /// error output merged in, and copies each line to the console and to <paramref name="outputPath"/>.
    /// </summary>
    public static string WrapperScript(string commandline, string outputPath, string exitCodePath)
    {
        static string Quote(string text) => "'" + text.Replace("'", "''") + "'";

        return $$"""
            $output = {{Quote(outputPath)}}
            $exitCode = {{Quote(exitCodePath)}}
            $start = [System.Diagnostics.ProcessStartInfo]::new('cmd.exe', '/d /s /c "' + {{Quote(commandline)}} + ' 2>&1"')
            $start.UseShellExecute = $false
            $start.RedirectStandardOutput = $true
            $code = 1
            try {
                $process = [System.Diagnostics.Process]::Start($start)
                while ($null -ne ($line = $process.StandardOutput.ReadLine())) {
                    [Console]::WriteLine($line)
                    [System.IO.File]::AppendAllText($output, $line + [Environment]::NewLine)
                }
                $process.WaitForExit()
                $code = $process.ExitCode
            }
            catch {
                [System.IO.File]::AppendAllText($output, "Could not run the command: $_" + [Environment]::NewLine)
            }
            [System.IO.File]::WriteAllText($exitCode, [string]$code)
            exit $code
            """;
    }

    /// <summary>The exit code once the program has ended; null while it runs (or when the wrapper never got that far).</summary>
    public static int? ExitCode(CapturedRun run)
    {
        try
        {
            return File.Exists(run.ExitCodePath) && int.TryParse(File.ReadAllText(run.ExitCodePath).Trim(), out var code) ? code : null;
        }
        catch (IOException)
        {
            return null;
        }
    }

    /// <summary>Deletes the run's files; what cannot be deleted now is left for the temp folder's own clean-up.</summary>
    public static void Delete(CapturedRun run)
    {
        foreach (var path in new[] { run.OutputPath, run.ExitCodePath, run.WrapperPath })
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }
    }
}

/// <summary>Reads the lines added to a file since the last read; a line still being written waits for its end.</summary>
public sealed class OutputTail(string path)
{
    private long _position;
    private readonly StringBuilder _partial = new();

    /// <summary>
    /// The complete lines added since the last call. With <paramref name="final"/>, also the last line
    /// when it has no line break.
    /// </summary>
    public IReadOnlyList<string> ReadNew(bool final = false)
    {
        var lines = new List<string>();
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            if (stream.Length > _position)
            {
                stream.Position = _position;
                using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
                _partial.Append(reader.ReadToEnd());
                _position = stream.Length;
            }
        }
        catch (IOException)
        {
            // Being written this very moment; the next read gets it.
        }

        var text = _partial.ToString();
        var end = text.LastIndexOf('\n');
        if (end >= 0)
        {
            lines.AddRange(text[..end].Split('\n').Select(line => line.TrimEnd('\r')));
            _partial.Remove(0, end + 1);
        }

        if (final && _partial.Length > 0)
        {
            lines.Add(_partial.ToString().TrimEnd('\r'));
            _partial.Clear();
        }

        return lines;
    }
}
