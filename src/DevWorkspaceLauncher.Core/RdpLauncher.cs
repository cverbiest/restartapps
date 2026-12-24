using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DevWorkspaceLauncher;

/// <summary>A credential read from Windows Credential Manager.</summary>
public sealed record StoredCredential(string? UserName, string Password);

/// <summary>Reads, writes and removes Windows Credential Manager entries.</summary>
public static class CredentialStore
{
    private const int CRED_TYPE_GENERIC = 1;
    private const int CRED_TYPE_DOMAIN_PASSWORD = 2;
    private const int CRED_PERSIST_SESSION = 1;
    private const int ERROR_NOT_FOUND = 1168;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct Credential
    {
        public int Flags;
        public int Type;
        public string TargetName;
        public string? Comment;
        public long LastWritten;
        public int CredentialBlobSize;
        public IntPtr CredentialBlob;
        public int Persist;
        public int AttributeCount;
        public IntPtr Attributes;
        public string? TargetAlias;
        public string? UserName;
    }

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CredReadW")]
    private static extern bool CredRead(string target, int type, int flags, out IntPtr credential);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CredWriteW")]
    private static extern bool CredWrite(ref Credential credential, int flags);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CredDeleteW")]
    private static extern bool CredDelete(string target, int type, int flags);

    [DllImport("advapi32.dll")]
    private static extern void CredFree(IntPtr buffer);

    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CredEnumerateW")]
    private static extern bool CredEnumerate(string? filter, int flags, out int count, out IntPtr credentials);

    /// <summary>The name prefix of the generic credentials the RDP session editor offers.</summary>
    public const string SessionCredentialPrefix = "DevLauncher_";

    /// <summary>
    /// The generic credentials whose name starts with <paramref name="prefix"/>, with their usernames,
    /// sorted by name. Passwords are not read.
    /// </summary>
    public static IReadOnlyList<(string Name, string? UserName)> ListGeneric(string prefix)
    {
        if (!CredEnumerate(prefix + "*", 0, out var count, out var array))
        {
            var error = Marshal.GetLastWin32Error();
            return error == ERROR_NOT_FOUND ? [] : throw new System.ComponentModel.Win32Exception(error);
        }

        try
        {
            var found = new List<(string Name, string? UserName)>();
            for (var i = 0; i < count; i++)
            {
                var credential = Marshal.PtrToStructure<Credential>(Marshal.ReadIntPtr(array, i * IntPtr.Size));
                if (credential.Type == CRED_TYPE_GENERIC)
                {
                    found.Add((credential.TargetName, credential.UserName));
                }
            }

            return found.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }
        finally
        {
            CredFree(array);
        }
    }

    /// <summary>The generic credential named <paramref name="target"/>, or null when there is none.</summary>
    public static StoredCredential? ReadGeneric(string target)
    {
        if (!CredRead(target, CRED_TYPE_GENERIC, 0, out var pointer))
        {
            var error = Marshal.GetLastWin32Error();
            return error == ERROR_NOT_FOUND
                ? null
                : throw new System.ComponentModel.Win32Exception(error);
        }

        try
        {
            var credential = Marshal.PtrToStructure<Credential>(pointer);
            var password = credential.CredentialBlobSize == 0
                ? string.Empty
                : Marshal.PtrToStringUni(credential.CredentialBlob, credential.CredentialBlobSize / 2);
            return new StoredCredential(credential.UserName, password);
        }
        finally
        {
            CredFree(pointer);
        }
    }

    /// <summary>
    /// Whether any credential - generic or the domain kind mstsc's "Remember me" saves - exists for
    /// <paramref name="target"/>. Only its existence is checked; nothing in it is read.
    /// </summary>
    public static bool Exists(string target)
    {
        foreach (var type in new[] { CRED_TYPE_GENERIC, CRED_TYPE_DOMAIN_PASSWORD })
        {
            if (CredRead(target, type, 0, out var pointer))
            {
                CredFree(pointer);
                return true;
            }
        }

        return false;
    }

