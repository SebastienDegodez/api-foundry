using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="ITrafficMappings"/> answered by Team context's open host service
/// <see cref="RetrieveTrafficMappingsUseCase"/> (E2.4, PRD §14): the read is delegated to it.
/// </summary>
public sealed class TeamTrafficMappings(RetrieveTrafficMappingsUseCase mappings) : ITrafficMappings
{
    public MappedFlows Of(TeamSpaceId teamSpaceId) => mappings.Retrieve(teamSpaceId);
}
