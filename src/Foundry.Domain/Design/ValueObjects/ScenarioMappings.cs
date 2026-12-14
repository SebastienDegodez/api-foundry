using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The team's links from scenarios to operations (section <c>gherkin</c> of <c>.foundry/mappings.yaml</c>, PRD §14):
/// scenario references and reusable step patterns, each to an operation, in file order.
/// </summary>
public sealed record ScenarioMappings(ValueList<ScenarioMappings.ReferenceMapping> References, ValueList<ScenarioMappings.PatternMapping> Patterns)
{
    /// <summary>
    /// The mappings as the team wrote them: a reference that names no scenario (no <c>feature#scenario</c>) is left out, the
    /// patterns are kept. The sources come as written, in file order.
    /// </summary>
    public static ScenarioMappings Of(
        IEnumerable<(string Source, OperationKey Operation)> references,
        IEnumerable<(string Source, OperationKey Operation)> patterns) =>
        new(
            [.. references
                .Select(mapping => (Reference: ScenarioReference.Parsed(mapping.Source), mapping.Operation))
                .Where(parsed => parsed.Reference is not null)
                .Select(parsed => new ReferenceMapping(parsed.Reference!, parsed.Operation))],
            [.. patterns.Select(mapping => new PatternMapping(new StepPattern(mapping.Source), mapping.Operation))]);

    /// <summary>A scenario reference linked to an operation.</summary>
    public sealed record ReferenceMapping(ScenarioReference Reference, OperationKey Operation);

    /// <summary>A reusable step pattern linked to an operation.</summary>
    public sealed record PatternMapping(StepPattern Pattern, OperationKey Operation);
}
