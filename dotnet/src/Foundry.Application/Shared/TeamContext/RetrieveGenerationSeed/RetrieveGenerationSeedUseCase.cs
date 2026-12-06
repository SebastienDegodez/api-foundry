using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Retrieves the seed a generation of this team space draws from (E1.7): the seed of the team space's configuration;
/// refuses with <c>SeedMissing</c> when it has none. The Java <c>RetrieveGenerationSeed</c> query only carried the team
/// space.
/// </summary>
public sealed class RetrieveGenerationSeedUseCase(ITeamFolderGateway teamFolder)
{
    public GenerationSeed Retrieve(TeamSpaceId teamSpaceId) => new(teamFolder.Configuration(teamSpaceId).GenerationSeed());
}
