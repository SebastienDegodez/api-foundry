using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITrafficMappings"/> answered by Team context's published query
/// <see cref="ITeamSpaceMappings"/> (E2.4, PRD §14): the read is delegated to it.
/// </summary>
public sealed class TeamTrafficMappings(ITeamSpaceMappings mappings) : ITrafficMappings
{
    public MappedFlows Of(TeamSpaceId teamSpaceId) => mappings.TrafficOf(teamSpaceId);

    public ValueTask<MappedFlows> OfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        mappings.TrafficOfAsync(teamSpaceId, cancellationToken);
}
