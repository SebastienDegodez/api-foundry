using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// What the links of a team's scenarios cover (E1.3): the linked scenarios, and what stays unlinked: the mapping
/// references that name no scenario (orphans) and the scenarios nothing links to an operation of the contract
/// (uncovered). Nothing is invented for either.
/// </summary>
public sealed record ScenarioCoverage(ValueList<ScenarioLink> Links, UnlinkedReferences Unlinked)
{
    public ScenarioCoverage(
        IEnumerable<ScenarioLink> links,
        IEnumerable<ScenarioReference> orphanReferences,
        IEnumerable<ScenarioReference> uncoveredScenarios)
        : this(links.ToValueList(), new UnlinkedReferences(orphanReferences.ToValueList(), uncoveredScenarios.ToValueList()))
    {
    }

    /// <summary>The mapping references that name no scenario.</summary>
    public IReadOnlyList<ScenarioReference> OrphanReferences() => Unlinked.OrphanReferences;

    /// <summary>The scenarios nothing links to an operation of the contract.</summary>
    public IReadOnlyList<ScenarioReference> UncoveredScenarios() => Unlinked.UncoveredScenarios;

    /// <summary>
    /// Every scenario read, once each as the linker met it: the linked ones in link order, then the uncovered ones. Two
    /// scenarios of the same name are two.
    /// </summary>
    public IReadOnlyList<ScenarioReference> Scenarios() =>
        Links.Select(link => link.Scenario().Reference()).Concat(UncoveredScenarios()).ToList();

    /// <summary>The operations of the contract the scenarios link to, once each in link order.</summary>
    public IReadOnlyList<OperationKey> LinkedOperations() => Links.Select(link => link.Operation()).Distinct().ToList();

    /// <summary>
    /// The linked scenarios no example cites, once each in link order: an operation the contract lacks, or one without
    /// success response, gives none (E1.3). The Gherkin coverage counts them unlinked from any example (E5.2).
    /// </summary>
    public IReadOnlyList<ScenarioReference> WithoutExample(ExampleSet examples)
    {
        var cited = examples.Stream().Select(example => example.Scenario()).OfType<ScenarioTrace>()
            .Select(trace => trace.Reference).ToHashSet();
        return Links.Select(link => link.Scenario().Reference()).Distinct().Where(reference => !cited.Contains(reference)).ToList();
    }
}
