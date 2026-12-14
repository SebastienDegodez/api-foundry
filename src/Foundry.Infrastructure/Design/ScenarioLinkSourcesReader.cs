using Foundry.Application.Design;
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
    public ScenarioMappings Mappings(TeamSpaceId teamSpaceId)
    {
        var mapped = gherkinMappings.Of(teamSpaceId);
        return ScenarioMappings.Of(
            mapped.References.Select(mapping => (mapping.Source, mapping.Operation)),
            mapped.Patterns.Select(mapping => (mapping.Source, mapping.Operation)));
    }

    public IReadOnlyList<Scenario> Read(FeatureDocument feature) => scenarioReader.Read(feature);
}
