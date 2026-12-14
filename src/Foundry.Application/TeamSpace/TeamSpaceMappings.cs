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
    public MappedScenarios GherkinOf(TeamSpaceId teamSpaceId) => Published(gherkin.Gherkin(teamSpaceId));

    public async ValueTask<MappedScenarios> GherkinOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        Published(await gherkin.GherkinAsync(teamSpaceId, cancellationToken));

    public MappedFlows TrafficOf(TeamSpaceId teamSpaceId) => Published(traffic.Traffic(teamSpaceId));

    public async ValueTask<MappedFlows> TrafficOfAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        Published(await traffic.TrafficAsync(teamSpaceId, cancellationToken));

    private static MappedScenarios Published(GherkinMappings mappings) =>
        new(Published(mappings.Scenarios), Published(mappings.Steps));

    private static MappedFlows Published(TrafficMappings mappings) =>
        new([.. mappings.Values
            .Select(mapping => new MappedFlows.MappedFlow(mapping.Service, mapping.Api.Name.Value, mapping.Api.Version.Value))]);

    private static ValueList<MappedScenarios.Mapping> Published(IEnumerable<GherkinMapping> mappings) =>
        [.. mappings.Select(mapping => new MappedScenarios.Mapping(mapping.Source, mapping.Operation))];
}