    /// <summary>Writes a generic credential that lasts at most until logoff.</summary>
    public static void WriteGenericForSession(string target, string userName, string password)
    {
        var blob = Marshal.StringToCoTaskMemUni(password);
        try
        {
            var credential = new Credential
            {
                Type = CRED_TYPE_GENERIC,
                TargetName = target,
                UserName = userName,
                CredentialBlob = blob,
                CredentialBlobSize = password.Length * 2,
                Persist = CRED_PERSIST_SESSION
            };

            if (!CredWrite(ref credential, 0))
            {
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            }
        }
        finally
        {
            Marshal.ZeroFreeCoTaskMemUnicode(blob);
        }
    }

    public static void DeleteGeneric(string target) => CredDelete(target, CRED_TYPE_GENERIC, 0);

    /// <summary>Opens Windows Credential Manager, where the credentials sessions refer to are kept.</summary>
    public static void OpenManager(Action<string> log)
    {
        try
        {
            Process.Start(new ProcessStartInfo("control.exe", "/name Microsoft.CredentialManager") { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            log($"Failed to open Credential Manager: {ex.Message}");
        }
    }
}

/// <summary>Starts mstsc for a set of resolved settings.</summary>
public static class RdpLauncher
{
    /// <summary>How long the generated <c>.rdp</c> file is kept for mstsc to read.</summary>
    private static readonly TimeSpan FileLifetime = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Launches one session. Returns the running mstsc process and a task that completes when the
    /// clean-up is done: the temporary file deleted and, when one was written, the temporary
    /// <c>TERMSRV/</c> credential removed after mstsc exits. A caller that may exit before mstsc does
    /// must await it, or the credential stays until logoff.
    /// </summary>
    /// <param name="shownHost">
    /// The computer as the title shows it, when <see cref="RdpSettings.Host"/> is not it: through an SSH
    /// tunnel mstsc connects to a local port.
    /// </param>
    /// <param name="via">How the computer is reached, added to the title: a network or an SSH tunnel.</param>
    public static (Process Mstsc, Task Cleanup) Launch(RdpSettings settings, string? label, Action<string> log,
        string? shownHost = null, string? via = null)
    {
        settings = Copy(settings);
        var name = label ?? settings.Host!;

        string? baseText = null;
        if (settings.RdpFile is { } rdpFile)
        {
            var path = Environment.ExpandEnvironmentVariables(rdpFile);
            baseText = File.Exists(path)
                ? File.ReadAllText(path)
                : throw new RdpLaunchException(RdpExitCode.ConnectionFileNotFound, $"Connection file not found: {path}");
        }

        var termsrv = CredentialTarget(settings.Host!);
        StoredCredential? credential = null;
        if (settings.Credential is { } target)
        {
            credential = CredentialStore.ReadGeneric(target)
                ?? throw new RdpLaunchException(RdpExitCode.ProfileNotFound,
                    $"No credential '{target}' in Windows Credential Manager. Add it as a generic credential.",
                    RdpFix.OpenCredentialManager);
            settings.Username = RdpFileWriter.Username(settings, credential.UserName);
            settings.Domain = null;
        }

        var monitor = RdpLayout.PickMonitor(Displays.Monitors(), settings.Monitor);
        var geometry = RdpLayout.Compute(settings, monitor, Displays.Chrome(monitor.Dpi));
        // mstsc titles its window after the file name, so the file carries the connection's name; a
        // folder of its own keeps two sessions of the same connection apart.
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())).FullName;
        var file = Path.Combine(folder, $"{FileName(name)}.rdp");
        File.WriteAllText(file, RdpFileWriter.Build(settings, geometry, baseText));
        if (settings.SigningCertificate is { } thumbprint)
        {
            Sign(file, thumbprint, log);
        }

        var wroteCredential = false;
        if (credential is not null)
        {
            if (CredentialStore.Exists(termsrv))
            {
                log($"{termsrv} is already in Credential Manager; left alone, so mstsc logs in with that one.");
            }
            else if (settings.Username is null)
            {
                log($"Credential '{settings.Credential}' has no username; mstsc will ask for one.");
            }
            else
            {
                CredentialStore.WriteGenericForSession(termsrv, settings.Username, credential.Password);
                wroteCredential = true;
            }
        }

        Process mstsc;
        try
        {
            var arguments = settings.Admin == true ? $"\"{file}\" /admin" : $"\"{file}\"";
            mstsc = Process.Start(new ProcessStartInfo("mstsc.exe", arguments) { UseShellExecute = false })
                ?? throw new RdpLaunchException(RdpExitCode.GeneralError, "mstsc.exe did not start.");
        }
        catch
        {
            if (wroteCredential)
            {
                CredentialStore.DeleteGeneric(termsrv);
            }

            Directory.Delete(folder, recursive: true);
            throw;
        }

        log($"Connecting to {name} ({geometry.DesktopWidth}x{geometry.DesktopHeight}{(geometry.ScreenModeId == 2 ? ", full screen" : string.Empty)}).");
        var cleanup = CleanUpAsync(mstsc, folder, wroteCredential ? termsrv : null);
        if (WindowTitle(settings.Title, name, shownHost ?? settings.Host!, settings.Username, via, settings.Host) is { } title)
        {
            cleanup = Task.WhenAll(cleanup, SessionWindow.KeepTitleAsync(mstsc, title));
        }

        if (geometry.WindowZoom is { } zoom)
        {
            // The log may belong to a UI thread: report from the zoom task through the caller's context.
            var context = SynchronizationContext.Current;
            Action<string> report = context is null ? log : message => context.Post(_ => log(message), null);
            cleanup = Task.WhenAll(cleanup, SessionWindow.ZoomAsync(mstsc, zoom, geometry.Window, name, report));
        }

        return (mstsc, cleanup);
    }

