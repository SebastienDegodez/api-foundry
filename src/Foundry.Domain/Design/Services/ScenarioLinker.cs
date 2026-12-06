using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// Links each scenario to an operation (E1.3, PRD §14), from the strongest link to the weakest: its <c>@operation</c> tag,
/// then a reference mapping naming it, then the first pattern mapping one of its steps matches. A reference into a given
/// feature that names none of its scenarios is an orphan; a scenario nothing links to an operation of the contract is
/// uncovered. Pure: the feature files are never changed and nothing is invented.
/// </summary>
public static class ScenarioLinker
{
    public static ScenarioCoverage Link(IReadOnlyList<Scenario> scenarios, ScenarioMappings mappings, IReadOnlyList<OperationKey> operations)
    {
        var attempts = scenarios.Select(scenario => (Scenario: scenario, Link: LinkOf(scenario, mappings, operations))).ToList();
        var links = attempts.Select(attempt => attempt.Link).OfType<ScenarioLink>().ToList();
        var uncovered = attempts.Where(attempt => attempt.Link is null).Select(attempt => attempt.Scenario.Reference()).ToList();
        return new ScenarioCoverage(links, Orphans(scenarios, mappings), uncovered);
    }

    private static ScenarioLink? LinkOf(Scenario scenario, ScenarioMappings mappings, IReadOnlyList<OperationKey> operations)
    {
        var found = Tagged(scenario) ?? ByReference(scenario, mappings) ?? ByPattern(scenario, mappings);
        return found is not null && operations.Contains(found.Operation()) ? found : null;
    }

    private static ScenarioLink? Tagged(Scenario scenario) =>
        scenario.TaggedOperation() is { } operation
            ? new ScenarioLink(scenario, operation, LinkOrigin.Tag, new Dictionary<string, string>())
            : null;

    private static ScenarioLink? ByReference(Scenario scenario, ScenarioMappings mappings) =>
        mappings.References.FirstOrDefault(mapping => mapping.Reference.Equals(scenario.Reference())) is { } found
            ? new ScenarioLink(scenario, found.Operation, LinkOrigin.Reference, new Dictionary<string, string>())
            : null;

    private static ScenarioLink? ByPattern(Scenario scenario, ScenarioMappings mappings) =>
        mappings.Patterns
            .Select(mapping => (Mapping: mapping, Captured: scenario.Steps().Select(step => mapping.Pattern.Match(step)).OfType<IReadOnlyDictionary<string, string>>().FirstOrDefault()))
            .Where(attempt => attempt.Captured is not null)
            .Select(attempt => new ScenarioLink(scenario, attempt.Mapping.Operation, LinkOrigin.Pattern, attempt.Captured!))
            .FirstOrDefault();

    private static List<ScenarioReference> Orphans(IReadOnlyList<Scenario> scenarios, ScenarioMappings mappings)
    {
        var features = scenarios.Select(scenario => scenario.Reference().Feature).ToHashSet();
        var known = scenarios.Select(scenario => scenario.Reference()).ToHashSet();
        return mappings.References.Select(mapping => mapping.Reference)
            .Where(reference => features.Contains(reference.Feature) && !known.Contains(reference)).Distinct().ToList();
    }
}
