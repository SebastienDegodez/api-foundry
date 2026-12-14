using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Infrastructure.TeamContext;

/// <summary>
/// Reads the skills and agents of the company and of a team space (E4.1) under the team spaces directory:
/// <c>&lt;directory&gt;/.foundry/skills/</c> for the company (no team space is named <c>.foundry</c>), then
/// <c>&lt;directory&gt;/&lt;team space&gt;/.foundry/skills/</c> for the team space alone (§11 Isolation). In each, a folder
/// <c>&lt;name&gt;/</c> holding a <c>SKILL.md</c> is a skill and a file <c>&lt;name&gt;.agent.md</c> an agent; other entries
/// are ignored, and only the first <see cref="MostEntries"/> entries in ordinal name order are looked at. A <c>skills/</c>
/// folder that is a link, or whose real path leaves its own folder, is not read; an entry that is a symbolic link, and a
/// file that is not a regular file of at most <see cref="Largest"/> bytes in UTF-8 with a front matter
/// (<see cref="SkillFileText"/>), read as not readable. Each reading carries the commit of its folder's checkout
/// (<see cref="GitCheckout"/>). Read again at each call. Anti-Corruption Layer: no YAML or file-system type leaves it; never
/// fails, and never logs a skill's content.
/// </summary>
public sealed class FileSystemTeamSkills(string directory) : ITeamSkillFilesGateway
{
    internal const int MostEntries = 64;
    internal const int Largest = 64 * 1024;

    private const string SkillsFolder = TeamSpaceFolders.FoundryFolderName + "/skills";
    private const string SkillFile = "SKILL.md";
    private const string AgentSuffix = ".agent.md";

    public IReadOnlyList<SkillReading> SkillsOf(TeamSpaceId teamSpaceId)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return [.. Readings(SkillScope.Company, directory), .. Readings(SkillScope.Team, Path.Combine(directory, teamSpaceId.Value))];
    }

    /// <summary>The async twin of <see cref="SkillsOf"/>: the same readings, the files read without blocking.</summary>
    public async ValueTask<IReadOnlyList<SkillReading>> SkillsOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        return [.. await ReadingsAsync(SkillScope.Company, directory, cancellationToken), .. await ReadingsAsync(SkillScope.Team, Path.Combine(directory, teamSpaceId.Value), cancellationToken)];
    }

    private static List<SkillReading> Readings(SkillScope scope, string folder)
    {
        try
        {
            var skills = SkillsFolderOf(folder);
            if (skills is null)
            {
                return [];
            }

            var version = GitCheckout.HeadOf(folder);
            return [.. Entries(skills)
                .Select(entry => Reading(scope, version, entry))
                .OfType<SkillReading>()];
        }
        catch (Exception unreadable) when (unreadable is not OutOfMemoryException)
        {
            // Never fails (the class's promise): an unreadable folder, a path the system refuses, anything not fatal.
            return [];
        }
    }

    private static async Task<List<SkillReading>> ReadingsAsync(SkillScope scope, string folder, CancellationToken cancellationToken)
    {
        try
        {
            var skills = SkillsFolderOf(folder);
            if (skills is null)
            {
                return [];
            }

            var version = await GitCheckout.HeadOfAsync(folder, cancellationToken);
            var readings = new List<SkillReading>();
            foreach (var entry in Entries(skills))
            {
                if (await ReadingAsync(scope, version, entry, cancellationToken) is { } reading)
                {
                    readings.Add(reading);
                }
            }

            return readings;
        }
        catch (Exception unreadable) when (unreadable is not (OutOfMemoryException or OperationCanceledException))
        {
            // Never fails (the class's promise): an unreadable folder, a path the system refuses, anything not fatal.
            return [];
        }
    }

    /// <summary>The skills folder of a team folder when it is a real folder that stays in its own; none otherwise.</summary>
    private static DirectoryInfo? SkillsFolderOf(string folder)
    {
        var skills = new DirectoryInfo(Path.Combine(folder, TeamSpaceFolders.FoundryFolderName, "skills"));
        return skills.LinkTarget is not null || !skills.Exists
            || !TeamFiles.StartsWith(TeamFiles.RealPath(skills.FullName), TeamFiles.RealPath(folder))
            ? null
            : skills;
    }

    /// <summary>The first entries of a skills folder, in ordinal name order.</summary>
    private static IEnumerable<FileSystemInfo> Entries(DirectoryInfo skills) =>
        skills.EnumerateFileSystemInfos()
            .OrderBy(entry => entry.Name, StringComparer.Ordinal)
            .Take(MostEntries);

    /// <summary>The reading of one entry of a skills folder; none for an entry that is no skill and no agent.</summary>
    private static SkillReading? Reading(SkillScope scope, SkillVersion version, FileSystemInfo entry)
    {
        if (entry.LinkTarget is not null)
        {
            return SkillReading.Unreadable(Source(scope, version, entry.Name));
        }

        if (entry is DirectoryInfo)
        {
            var file = Path.Combine(entry.FullName, SkillFile);
            return TeamSpaceFolders.Exists(file) ? Read(Source(scope, version, entry.Name + "/" + SkillFile), file) : null;
        }

        return entry.Name.EndsWith(AgentSuffix, StringComparison.Ordinal) ? Read(Source(scope, version, entry.Name), entry.FullName) : null;
    }

    /// <summary>The async twin of <see cref="Reading"/>: the same reading, the file read without blocking.</summary>
    private static async Task<SkillReading?> ReadingAsync(SkillScope scope, SkillVersion version, FileSystemInfo entry, CancellationToken cancellationToken)
    {
        if (entry.LinkTarget is not null)
        {
            return SkillReading.Unreadable(Source(scope, version, entry.Name));
        }

        if (entry is DirectoryInfo)
        {
            var file = Path.Combine(entry.FullName, SkillFile);
            return TeamSpaceFolders.Exists(file) ? await ReadAsync(Source(scope, version, entry.Name + "/" + SkillFile), file, cancellationToken) : null;
        }

        return entry.Name.EndsWith(AgentSuffix, StringComparison.Ordinal)
            ? await ReadAsync(Source(scope, version, entry.Name), entry.FullName, cancellationToken)
            : null;
    }

    private static SkillReading Read(SkillSource source, string file) =>
        new(source, PatientFile.Text(file, Largest) is { } text ? SkillFileText.Content(text) : null);

    private static async Task<SkillReading> ReadAsync(SkillSource source, string file, CancellationToken cancellationToken) =>
        new(source, (await PatientFile.TextAsync(file, Largest, cancellationToken)) is { } text ? SkillFileText.Content(text) : null);

    private static SkillSource Source(SkillScope scope, SkillVersion version, string relative) =>
        new(new SkillPlace(scope, SkillsFolder + "/" + relative), version);
}
