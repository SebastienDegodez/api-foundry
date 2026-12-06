using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// The team's links from scenarios to operations (section <c>gherkin</c> of <c>.foundry/mappings.yaml</c>, PRD §14):
/// scenario references and reusable step patterns, each to an operation, in file order.
/// </summary>
public sealed record ScenarioMappings(ValueList<ScenarioMappings.ReferenceMapping> References, ValueList<ScenarioMappings.PatternMapping> Patterns)
{
    /// <summary>A scenario reference linked to an operation.</summary>
    public sealed record ReferenceMapping(ScenarioReference Reference, OperationKey Operation);

    /// <summary>A reusable step pattern linked to an operation.</summary>
    public sealed record PatternMapping(StepPattern Pattern, OperationKey Operation);
}
