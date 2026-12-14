using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IGherkinMappings"/> answered by Team context's published query
/// <see cref="ITeamSpaceMappings"/> (E1.3): the read is delegated to it.
/// </summary>
public sealed class TeamGherkinMappings(ITeamSpaceMappings mappings) : IGherkinMappings
{
    public MappedScenarios Of(TeamSpaceId teamSpaceId) => mappings.GherkinOf(teamSpaceId);

    public ValueTask<MappedScenarios> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) => mappings.GherkinOfAsync(teamSpaceId, cancellationToken);
}
