using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Query of the open host service: the flows this team space binds to an API in its own <c>.foundry/mappings.yaml</c>
/// (E2.4, PRD §14).
/// </summary>
public sealed class RetrieveTrafficMappingsUseCase(ITeamTrafficMappingsGateway teamMappings)
{
    public MappedFlows Retrieve(TeamSpaceId teamSpaceId) =>
        new([.. teamMappings.Traffic(teamSpaceId).Values
            .Select(mapping => new MappedFlows.MappedFlow(mapping.Service, mapping.Api.Name.Value, mapping.Api.Version.Value))]);
}
