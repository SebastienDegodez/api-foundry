using Foundry.Application.Shared.TeamContext;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.TeamSpace;

/// <summary>
/// The implementation of <see cref="ITeamSpaceMappings"/>: a team space's Gherkin and traffic mappings, read again on every call
/// from its own <c>.foundry/mappings.yaml</c> (E1.3, E2.4). No entry point: the downstream adapters of Test design call it
/// through the interface.
/// </summary>
public sealed class TeamSpaceMappings(ITeamMappingsGateway gherkin, ITeamTrafficMappingsGateway traffic) : ITeamSpaceMappings
{
    public MappedScenarios GherkinOf(TeamSpaceId teamSpaceId)
    {
        var mappings = gherkin.Gherkin(teamSpaceId);
        return new MappedScenarios(Published(mappings.Scenarios), Published(mappings.Steps));
    }

    public MappedFlows TrafficOf(TeamSpaceId teamSpaceId) =>
        new([.. traffic.Traffic(teamSpaceId).Values
            .Select(mapping => new MappedFlows.MappedFlow(mapping.Service, mapping.Api.Name.Value, mapping.Api.Version.Value))]);

    private static ValueList<MappedScenarios.Mapping> Published(IEnumerable<GherkinMapping> mappings) =>
        [.. mappings.Select(mapping => new MappedScenarios.Mapping(mapping.Source, mapping.Operation))];
}
