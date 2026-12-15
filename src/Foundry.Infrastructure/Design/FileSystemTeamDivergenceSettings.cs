using Foundry.Application.Design;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;
using Foundry.Infrastructure.TeamContext;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's <see cref="ITeamDivergenceSettingsGateway"/>: how a team space follows its divergences up (E2.6, E2.10,
/// E2.13, PRD §10), read from the block <c>divergences</c> of its own <c>.foundry/config.yaml</c>
/// (<see cref="DivergenceSettingsBlock"/>), the file read without blocking; the defaults without one. A file linked outside
/// its team space reads as absent (§11 Isolation).
/// </summary>
internal sealed class FileSystemTeamDivergenceSettings : ITeamDivergenceSettingsGateway
{
    private const string ConfigurationFile = "config.yaml";

    private readonly TeamSpaceFolders teamSpaces;

    public FileSystemTeamDivergenceSettings(string directory)
    {
        teamSpaces = new TeamSpaceFolders(directory);
    }

    public async ValueTask<DivergenceHandling> HandlingOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(teamSpaceId);
        var file = Path.Combine(teamSpaces.FoundryFolder(teamSpaceId), ConfigurationFile);
        return teamSpaces.OwnFile(teamSpaceId, file) is { } own
            ? DivergenceSettingsBlock.Read(await TeamYaml.ReadFirstDocumentAsync(own, cancellationToken))
            : DivergenceHandling.Standard();
    }
}