    /// <summary>
    /// The credential mstsc looks for when it connects to <paramref name="address"/>: by the computer
    /// only, never the port. One saved with the port is ignored and mstsc asks for the password.
    /// </summary>
    public static string CredentialTarget(string address) => $"TERMSRV/{RdpResolver.SplitHost(address).Host}";

    /// <summary>
    /// Waits until the session is connected - mstsc keeps its session window hidden until then, showing
    /// only its progress, credential and error dialogs. Ends early when mstsc shows its error, as it does
    /// when the computer cannot be reached, or exits, as it does when the user cancels.
    /// </summary>
    public static async Task<RdpConnectOutcome> WaitForConnectionAsync(Process mstsc, CancellationToken cancellation = default)
    {
        while (!mstsc.HasExited)
        {
            if (SessionWindow.IsShown(mstsc.Id))
            {
                return RdpConnectOutcome.Connected;
            }

            if (SessionWindow.IsShowingError(mstsc.Id))
            {
                return RdpConnectOutcome.Failed;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250), cancellation).ConfigureAwait(false);
        }

        return RdpConnectOutcome.Exited;
    }

    /// <summary>Ends an mstsc that failed to connect and is still showing its error.</summary>
    public static void Dismiss(Process mstsc)
    {
        try
        {
            if (!mstsc.HasExited && !SessionWindow.IsShown(mstsc.Id))
            {
                mstsc.Kill();
            }
        }
        catch (InvalidOperationException)
        {
            // Exited meanwhile.
        }
        catch (System.ComponentModel.Win32Exception)
        {
            // Exiting already.
        }
    }

    /// <summary>
    /// The session window's title: the configured <paramref name="template"/> (with <c>%s</c> the computer
    /// as <paramref name="shownHost"/>), else mstsc's own form with <paramref name="shownHost"/> instead of
    /// the address it connects to; followed by <paramref name="via"/> in parentheses. Null leaves mstsc's
    /// title as it is: no template and nothing to add.
    /// </summary>
    public static string? WindowTitle(string? template, string name, string shownHost, string? user, string? via, string? connectedHost = null)
    {
        var suffix = via is null ? string.Empty : $" ({via})";
        if (template is not null)
        {
            return ExpandTitle(template, shownHost, user) + suffix;
        }

        if (via is null && (connectedHost is null || connectedHost == shownHost))
        {
            return null;
        }

        return $"{name} - {shownHost}{suffix} - Remote Desktop Connection";
    }

    /// <summary>
    /// Expands <c>%s</c> to the computer and <c>%u</c> to the user, then local environment variables.
    /// A <c>%s</c> or <c>%u</c> that starts a variable name, as in <c>%systemroot%</c>, is left for that.
    /// </summary>
    public static string ExpandTitle(string template, string host, string? user)
    {
        var expanded = System.Text.RegularExpressions.Regex.Replace(
            template,
            "%([su])(?![A-Za-z0-9_]*%)",
            match => match.Groups[1].Value == "s" ? host : user ?? string.Empty);
        return Environment.ExpandEnvironmentVariables(expanded);
    }

    /// <summary>
    /// Signs <paramref name="file"/> in place with rdpsign. A failure is logged, not thrown: the file
    /// still connects, with mstsc's unknown-publisher warning.
    /// </summary>
    private static void Sign(string file, string thumbprint, Action<string> log)
    {
        thumbprint = thumbprint.Replace(" ", string.Empty);
        try
        {
            using var rdpsign = Process.Start(new ProcessStartInfo("rdpsign.exe", $"/sha256 {thumbprint} \"{file}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            }) ?? throw new InvalidOperationException("rdpsign.exe did not start.");

            var output = rdpsign.StandardOutput.ReadToEndAsync();
            var error = rdpsign.StandardError.ReadToEndAsync();
            if (!rdpsign.WaitForExit(TimeSpan.FromSeconds(10)))
            {
                rdpsign.Kill();
                log("Could not sign the .rdp file: rdpsign did not finish; mstsc will warn about an unknown publisher.");
                return;
            }

            if (rdpsign.ExitCode != 0)
            {
                var message = string.Join(" ", output.Result.Trim(), error.Result.Trim()).Trim();
                log($"Could not sign the .rdp file with certificate {thumbprint}: {message}; mstsc will warn about an unknown publisher.");
            }
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            log($"Could not sign the .rdp file: {ex.Message}; mstsc will warn about an unknown publisher.");
        }
    }

    /// <summary>The connection's name as a file name: characters Windows does not allow become <c>_</c>.</summary>
    internal static string FileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safe = new string(name.Select(c => invalid.Contains(c) ? '_' : c).ToArray()).Trim().TrimEnd('.');
        return safe.Length == 0 ? "connection" : safe;
    }

    private static async Task CleanUpAsync(Process mstsc, string folder, string? termsrv)
    {
        await Task.Delay(FileLifetime).ConfigureAwait(false);
        try
        {
            Directory.Delete(folder, recursive: true);
        }
        catch (IOException)
        {
            // Still open; it is in %TEMP% and holds no secret.
        }

        if (termsrv is not null)
        {
            await mstsc.WaitForExitAsync().ConfigureAwait(false);
            CredentialStore.DeleteGeneric(termsrv);
        }
    }

    private static RdpSettings Copy(RdpSettings settings)
    {
        var copy = new RdpSettings();
        copy.Overlay(settings);
        return copy;
    }
}

