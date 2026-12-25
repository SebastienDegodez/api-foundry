using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// The team spaces under one directory, <c>&lt;directory&gt;/&lt;team space&gt;/</c>, and the one question every adapter
/// of a team folder asks before it reads a file (§11 Isolation): is it a file of this team space, its real path (every
/// link resolved) inside the team space's own folder? A <see cref="TeamSpaceId"/> is a slug, so it never names a path
/// out of the directory.
/// </summary>
internal sealed class TeamSpaceFolders
{
    /// <summary>The folder of a team space that Foundry reads (PRD §10).</summary>
    public const string FoundryFolderName = ".foundry";

    private readonly string directory;

    public TeamSpaceFolders(string directory)
    {
        ArgumentNullException.ThrowIfNull(directory);
        this.directory = directory;
    }

    /// <summary>The team spaces of the directory, by the name of their folder. Refused by the file system when it cannot be listed.</summary>
    public IReadOnlyList<TeamSpaceId> Listed() =>
        [.. new DirectoryInfo(directory).EnumerateDirectories().Select(folder => folder.Name).Where(TeamSpaceId.IsTeamSpace).Order(StringComparer.Ordinal).Select(name => new TeamSpaceId(name))];

    /// <summary>The team space's folder, as named (not resolved).</summary>
    public string TeamSpace(TeamSpaceId teamSpaceId) => Path.Combine(directory, teamSpaceId.Value);

    /// <summary>The team space's <c>.foundry/</c> folder, as named (not resolved).</summary>
    public string FoundryFolder(TeamSpaceId teamSpaceId) => Path.Combine(TeamSpace(teamSpaceId), FoundryFolderName);

    /// <summary>The real path of the team space's folder; none when it does not exist or cannot be resolved.</summary>
    public string? RealTeamSpace(TeamSpaceId teamSpaceId)
    {
        try
        {
            return TeamFiles.RealPath(TeamSpace(teamSpaceId));
        }
        catch (Exception unreadable) when (unreadable is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>
    /// The real path of this file when it is a file with content (<see cref="TeamFiles.RegularFile"/>) that stays in the
    /// team space's folder, the path then read (the file checked is the file read); none otherwise.
    /// </summary>
    public string? OwnFile(TeamSpaceId teamSpaceId, string file) =>
        TeamFiles.RegularFile(file) is { } real && Within(teamSpaceId, real) ? real : null;

    /// <summary>Whether this real path lies in the team space's real folder.</summary>
    public bool Within(TeamSpaceId teamSpaceId, string real) =>
        RealTeamSpace(teamSpaceId) is { } folder && TeamFiles.StartsWith(real, folder);

    /// <summary>Whether something is at this path, a link to nothing included (the link itself is not followed).</summary>
    public static bool Exists(string path) =>
        new FileInfo(path).LinkTarget is not null || File.Exists(path) || Directory.Exists(path);
}
