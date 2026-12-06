using Foundry.Domain.SharedKernel;

namespace Foundry.Domain.Design;

/// <summary>A linked scenario, and the values the matching step pattern captured, by field name; none for a link by tag or reference (E1.3).</summary>
public sealed record MatchedScenario
{
    public MatchedScenario(Scenario scenario, IReadOnlyDictionary<string, string> captured)
    {
        Scenario = scenario;
        Captured = OrderedMaps.Copy(captured);
    }

    public Scenario Scenario { get; }

    public IReadOnlyDictionary<string, string> Captured { get; }

    public bool Equals(MatchedScenario? other) =>
        other is not null && Scenario.Equals(other.Scenario) && OrderedMaps.SameEntries(Captured, other.Captured);

    public override int GetHashCode() => HashCode.Combine(Scenario, OrderedMaps.EntriesHash(Captured));

    internal ScenarioReference Reference() => Scenario.Reference();
}
