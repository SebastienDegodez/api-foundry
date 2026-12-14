using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.UnitTest.GherkinTraceability;

/// <summary>
/// In-memory <c>.foundry/mappings.yaml</c> of one team space (internal gateway, in-memory by policy). The file-system reader
/// is proven by the integration tests.
/// </summary>
internal sealed class InMemoryTeamMappings(TeamSpaceId teamSpaceId) : ITeamMappingsGateway
{
    private readonly List<GherkinMapping> scenarios = [];
    private readonly List<GherkinMapping> steps = [];

    public void Reference(string reference, OperationKey operation) => scenarios.Add(new GherkinMapping(reference, operation));

    public void Pattern(string pattern, OperationKey operation) => steps.Add(new GherkinMapping(pattern, operation));

    public ValueTask<GherkinMappings> GherkinAsync(TeamSpaceId teamSpace, CancellationToken cancellationToken) =>
        ValueTask.FromResult(Gherkin(teamSpace));

    public GherkinMappings Gherkin(TeamSpaceId teamSpace) =>
        teamSpaceId.Equals(teamSpace) ? new GherkinMappings([.. scenarios], [.. steps]) : GherkinMappings.None();
}
