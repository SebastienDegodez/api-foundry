using Foundry.Application.Shared.TeamContext;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Links the scenarios of the team's feature documents to the operations of a contract (E1.3): reads the scenarios, asks
/// Team context for the team's mappings and translates them into Test design's own <see cref="ScenarioMappings"/>
/// (Anti-Corruption Layer), then lets the <see cref="ScenarioLinker"/> decide. A reference written without
/// <c>feature#scenario</c> names no scenario and links nothing.
/// </summary>
public sealed class ScenarioLinks(RetrieveGherkinMappingsUseCase retrieveMappings, IScenarioReaderGateway scenarioReader)
{
    public ScenarioCoverage Of(TeamSpaceId teamSpaceId, RestContract contract, IReadOnlyList<FeatureDocument> features)
    {
        var mapped = retrieveMappings.Retrieve(new RetrieveGherkinMappingsQuery(teamSpaceId));
        var mappings = new ScenarioMappings(
            [.. mapped.References
                .Select(mapping => (Reference: ScenarioReference.Parsed(mapping.Source), mapping.Operation))
                .Where(parsed => parsed.Reference is not null)
                .Select(parsed => new ScenarioMappings.ReferenceMapping(parsed.Reference!, parsed.Operation))],
            [.. mapped.Patterns.Select(mapping => new ScenarioMappings.PatternMapping(new StepPattern(mapping.Source), mapping.Operation))]);
        return ScenarioLinker.Link(
            [.. features.SelectMany(scenarioReader.Read)],
            mappings,
            contract.OperationKeys());
    }
}
