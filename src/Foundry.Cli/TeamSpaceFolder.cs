using Foundry.Domain.SharedKernel;

namespace Foundry.Cli;

/// <summary>
/// The folder of the team space the generation runs in, holding its <c>.foundry/</c> (PRD §10): its name is the team space
/// (<c>payments-team</c>), its parent the directory of the team spaces.
/// </summary>
internal sealed record TeamSpaceFolder(string Directory, TeamSpaceId TeamSpace)
{
    /// <summary>The folder at this path, resolved against the working directory; a folder not named after a team space is a usage error.</summary>
    public static TeamSpaceFolder Of(string folder, string workingDirectory)
    {
        var absolute = Path.GetFullPath(folder, workingDirectory).TrimEnd('/');
        var parent = Path.GetDirectoryName(absolute);
        var name = Path.GetFileName(absolute);
        return parent is null || !TeamSpaceId.IsTeamSpace(name)
            ? throw new UsageRefusedException("usage.team-space", absolute)
            : new TeamSpaceFolder(parent, new TeamSpaceId(name));
    }
}
