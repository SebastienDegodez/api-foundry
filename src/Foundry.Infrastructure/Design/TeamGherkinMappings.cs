using Foundry.Application.Design;
using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Test design's port <see cref="IGherkinMappings"/> answered by Team context's open host service
/// <see cref="RetrieveGherkinMappingsUseCase"/> (E1.3): the read is delegated to it.
/// </summary>
public sealed class TeamGherkinMappings(RetrieveGherkinMappingsUseCase mappings) : IGherkinMappings
{
    public MappedScenarios Of(TeamSpaceId teamSpaceId) => mappings.Retrieve(new RetrieveGherkinMappingsQuery(teamSpaceId));
}