/// <summary>The <c>rdp</c> command line, run without a window.</summary>
public static class RdpCommand
{
    /// <summary>
    /// Parses, resolves and launches. Returns the exit code and, on failure, the message. Waits for the
    /// clean-up, so the temporary file and credential are gone before the process exits - with a
    /// credential, that means until mstsc exits, whether or not <c>/wait</c> was given.
    /// </summary>
    public static async Task<(int ExitCode, string? Message)> RunAsync(IReadOnlyList<string> args, Func<ConfigurationFile> loadConfig, Action<string> log)
    {
        try
        {
            var commandLine = RdpCommandLine.Parse(args);
            var settings = RdpResolver.Resolve(loadConfig(), commandLine);
            var (mstsc, cleanup) = RdpLauncher.Launch(settings, commandLine.SessionName, log);
            await cleanup;
            if (commandLine.Wait)
            {
                await mstsc.WaitForExitAsync();
            }

            return (RdpExitCode.Ok, null);
        }
        catch (RdpLaunchException ex)
        {
            return (ex.ExitCode, ex.Message);
        }
        catch (Exception ex)
        {
            return (RdpExitCode.GeneralError, ex.Message);
        }
    }

    /// <summary>Whether <c>/batch</c> is among the arguments, so a failure is reported only by exit code.</summary>
    public static bool IsBatch(IEnumerable<string> args) =>
        args.Any(arg => string.Equals(arg, "/batch", StringComparison.OrdinalIgnoreCase));
}

/// <summary>How waiting for an mstsc connection ended.</summary>
public enum RdpConnectOutcome
{
    /// <summary>The session window is shown.</summary>
    Connected,

    /// <summary>mstsc shows its error and waits for the user to dismiss it.</summary>
    Failed,

    /// <summary>mstsc exited without connecting.</summary>
    Exited
}

/// <summary>The main window of an mstsc process.</summary>
internal static class SessionWindow
{
    /// <summary>The window class of mstsc's session window, whether connecting, windowed or full screen.</summary>
    private const string ShellClass = "TscShellContainerClass";

