using Foundry.Domain.Design;
using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Design;

/// <summary>
/// Port: what the scenarios of a team space are linked to operations from (E1.3), read as data: the team's Gherkin mappings,
/// as the domain keeps them, and the scenarios of one feature file. The adapter forwards the reads and owns no rule: <see cref="ScenarioMappings.Of"/> and
/// <see cref="ScenarioLinker"/> decide.
/// </summary>
public interface IScenarioLinkSources
{
    /// <summary>The team's Gherkin mappings: the references and the step patterns, each to an operation.</summary>
    ValueTask<ScenarioMappings> MappingsAsync(TeamSpaceId teamSpaceId, CancellationToken cancellationToken);

    /// <summary>The scenarios of one feature file, in file order.</summary>
    ValueTask<IReadOnlyList<Scenario>> ReadAsync(FeatureDocument feature, CancellationToken cancellationToken);
}
