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
    /// Whether the path leads, links followed, to a file with content: a directory, a dangling link, an empty file, a
    /// named pipe or a device (which report no length) do not; reading a named pipe would block.
    /// </summary>
    public static bool IsRegularFile(string path)
    {
        try
        {
            var file = new FileInfo(RealPath(path));
            return file.Exists && file.Length > 0;
        }
        catch (IOException)
        {
            return false;
        }
    }

    /// <summary>The absolute path, every link of it resolved; refused with <see cref="IOException"/> when it does not exist.</summary>
    public static string RealPath(string path)
    {
        var links = 0;
        return RealPath(Path.GetFullPath(path), ref links);
    }

    /// <summary>Whether a path lies in a directory, name by name: <c>/a/team-2</c> does not lie in <c>/a/team</c>.</summary>
    public static bool StartsWith(string path, string directory) =>
        path == directory || path.StartsWith(Path.EndsInDirectorySeparator(directory) ? directory : directory + Path.DirectorySeparatorChar, StringComparison.Ordinal);

    private static string RealPath(string fullPath, ref int links)
    {
        var current = Path.GetPathRoot(fullPath)!;
        foreach (var name in fullPath[current.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = Path.Combine(current, name);
            if (new FileInfo(candidate).LinkTarget is { } target)
            {
                if (++links > MostLinks)
                {
                    throw new IOException($"Too many links in {fullPath}");
                }

                current = RealPath(Path.GetFullPath(target, current), ref links);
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
}