    private const string DialogClass = "#32770";

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool EnumChildWindows(IntPtr parent, EnumWindowsProc callback, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern int GetWindowThreadProcessId(IntPtr hWnd, out int processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder name, int maxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder text, int maxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool SetWindowText(IntPtr hWnd, string text);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    /// <summary>Whether the session window is visible, which it is once the connection is made.</summary>
    public static bool IsShown(int processId) => Find(processId, ShellClass).Any(IsWindowVisible);

    /// <summary>
    /// Whether mstsc shows its connection error: a task dialog with a single button, OK. Its progress
    /// dialog is a classic dialog with a Cancel button, and its warnings ask a question with two or more.
    /// </summary>
    public static bool IsShowingError(int processId) =>
        Find(processId, DialogClass).Any(dialog =>
        {
            if (!IsWindowVisible(dialog))
            {
                return false;
            }

            var taskDialog = false;
            var buttons = 0;
            EnumChildWindows(dialog, (child, _) =>
            {
                var name = ClassName(child);
                taskDialog |= name == "DirectUIHWND";
                if (name == "Button" && IsWindowVisible(child))
                {
                    buttons++;
                }

                return true;
            }, IntPtr.Zero);

            return taskDialog && buttons == 1;
        });

    /// <summary>
    /// Sets the session window's title, and sets it again whenever mstsc changes it back - it does on
    /// connecting and reconnecting - until mstsc exits.
    /// </summary>
    public static async Task KeepTitleAsync(Process mstsc, string title)
    {
        while (!mstsc.HasExited)
        {
            foreach (var window in Find(mstsc.Id, ShellClass))
            {
                var current = new System.Text.StringBuilder(512);
                GetWindowText(window, current, current.Capacity);
                if (current.ToString() != title)
                {
                    SetWindowText(window, title);
                }
            }

            await Task.Delay(TimeSpan.FromSeconds(1)).ConfigureAwait(false);
        }
    }

    private const int WM_SYSCOMMAND = 0x0112;
    private const uint MF_BYPOSITION = 0x400;
    private const uint MF_GRAYED = 0x1;
    private const uint MF_DISABLED = 0x2;
    private const uint SWP_NOZORDER = 0x4;
    private const uint SWP_NOACTIVATE = 0x10;

    /// <summary>How long a connection may take (credential prompts included) before the zoom is given up.</summary>
    private static readonly TimeSpan ZoomTimeout = TimeSpan.FromMinutes(5);

    [DllImport("user32.dll")]
    private static extern IntPtr GetSystemMenu(IntPtr hWnd, bool revert);

    [DllImport("user32.dll")]
    private static extern int GetMenuItemCount(IntPtr menu);

    [DllImport("user32.dll")]
    private static extern IntPtr GetSubMenu(IntPtr menu, int position);

    [DllImport("user32.dll")]
    private static extern uint GetMenuItemID(IntPtr menu, int position);

    [DllImport("user32.dll")]
    private static extern uint GetMenuState(IntPtr menu, uint item, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetMenuString(IntPtr menu, uint item, System.Text.StringBuilder text, int maxCount, uint flags);

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, int message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);

    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect
    {
        public int Left, Top, Right, Bottom;

        public override readonly string ToString() => $"{Left},{Top} {Right - Left}x{Bottom - Top}";
    }

    /// <summary>How long the window must keep the same place and size to count as settled.</summary>
    private static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(750);

    /// <summary>
    /// Once the session is connected, picks <paramref name="percent"/> in the Zoom submenu of the session
    /// window's system menu - mstsc's own window zoom - and then gives the window the place and size of
    /// <paramref name="window"/>: zooming grows it from where it was, and mstsc may still be laying out the
    /// window when it first shows. Each step waits until the window stops moving.
    /// </summary>
    public static async Task ZoomAsync(Process mstsc, int percent, PixelRect window, string name, Action<string> log)
    {
        var deadline = DateTime.UtcNow + ZoomTimeout;
        while (!mstsc.HasExited && DateTime.UtcNow < deadline)
        {
            var shown = Find(mstsc.Id, ShellClass).Where(IsWindowVisible).ToList();
            if (shown.Count > 0)
            {
                var session = shown[0];
                await SettleAsync(session, mstsc).ConfigureAwait(false);
                if (ZoomCommand(session, percent) is not { } command)
                {
                    log($"{name}: mstsc offers no {percent}% in its Zoom menu (it shows Zoom only when Windows scales this screen); the window is not zoomed.");
                    return;
                }

                GetWindowRect(session, out var before);
                PostMessage(session, WM_SYSCOMMAND, (IntPtr)command, IntPtr.Zero);
                var zoomed = await SettleAsync(session, mstsc).ConfigureAwait(false);

                // Place it, then check: mstsc may adjust the window once more after a move.
                Rect placed = default;
                for (var attempt = 0; attempt < 3 && !mstsc.HasExited; attempt++)
                {
                    SetWindowPos(session, IntPtr.Zero, window.Left, window.Top, window.Width, window.Height, SWP_NOZORDER | SWP_NOACTIVATE);
                    placed = await SettleAsync(session, mstsc).ConfigureAwait(false);
                    if (Matches(placed, window))
                    {
                        log($"{name}: window zoomed to {percent}%.");
                        return;
                    }
                }

                log($"{name}: window zoomed to {percent}%, but it is at {placed} instead of {window.Left},{window.Top} {window.Width}x{window.Height} (before the zoom {before}, after it {zoomed}).");
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250)).ConfigureAwait(false);
        }
    }

    /// <summary>Waits until <paramref name="session"/> keeps its place and size for <see cref="SettleTime"/> (at most 5 s), and returns them.</summary>
    private static async Task<Rect> SettleAsync(IntPtr session, Process mstsc)
    {
        var limit = DateTime.UtcNow + TimeSpan.FromSeconds(5);
        GetWindowRect(session, out var last);
        var stableSince = DateTime.UtcNow;
        while (!mstsc.HasExited && DateTime.UtcNow < limit)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(150)).ConfigureAwait(false);
            GetWindowRect(session, out var now);
            if (!now.Equals(last))
            {
                last = now;
                stableSince = DateTime.UtcNow;
            }
            else if (DateTime.UtcNow - stableSince >= SettleTime)
            {
                break;
            }
        }

