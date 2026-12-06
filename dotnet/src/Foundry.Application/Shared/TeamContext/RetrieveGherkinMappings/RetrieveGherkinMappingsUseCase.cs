using Foundry.Domain.SharedKernel;
using Foundry.Domain.TeamContext;

namespace Foundry.Application.Shared.TeamContext;

/// <summary>
/// Handles <see cref="RetrieveGherkinMappingsQuery"/> from the team space's own <c>.foundry/mappings.yaml</c>.
/// </summary>
public sealed class RetrieveGherkinMappingsUseCase(ITeamMappingsGateway teamMappings)
{
    public MappedScenarios Retrieve(RetrieveGherkinMappingsQuery query)
    {
        var mappings = teamMappings.Gherkin(query.TeamSpaceId);
        return new MappedScenarios(Published(mappings.Scenarios), Published(mappings.Steps));
    }

    private static ValueList<MappedScenarios.Mapping> Published(IEnumerable<GherkinMapping> mappings) =>
        [.. mappings.Select(mapping => new MappedScenarios.Mapping(mapping.Source, mapping.Operation))];
}
