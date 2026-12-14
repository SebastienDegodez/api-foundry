using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what the scenarios of a team space are linked to operations from (E1.3), read as data: the team's Gherkin mappings,
/// as the domain keeps them, and the scenarios of one feature file. Synchronous while its callers are: an adapter never
/// blocks on a Task. The adapter forwards the reads and owns no rule: <see cref="ScenarioMappings.Of"/> and
/// <see cref="ScenarioLinker"/> decide.
/// </summary>
public interface IScenarioLinkSources
{
    /// <summary>The team's Gherkin mappings: the references and the step patterns, each to an operation.</summary>
    ScenarioMappings Mappings(TeamSpaceId teamSpaceId);

    /// <summary>The scenarios of one feature file, in file order.</summary>
    IReadOnlyList<Scenario> Read(FeatureDocument feature);

    /// <summary>The async twin of <see cref="Mappings"/>.</summary>
    ValueTask<ScenarioMappings> MappingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The async twin of <see cref="Read"/>.</summary>
    ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken);
}
