namespace Foundry.Domain.Contract;

/// <summary>Operations whose response bodies carry no example, as one finding that lists them (E1.9).</summary>
public sealed class ExamplesRule : IAuditRule
{
    private static readonly RuleDescriptor Identified = new(new RuleIdentity("audit.examples", 1), RuleFamily.Examples);

    public RuleDescriptor Descriptor => Identified;

    public RuleLevel Level => RuleLevel.Warning;

    public IReadOnlyList<Observation> Observe(ContractOutline contract) =>
        Lacking(contract) is { Count: > 0 } lacking ? [new Observation(FindingArguments.None(), new Locations(lacking))] : [];

    private static List<Location> Lacking(ContractOutline contract) =>
        [.. contract.Operations().Values.Where(operation => operation.Responses().LackExamples()).Select(operation => operation.Location)];
}
