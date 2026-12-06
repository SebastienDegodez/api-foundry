using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>
/// A scenario linked to an operation (E1.3): the scenario with the values the matching step pattern captured, by field
/// name, and the operation it is linked to with the origin of the link.
/// </summary>
public sealed record ScenarioLink(MatchedScenario Matched, OperationLink Target)
{
    public ScenarioLink(Scenario scenario, OperationKey operation, LinkOrigin origin, IReadOnlyDictionary<string, string> captured)
        : this(new MatchedScenario(scenario, captured), new OperationLink(operation, origin))
    {
    }

    public Scenario Scenario() => Matched.Scenario;

    /// <summary>The values the matching step pattern captured, by field name.</summary>
    public IReadOnlyDictionary<string, string> Captured() => Matched.Captured;

    public OperationKey Operation() => Target.Operation;

    public LinkOrigin Origin() => Target.Origin;

    internal ScenarioTrace Trace() => new(Matched.Reference(), Target.Origin);
}
