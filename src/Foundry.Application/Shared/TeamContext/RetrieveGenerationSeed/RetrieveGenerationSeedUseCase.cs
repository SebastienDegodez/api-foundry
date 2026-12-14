using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Retrieves the seed a generation of this team space draws from (E1.7): the seed of the team space's configuration;
/// refuses with <c>SeedMissing</c> when it has none.
/// </summary>
public sealed class RetrieveGenerationSeedUseCase(ITeamFolderGateway teamFolder)
{
    public async Task<GenerationSeed> RetrieveAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        new((await teamFolder.ConfigurationAsync(teamSpaceId, cancellationToken)).GenerationSeed());
}
