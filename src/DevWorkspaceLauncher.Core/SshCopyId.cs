using System.Diagnostics;
using System.Text.RegularExpressions;

namespace DevWorkspaceLauncher;

/// <summary>
/// What <c>ssh-copy-id</c> does, which Windows' OpenSSH lacks: adds your public key to the host's
/// <c>~/.ssh/authorized_keys</c>, so ssh stops asking for the password. ssh asks for it once, in a
/// console window that stays open when something fails. The host needs a POSIX shell (Linux, macOS).
/// </summary>
public static partial class SshCopyId
{
    /// <summary>The keys ssh tries when a host names none, in ssh's order.</summary>
    private static readonly string[] DefaultKeys = ["id_ed25519", "id_ecdsa", "id_rsa"];

    /// <summary>
    /// The public key to send: the host's identity file plus ".pub", else the first of ssh's default
    /// keys in <c>~/.ssh</c>. Null when there is none.
    /// </summary>
    public static string? FindPublicKey(string? identityFile, string home, Func<string, bool> exists)
    {
        if (!string.IsNullOrWhiteSpace(identityFile))
        {
            var path = ExpandHome(identityFile.Trim(), home);
            if (!path.EndsWith(".pub", StringComparison.OrdinalIgnoreCase))
            {
                path += ".pub";
            }

            return exists(path) ? path : null;
        }

        return DefaultKeys.Select(key => Path.Combine(home, ".ssh", key + ".pub")).FirstOrDefault(exists);
    }

    /// <summary>
    /// The key line from a .pub file, as "type base64 comment", with only harmless characters in the
    /// comment so it can be quoted on the remote command line. Null when the file holds no public key.
    /// </summary>
    public static string? ReadPublicKey(string text)
    {
        var line = text.Split('\n').Select(part => part.Trim()).FirstOrDefault(part => part.Length > 0 && !part.StartsWith('#'));
        if (line is null)
        {
            return null;
        }

        var parts = line.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2 || !KeyType().IsMatch(parts[0]) || !Base64().IsMatch(parts[1]))
        {
            return null;
        }

        var comment = parts.Length == 3 ? UnsafeInComment().Replace(parts[2], string.Empty) : string.Empty;
        return comment.Length > 0 ? $"{parts[0]} {parts[1]} {comment}" : $"{parts[0]} {parts[1]}";
    }

    /// <summary>
    /// The shell command run on the host: adds the key unless it is there already, with the
    /// permissions sshd insists on, and without gluing it onto a last line that has no line break.
    /// Uses no double quotes, so it can sit inside one on the Windows command line.
    /// </summary>
    public static string RemoteCommand(string key) =>
        "umask 077; mkdir -p ~/.ssh && touch ~/.ssh/authorized_keys && " +
        $"if grep -qxF '{key}' ~/.ssh/authorized_keys; then echo 'The key was already there.'; " +
        "else (tail -c1 ~/.ssh/authorized_keys | grep -q . && echo >> ~/.ssh/authorized_keys); " +
        $"echo '{key}' >> ~/.ssh/authorized_keys && echo 'Key added.'; fi";

    /// <summary>The cmd.exe arguments: ssh in its own console, which pauses when ssh fails.</summary>
    public static string ConsoleArguments(string alias, string key) =>
        $"/c title Copy SSH key to {alias} & ssh.exe {alias} \"{RemoteCommand(key)}\" " +
        "& if errorlevel 1 (echo. & echo Copying the key failed. & pause & exit 1)";

    /// <summary>Copies the key file to the host; true when ssh succeeded.</summary>
    public static async Task<bool> RunAsync(string alias, string publicKeyPath, Action<string> log)
    {
        if (!SshConfigDocument.IsValidAlias(alias))
        {
            log($"Could not copy the key: '{alias}' is not an SSH host alias.");
            return false;
        }

        try
        {
            if (ReadPublicKey(await File.ReadAllTextAsync(publicKeyPath)) is not { } key)
            {
                log($"Could not copy the key to {alias}: {publicKeyPath} holds no public key.");
                return false;
            }

            log($"Copying {publicKeyPath} to {alias}; ssh asks for the password in a console window...");
            using var process = Process.Start(new ProcessStartInfo("cmd.exe", ConsoleArguments(alias, key))
            {
                UseShellExecute = false,
                CreateNoWindow = false
            })!;
            await process.WaitForExitAsync();
            log(process.ExitCode == 0
                ? $"Copied your public key to {alias}: ssh no longer asks for its password."
                : $"Could not copy the key to {alias} (ssh exit code {process.ExitCode}).");
            return process.ExitCode == 0;
        }
        catch (Exception ex)
        {
            log($"Could not copy the key to {alias}: {ex.Message}");
            return false;
        }
    }

    private static string ExpandHome(string path, string home) =>
        path == "~" ? home
        : path.StartsWith("~/", StringComparison.Ordinal) || path.StartsWith("~\\", StringComparison.Ordinal)
            ? Path.Combine(home, path[2..])
            : path;

    [GeneratedRegex(@"^(ssh-[a-z0-9-]+|ecdsa-sha2-[a-z0-9-]+|sk-[a-z0-9@.-]+)$")]
    private static partial Regex KeyType();

    [GeneratedRegex(@"^[A-Za-z0-9+/]+={0,2}$")]
    private static partial Regex Base64();

    [GeneratedRegex(@"[^A-Za-z0-9@._+\- ]")]
    private static partial Regex UnsafeInComment();
}
