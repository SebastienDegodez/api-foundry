namespace Foundry.Domain.Contract;

/// <summary>
/// A security rule, one per category of the OWASP API Security Top 10 (2023) it is inspired by (E1.18): deterministic,
/// versioned, pure like every audit rule. Each finding names its category first (<c>API2:2023</c>), then what the rule
/// saw. A team turns them on with the set <c>security</c> of its <c>.foundry/rules/audit.yaml</c>.
/// </summary>
public abstract class SecurityRule : IAuditRule
{
    private readonly RuleDescriptor descriptor;
    private readonly Stance stance;

    protected SecurityRule(string name, int version, OwaspCategory category, RuleLevel level)
    {
        descriptor = new RuleDescriptor(new RuleIdentity("security." + name, version), RuleFamily.Security);
        stance = new Stance(category, level);
    }

    /// <summary><c>security.authentication v1</c>, in the family security.</summary>
    public RuleDescriptor Descriptor => descriptor;

    public RuleLevel Level => stance.Level;

    public OwaspCategory? Category => stance.Category;

    public abstract IReadOnlyList<Observation> Observe(ContractOutline contract);

    /// <summary>One finding per place.</summary>
    protected IReadOnlyList<Observation> Each(IEnumerable<Location> places) =>
        [.. places.Select(place => Observed([], [place]))];

    /// <summary>One finding for all the places, none when there is none.</summary>
    protected IReadOnlyList<Observation> Together(IReadOnlyList<Location> places) =>
        places.Count > 0 ? [Observed([], places)] : [];

    protected Observation Observed(IEnumerable<string> named, IEnumerable<Location> places) =>
        new(new FindingArguments([stance.Category.Identifier, .. named]), new Locations(places));

    /// <summary>The operations that have this trait, as places.</summary>
    protected static IEnumerable<Location> Having(ContractOutline contract, OperationTrait trait) =>
        contract.Operations().Values.Where(operation => operation.Has(trait)).Select(operation => operation.Location);

    private sealed record Stance(OwaspCategory Category, RuleLevel Level);
}
