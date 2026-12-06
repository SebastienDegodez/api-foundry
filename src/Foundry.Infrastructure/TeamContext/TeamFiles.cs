namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The file questions the isolation of a team folder asks (§11 Isolation), answered with <c>System.IO</c>: the real path
/// of a file (every link of the path resolved, not only its last name) and whether it is a file with content to read.
/// </summary>
internal static class TeamFiles
{
    /// <summary>The links followed at most while resolving one path, as the operating systems bound them.</summary>
    private const int MostLinks = 40;

    /// <summary>
    /// The real path of a file with content (links followed, every name resolved by the file system before a <c>..</c>
    /// after it applies); <see langword="null"/> for a directory, a dangling link, an empty file, a named pipe or a device
    /// (which report no length: reading a named pipe would block), or a path that cannot be read.
    /// </summary>
    public static string? RegularFile(string path)
    {
        try
        {
            var real = RealPath(path);
            var file = new FileInfo(real);
            return file.Exists && file.Length > 0 ? real : null;
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// The absolute path, every link of it resolved name by name, as the file system resolves it: a <c>..</c> goes up
    /// from the folder a link led to, never from the link's own name. Refused with <see cref="IOException"/> when a name
    /// does not exist, or past <see cref="MostLinks"/> links.
    /// </summary>
    public static string RealPath(string path)
    {
        var absolute = Path.IsPathRooted(path) ? path : Path.Combine(Directory.GetCurrentDirectory(), path);
        var current = Path.GetPathRoot(absolute)!;
        var pending = new LinkedList<string>(Names(absolute[current.Length..]));
        var links = 0;
        while (pending.First is { } first)
        {
            pending.RemoveFirst();
            var name = first.Value;
            if (name == ".")
            {
                continue;
            }

            if (name == "..")
            {
                current = Path.GetDirectoryName(current) ?? current;
                continue;
            }

            var candidate = Path.Combine(current, name);
            if (new FileInfo(candidate).LinkTarget is { } target)
            {
                if (++links > MostLinks)
                {
                    throw new IOException($"Too many links in {path}");
                }

                foreach (var targetName in Names(target).Reverse())
                {
                    pending.AddFirst(targetName);
                }

                current = Path.IsPathRooted(target) ? Path.GetPathRoot(target)! : current;
            }
            else if (File.Exists(candidate) || Directory.Exists(candidate))
            {
                current = candidate;
            }
            else
            {
                throw new FileNotFoundException(null, candidate);
            }
        }

        return current;
    }

    /// <summary>Whether a path lies in a directory, name by name: <c>/a/team-2</c> does not lie in <c>/a/team</c>.</summary>
    public static bool StartsWith(string path, string directory) =>
        path == directory || path.StartsWith(Path.EndsInDirectorySeparator(directory) ? directory : directory + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    private static string[] Names(string path) =>
        (Path.IsPathRooted(path) ? path[Path.GetPathRoot(path)!.Length..] : path)
            .Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries);
}