        return last;
    }

    /// <summary>Within a few pixels: mstsc rounds the zoomed client area to whole remote pixels.</summary>
    private static bool Matches(Rect rect, PixelRect window) =>
        Math.Abs(rect.Left - window.Left) <= 2 && Math.Abs(rect.Top - window.Top) <= 2 &&
        Math.Abs(rect.Right - window.Right) <= 4 && Math.Abs(rect.Bottom - window.Bottom) <= 4;

    /// <summary>
    /// The command of the enabled <c>150%</c>-style item in a submenu of the window's system menu. Found by
    /// its text, which is the same in every language, rather than by mstsc's undocumented command ids.
    /// </summary>
    private static uint? ZoomCommand(IntPtr window, int percent)
    {
        var menu = GetSystemMenu(window, false);
        if (menu == IntPtr.Zero)
        {
            return null;
        }

        for (var i = 0; i < GetMenuItemCount(menu); i++)
        {
            var submenu = GetSubMenu(menu, i);
            if (submenu == IntPtr.Zero)
            {
                continue;
            }

            for (var j = 0; j < GetMenuItemCount(submenu); j++)
            {
                var text = new System.Text.StringBuilder(64);
                GetMenuString(submenu, (uint)j, text, text.Capacity, MF_BYPOSITION);
                var label = new string(text.ToString().Where(c => char.IsDigit(c) || c == '%').ToArray());
                var state = GetMenuState(submenu, (uint)j, MF_BYPOSITION);
                if (label == $"{percent}%" && (state & (MF_GRAYED | MF_DISABLED)) == 0)
                {
                    return GetMenuItemID(submenu, j);
                }
            }
        }

        return null;
    }

    /// <summary>The top-level windows of <paramref name="processId"/> with window class <paramref name="className"/>.</summary>
    private static List<IntPtr> Find(int processId, string className)
    {
        var found = new List<IntPtr>();
        EnumWindows((window, _) =>
        {
            GetWindowThreadProcessId(window, out var owner);
            if (owner == processId && ClassName(window) == className)
            {
                found.Add(window);
            }

            return true;
        }, IntPtr.Zero);

        return found;
    }

    private static string ClassName(IntPtr window)
    {
        var name = new System.Text.StringBuilder(64);
        GetClassName(window, name, name.Capacity);
        return name.ToString();
    }
}
