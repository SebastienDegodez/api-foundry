using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What the links of a team's scenarios leave unlinked (E1.3): the mapping references that name no scenario (orphans)
/// and the scenarios nothing links to an operation of the contract (uncovered).
/// </summary>
public sealed record UnlinkedReferences(ValueList<ScenarioReference> OrphanReferences, ValueList<ScenarioReference> UncoveredScenarios);
