using System.Text;
using System.Text.Json;

namespace DevWorkspaceLauncher;

public enum WorkspacePlaceKind
{
    ThisPc,
    Ssh,
    Wsl,

    /// <summary>A dev container or anything else whose address is only passed on, not made here.</summary>
    Other
}

/// <summary>Where a workspace lives: this PC, or a remote as VS Code names it.</summary>
/// <param name="Authority">
/// The unescaped authority of the URI ("ssh-remote+dev-host-01"), kept exactly as VS Code wrote it. For
/// this PC it is empty: a network share is part of the path.
/// </param>
public sealed record WorkspacePlace(WorkspacePlaceKind Kind, string Scheme, string Authority)
{
    private const string RemoteScheme = "vscode-remote";
    private const string SshPrefix = "ssh-remote+";
    private const string WslPrefix = "wsl+";

    public static WorkspacePlace ThisPc { get; } = new(WorkspacePlaceKind.ThisPc, "file", string.Empty);

    /// <summary>
    /// An SSH host by its alias. VS Code lower-cases the authority, so an alias with capitals goes in as
    /// hex-encoded JSON, the way Remote-SSH itself writes it.
    /// </summary>
    public static WorkspacePlace Ssh(string alias) => new(WorkspacePlaceKind.Ssh, RemoteScheme, SshPrefix + (alias.Any(char.IsUpper)
        ? Convert.ToHexString(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { hostName = alias }))).ToLowerInvariant()
        : alias));

    public static WorkspacePlace Wsl(string distribution) => new(WorkspacePlaceKind.Wsl, RemoteScheme, WslPrefix + distribution);

    internal static WorkspacePlace Of(string scheme, string authority) =>
        string.Equals(scheme, "file", StringComparison.OrdinalIgnoreCase) ? ThisPc
        : authority.StartsWith(SshPrefix, StringComparison.OrdinalIgnoreCase) ? new(WorkspacePlaceKind.Ssh, scheme, authority)
        : authority.StartsWith(WslPrefix, StringComparison.OrdinalIgnoreCase) ? new(WorkspacePlaceKind.Wsl, scheme, authority)
        : new(WorkspacePlaceKind.Other, scheme, authority);

    public bool IsSame(WorkspacePlace other) =>
        string.Equals(Scheme, other.Scheme, StringComparison.OrdinalIgnoreCase)
        && string.Equals(Authority, other.Authority, StringComparison.OrdinalIgnoreCase);

    /// <summary>"This PC", "SSH: dev-host-01", "WSL: Ubuntu", "Dev Container".</summary>
    public string Label => Kind == WorkspacePlaceKind.ThisPc ? "This PC" : VsCodeUri.RemoteLabel(Authority);

    /// <summary>
    /// The host and user of an SSH authority without its prefix: plain, or hex-encoded JSON with a
    /// <c>hostName</c> and perhaps a <c>user</c>.
    /// </summary>
    internal static (string Host, string? User) DecodeSsh(string value)
    {
        if (value.Length > 2 && value.Length % 2 == 0 && value.StartsWith("7b", StringComparison.OrdinalIgnoreCase)
            && value.All(Uri.IsHexDigit))
        {
            try
            {
                using var document = JsonDocument.Parse(Encoding.UTF8.GetString(Convert.FromHexString(value)));
                if (document.RootElement.TryGetProperty("hostName", out var hostName) && hostName.GetString() is { Length: > 0 } host)
                {
                    return (host, document.RootElement.TryGetProperty("user", out var user) ? user.GetString() : null);
                }
            }
            catch (Exception ex) when (ex is FormatException or JsonException or InvalidOperationException)
            {
            }
        }

        return (value, null);
    }
}

/// <summary>
/// A workspace's address taken apart for editing: the place, and the path as one types it there
/// (<c>C:\work\develop</c>, <c>/home/alex/develop</c>). <see cref="ToUri"/> writes it the way VS Code
/// does, because the address is what identifies a workspace: a different spelling is another workspace.
/// </summary>
public sealed record WorkspaceAddress(WorkspacePlace Place, string Path)
{
    /// <summary>Null when the text is not a URI.</summary>
    public static WorkspaceAddress? Parse(string uri)
    {
        var (scheme, authority, path) = VsCodeUri.Split(uri);
        if (scheme.Length == 0)
        {
            return null;
        }

        var place = WorkspacePlace.Of(scheme, authority);
        return new WorkspaceAddress(place, place.Kind == WorkspacePlaceKind.ThisPc ? VsCodeUri.ToWindowsPath(authority, path) : path);
    }

    /// <summary>What is wrong with the path for this place, or null.</summary>
    public string? Problem()
    {
        var path = Clean(Path);
        if (path.Length == 0)
        {
            return "Give the path of the folder or .code-workspace file.";
        }

        if (Place.Kind == WorkspacePlaceKind.ThisPc)
        {
            return System.IO.Path.IsPathFullyQualified(path) ? null : @"Give the full path, such as C:\work\develop.";
        }

        return path.StartsWith('/') ? null : $"Give the full path on {Place.Label}, starting with /. A ~ is not understood here.";
    }

    public string ToUri()
    {
        var path = Clean(Path);
        var authority = Place.Authority;
        if (Place.Kind == WorkspacePlaceKind.ThisPc)
        {
            path = path.Replace('\\', '/');
            if (path.StartsWith("//", StringComparison.Ordinal))
            {
                // A share: \\server\share\folder is file://server/share/folder.
                var slash = path.IndexOf('/', 2);
                (authority, path) = slash < 0 ? (path[2..], string.Empty) : (path[2..slash], path[slash..]);
            }
            else
            {
                path = "/" + char.ToLowerInvariant(path[0]) + path[1..];
            }
        }

        // A root keeps its slash: "/" and "/d:/".
        var trimmed = path.TrimEnd('/');
        path = trimmed.Length == 0 || (Place.Kind == WorkspacePlaceKind.ThisPc && authority.Length == 0 && trimmed.Length == 3)
            ? trimmed + "/"
            : trimmed;

        return $"{Place.Scheme}://{EscapeAuthority(authority)}{string.Join('/', path.Split('/').Select(Uri.EscapeDataString))}";
    }

    /// <summary>VS Code takes what is before the first @ for user information and leaves that @ as it is.</summary>
    private static string EscapeAuthority(string authority) =>
        string.Join('@', authority.Split('@', 2).Select(Uri.EscapeDataString));

    /// <summary>Explorer's "Copy as path" puts quotes around it.</summary>
    private static string Clean(string path) => path.Trim().Trim('"').Trim();
}
