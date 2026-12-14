using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.ScenarioWorkflows;

/// <summary>
/// The step patterns of the <c>.foundry/mappings.yaml</c> of Claire's team (internal gateway, in-memory by policy); another
/// team space has none. The file-system reader is proven by the infrastructure tests and the walking skeleton.
/// </summary>
internal sealed class ClaireMappings(TeamSpaceId teamSpaceId) : ITeamMappingsGateway
{
    private readonly List<GherkinMapping> steps = [];

    internal void Pattern(string pattern, string operation) => steps.Add(new GherkinMapping(pattern, new OperationKey(operation)));

    public ValueTask<GherkinMappings> GherkinAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Gherkin(teamSpace));

    public GherkinMappings Gherkin(TeamSpaceId teamSpace) => teamSpaceId.Equals(teamSpace) ? new GherkinMappings([], [.. steps]) : GherkinMappings.None();
}
