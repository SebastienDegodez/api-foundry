using Foundry.Application.Design;
using Foundry.Application.TeamSpace.Published;
using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Infrastructure.Design;

/// <summary>
/// Adapter of <see cref="IScenarioLinkSources"/> (E1.3): reads the team's Gherkin mappings and the feature files through
/// their ports, and hands the mappings to the domain. Decides nothing.
/// </summary>
internal sealed class ScenarioLinkSourcesReader(IGherkinMappings gherkinMappings, IScenarioReaderGateway scenarioReader)
    : IScenarioLinkSources
{
    public ScenarioMappings Mappings(TeamSpaceId teamSpaceId) => Translated(gherkinMappings.Of(teamSpaceId));

    public async ValueTask<ScenarioMappings> MappingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken) =>
        Translated(await gherkinMappings.OfAsync(teamSpaceId, cancellationToken));

    public IReadOnlyList<Scenario> Read(FeatureDocument feature) => scenarioReader.Read(feature);

    public ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken) =>
        scenarioReader.ReadAsync(feature, cancellationToken);

    private static ScenarioMappings Translated(MappedScenarios mapped) =>
        ScenarioMappings.Of(
            mapped.References.Select(mapping => (mapping.Source, mapping.Operation)),
            mapped.Patterns.Select(mapping => (mapping.Source, mapping.Operation)));
}
